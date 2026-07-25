using System.Net.Http;
using System.Net.Http.Headers;
using System.IO.Compression;
using System.Timers;
using Newtonsoft.Json.Linq;
using TShockAPI;
using ServerCore.Economy;

namespace ServerCore.Updater
{
    public static class UpdateModule
    {
        private static System.Timers.Timer? _updateTimer;

        public static void Initialize()
        {
            string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
            string pluginDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins");

            if (Directory.Exists(stagingDir))
            {
                var files = Directory.GetFiles(stagingDir);
                if (files.Length > 0)
                {
                    TShock.Log.Info($"ServerCore: Pending update detected ({files.Length} files). Attempting to apply...");
                    try
                    {
                        foreach (var file in files)
                        {
                            string fileName = Path.GetFileName(file);
                            string destPath = Path.Combine(pluginDir, fileName);
                            File.Copy(file, destPath, true);
                            File.Delete(file);
                        }
                        TShock.Log.Info("ServerCore: Update files applied successfully.");
                    }
                    catch (Exception ex)
                    {
                        TShock.Log.Error($"ServerCore: Failed to apply update during startup: {ex.Message}");
                    }
                }
            }

            TShockAPI.Commands.ChatCommands.Add(new Command("servercore.admin", SUpdateCommand, "scupdate", "supdate")
            {
                HelpText = "Downloads latest ServerCore update. Use /scupdate --latest to fetch from GitHub."
            });

            TShockAPI.Commands.ChatCommands.Add(new Command("servercore.admin", SetTokenCommand, "settoken")
            {
                HelpText = "Securely sets and encrypts the GitHub token."
            });

            // Set up background auto-update check
            _updateTimer = new System.Timers.Timer(30 * 60 * 1000); // Every 30 minutes
            _updateTimer.Elapsed += OnUpdateCheck;
            _updateTimer.AutoReset = true;
            _updateTimer.Enabled = true;

            // Initial check on startup
            Task.Run(() => PerformUpdateCheck(false));
        }

        private static void OnUpdateCheck(object? sender, ElapsedEventArgs e)
        {
            if (EcoShopModule.Config.AutoUpdate)
            {
                Task.Run(() => PerformUpdateCheck(true));
            }
        }

        private static async Task PerformUpdateCheck(bool silent, bool force = false)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ServerCore", "1.0.4"));
                    
                    string decryptedToken = EncryptionHelper.Decrypt(EcoShopModule.Config.GitHubToken);
                    if (!string.IsNullOrEmpty(decryptedToken))
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", decryptedToken);
                    }
                    
                    string apiUrl = "https://api.github.com/repos/darynx/ServerCore/actions/artifacts";
                    string jsonResponse = await client.GetStringAsync(apiUrl);
                    var json = JObject.Parse(jsonResponse);
                    var latestArtifact = json["artifacts"]?.FirstOrDefault();

                    if (latestArtifact == null)
                    {
                        if (!silent) TSPlayer.Server.SendErrorMessage("ServerCore: No artifacts found on GitHub.");
                        return;
                    }

                    long artifactId = latestArtifact["id"]?.Value<long>() ?? 0;
                    if (!force && artifactId != 0 && artifactId == EcoShopModule.Config.LastArtifactId)
                    {
                        if (!silent) TSPlayer.Server.SendInfoMessage("ServerCore: You are already running the latest build.");
                        return;
                    }

                    string downloadUrl = latestArtifact["archive_download_url"]?.ToString();
                    if (string.IsNullOrEmpty(downloadUrl))
                    {
                        if (!silent) TSPlayer.Server.SendErrorMessage("ServerCore: Download URL not found.");
                        return;
                    }

                    TShock.Log.ConsoleInfo($"ServerCore: New version found (ID: {artifactId}). Automatically staging update...");

                    var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                    if (!string.IsNullOrEmpty(decryptedToken))
                    {
                        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", decryptedToken);
                    }
                    
                    using (var response = await client.SendAsync(request))
                    {
                        response.EnsureSuccessStatusCode();
                        byte[] data = await response.Content.ReadAsByteArrayAsync();
                        
                        string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
                        if (!Directory.Exists(stagingDir)) Directory.CreateDirectory(stagingDir);

                        string zipPath = Path.Combine(stagingDir, "latest.zip");
                        File.WriteAllBytes(zipPath, data);
                        
                        ZipFile.ExtractToDirectory(zipPath, stagingDir, true);
                        File.Delete(zipPath);

                        EcoShopModule.Config.LastArtifactId = artifactId;
                        EcoShopModule.Config.Write();

                        TShock.Log.ConsoleInfo("ServerCore: Update staged successfully. Restart the server to apply.");
                        if (!silent)
                        {
                            TSPlayer.Server.SendSuccessMessage("ServerCore: A new update has been automatically staged. Please restart the server.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Automatic update check failed: {ex.Message}");
            }
        }

        private static void SetTokenCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /settoken <github_personal_access_token>");
                return;
            }

            string rawToken = args.Parameters[0];
            try
            {
                string encrypted = EncryptionHelper.Encrypt(rawToken);
                EcoShopModule.Config.GitHubToken = encrypted;
                EcoShopModule.Config.Write();
                args.Player.SendSuccessMessage("GitHub token encrypted and saved to config successfully.");
            }
            catch (Exception ex)
            {
                args.Player.SendErrorMessage($"Failed to encrypt token: {ex.Message}");
            }
        }

        private static async void SUpdateCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /scupdate <url> OR /scupdate --latest");
                return;
            }

            string input = args.Parameters[0];
            string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");

            if (!Directory.Exists(stagingDir))
                Directory.CreateDirectory(stagingDir);

            if (input == "--latest" || input == "-f")
            {
                args.Player.SendInfoMessage("Checking for updates on GitHub...");
                await PerformUpdateCheck(false, input == "-f");
            }
            else
            {
                // Manual URL logic
                string url = input.Trim();
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    url = "https://" + url;
                }

                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uriResult) || (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                {
                    args.Player.SendErrorMessage($"Invalid URL provided: {url}");
                    return;
                }
                string fileName = Path.GetFileName(uriResult.AbsolutePath);
                if (string.IsNullOrEmpty(fileName)) fileName = "update.dll";
                string tempFilePath = Path.Combine(stagingDir, fileName);

                args.Player.SendInfoMessage("Downloading update...");
                try
                {
                    using (HttpClient client = new HttpClient())
                    {
                        byte[] data = await client.GetByteArrayAsync(url);
                        File.WriteAllBytes(tempFilePath, data);
                    }

                    if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        ZipFile.ExtractToDirectory(tempFilePath, stagingDir, true);
                        File.Delete(tempFilePath);
                        args.Player.SendSuccessMessage("ZIP extracted to staging. Restart to apply.");
                    }
                    else
                    {
                        string targetPath = Path.Combine(stagingDir, "ServerCore.dll");
                        if (File.Exists(targetPath)) File.Delete(targetPath);
                        File.Move(tempFilePath, targetPath);
                        args.Player.SendSuccessMessage("Update downloaded. Restart to apply.");
                    }
                }
                catch (Exception ex)
                {
                    args.Player.SendErrorMessage($"Update failed: {ex.Message}");
                }
            }
        }
    }
}
