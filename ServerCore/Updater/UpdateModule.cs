using System.Net.Http;
using System.Net.Http.Headers;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using TShockAPI;
using ServerCore.Economy;

namespace ServerCore.Updater
{
    public static class UpdateModule
    {
        public static void Initialize()
        {
            string stagingPath = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates", "ServerCore.dll");
            string targetPath = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "ServerCore.dll");

            if (File.Exists(stagingPath))
            {
                TShock.Log.Info("ServerCore: Pending update detected. Attempting to apply...");
                try
                {
                    File.Copy(stagingPath, targetPath, true);
                    TShock.Log.Info("ServerCore: File swap successful.");
                    File.Delete(stagingPath);
                    TShock.Log.Info("ServerCore: Update completed successfully.");
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore: Failed to apply update during startup: {ex.Message}");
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

            if (input == "--latest")
            {
                args.Player.SendInfoMessage("Checking for updates on GitHub...");
                try
                {
                    using (HttpClient client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ServerCore", "1.0.3"));
                        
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
                            args.Player.SendErrorMessage("No artifacts found on GitHub.");
                            return;
                        }

                        long artifactId = latestArtifact["id"]?.Value<long>() ?? 0;
                        if (artifactId != 0 && artifactId == EcoShopModule.Config.LastArtifactId)
                        {
                            args.Player.SendInfoMessage("ServerCore is already up to date.");
                            return;
                        }

                        string downloadUrl = latestArtifact["archive_download_url"]?.ToString();
                        if (string.IsNullOrEmpty(downloadUrl))
                        {
                            args.Player.SendErrorMessage("Could not retrieve download URL for the artifact.");
                            return;
                        }

                        args.Player.SendInfoMessage($"New build found (ID: {artifactId}). Downloading...");

                        var request = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                        if (!string.IsNullOrEmpty(decryptedToken))
                        {
                            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", decryptedToken);
                        }
                        
                        using (var response = await client.SendAsync(request))
                        {
                            response.EnsureSuccessStatusCode();
                            byte[] data = await response.Content.ReadAsByteArrayAsync();
                            string zipPath = Path.Combine(stagingDir, "latest.zip");
                            File.WriteAllBytes(zipPath, data);
                            
                            ZipFile.ExtractToDirectory(zipPath, stagingDir, true);
                            File.Delete(zipPath);

                            // Save the new artifact ID to prevent redundant updates
                            EcoShopModule.Config.LastArtifactId = artifactId;
                            EcoShopModule.Config.Write();

                            args.Player.SendSuccessMessage("Latest update staged. Restart to apply.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    args.Player.SendErrorMessage($"Update failed: {ex.Message}");
                }
            }
            else
            {
                // Manual URL logic
                string url = input;
                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uriResult) || (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                {
                    args.Player.SendErrorMessage("Invalid URL provided.");
                    return;
                }
                string fileName = Path.GetFileName(uriResult.AbsolutePath);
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
