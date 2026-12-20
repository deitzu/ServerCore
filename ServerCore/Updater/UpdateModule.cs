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
        private const string RepositoryOwner = "deitzu";
        private const string RepositoryName = "ServerCore";
        private const string ArtifactName = "ServerCore-dll";
        private const string UpdateBranch = "main";

        private static System.Timers.Timer? _updateTimer;
        private static int _updateCheckRunning;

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
                HelpText = "Securely sets and encrypts the GitHub token.",
                DoLog = false
            });

            _updateTimer = new System.Timers.Timer(30 * 60 * 1000);
            _updateTimer.Elapsed += OnUpdateCheck;
            _updateTimer.AutoReset = true;
            _updateTimer.Enabled = true;

            // Automatic update checks stay disabled unless explicitly enabled in config.
            if (EcoShopModule.Config.AutoUpdate)
            {
                Task.Run(() => PerformUpdateCheck(true));
            }
        }

        public static void Dispose()
        {
            _updateTimer?.Stop();
            _updateTimer?.Dispose();
            _updateTimer = null;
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
            if (Interlocked.Exchange(ref _updateCheckRunning, 1) != 0)
            {
                return;
            }

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string pluginVersion = typeof(UpdateModule).Assembly.GetName().Version?.ToString(3) ?? "1.0.5";
                    client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ServerCore", pluginVersion));
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
                    client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

                    string decryptedToken = EncryptionHelper.Decrypt(EcoShopModule.Config.GitHubToken);
                    if (!string.IsNullOrEmpty(decryptedToken))
                    {
                        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", decryptedToken);
                    }

                    string apiUrl = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/actions/artifacts?name={Uri.EscapeDataString(ArtifactName)}&per_page=100";
                    string jsonResponse = await client.GetStringAsync(apiUrl);
                    var json = JObject.Parse(jsonResponse);

                    // Only accept active build artifacts produced by the main branch.
                    var latestArtifact = json["artifacts"]?
                        .Children<JObject>()
                        .Where(artifact => artifact.Value<bool?>("expired") == false)
                        .Where(artifact => string.Equals(artifact.Value<string>("name"), ArtifactName, StringComparison.Ordinal))
                        .Where(artifact => string.Equals(
                            artifact["workflow_run"]?["head_branch"]?.Value<string>(),
                            UpdateBranch,
                            StringComparison.Ordinal))
                        .OrderByDescending(artifact => artifact.Value<DateTimeOffset?>("created_at") ?? DateTimeOffset.MinValue)
                        .FirstOrDefault();

                    if (latestArtifact == null)
                    {
                        if (!silent) SendServerError("ServerCore: No active main-branch build artifacts found on GitHub.");
                        return;
                    }

                    long artifactId = latestArtifact["id"]?.Value<long>() ?? 0;
                    if (!force && artifactId != 0 && artifactId == EcoShopModule.Config.LastArtifactId)
                    {
                        if (!silent) SendServerInfo("ServerCore: You are already running the latest build.");
                        return;
                    }

                    string? downloadUrl = latestArtifact["archive_download_url"]?.ToString();
                    if (string.IsNullOrEmpty(downloadUrl))
                    {
                        if (!silent) SendServerError("ServerCore: Download URL not found.");
                        return;
                    }

                    TShock.Log.ConsoleInfo($"ServerCore: New build found (artifact ID: {artifactId}). Staging update...");

                    using (var response = await client.GetAsync(downloadUrl))
                    {
                        response.EnsureSuccessStatusCode();
                        byte[] data = await response.Content.ReadAsByteArrayAsync();

                        string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
                        Directory.CreateDirectory(stagingDir);

                        string zipPath = Path.Combine(stagingDir, "latest.zip");
                        await File.WriteAllBytesAsync(zipPath, data);

                        ZipFile.ExtractToDirectory(zipPath, stagingDir, true);
                        File.Delete(zipPath);

                        ServerCore.NextTick(() =>
                        {
                            EcoShopModule.Config.LastArtifactId = artifactId;
                            EcoShopModule.Config.Write();

                            TShock.Log.ConsoleInfo("ServerCore: Update staged successfully. Restart the server to apply.");
                            if (!silent)
                            {
                                TSPlayer.Server.SendSuccessMessage("ServerCore: A new update has been staged. Restart the server to apply it.");
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Automatic update check failed: {ex}");
                if (!silent)
                {
                    SendServerError($"ServerCore: Update check failed: {ex.Message}");
                }
            }
            finally
            {
                Interlocked.Exchange(ref _updateCheckRunning, 0);
            }
        }


        private static void SendServerInfo(string message)
        {
            ServerCore.NextTick(() => TSPlayer.Server.SendInfoMessage(message));
        }

        private static void SendServerError(string message)
        {
            ServerCore.NextTick(() => TSPlayer.Server.SendErrorMessage(message));
        }

        private static void SendPlayerSuccess(TSPlayer player, string message)
        {
            ServerCore.NextTick(() => player.SendSuccessMessage(message));
        }

        private static void SendPlayerError(TSPlayer player, string message)
        {
            ServerCore.NextTick(() => player.SendErrorMessage(message));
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

        private static void SUpdateCommand(CommandArgs args)
        {
            _ = SUpdateCommandAsync(args);
        }

        private static async Task SUpdateCommandAsync(CommandArgs args)
        {
            try
            {
                if (args.Parameters.Count < 1)
                {
                    args.Player.SendErrorMessage("Syntax: /scupdate <url> OR /scupdate --latest");
                    return;
                }

                string input = args.Parameters[0];
                string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
                Directory.CreateDirectory(stagingDir);

                if (input == "--latest" || input == "-f")
                {
                    args.Player.SendInfoMessage("Checking for updates on GitHub...");
                    await PerformUpdateCheck(false, input == "-f");
                    return;
                }

                string url = input.Trim();
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    url = "https://" + url;
                }

                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uriResult) ||
                    (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                {
                    args.Player.SendErrorMessage($"Invalid URL provided: {url}");
                    return;
                }

                string fileName = Path.GetFileName(uriResult.AbsolutePath);
                if (string.IsNullOrEmpty(fileName)) fileName = "update.dll";
                string tempFilePath = Path.Combine(stagingDir, fileName);

                args.Player.SendInfoMessage("Downloading update...");
                using (HttpClient client = new HttpClient())
                {
                    byte[] data = await client.GetByteArrayAsync(url);
                    await File.WriteAllBytesAsync(tempFilePath, data);
                }

                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ZipFile.ExtractToDirectory(tempFilePath, stagingDir, true);
                    File.Delete(tempFilePath);
                    SendPlayerSuccess(args.Player, "ZIP extracted to staging. Restart to apply.");
                }
                else
                {
                    string targetPath = Path.Combine(stagingDir, "ServerCore.dll");
                    if (File.Exists(targetPath)) File.Delete(targetPath);
                    File.Move(tempFilePath, targetPath);
                    SendPlayerSuccess(args.Player, "Update downloaded. Restart to apply.");
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Manual update failed: {ex}");
                SendPlayerError(args.Player, $"Update failed: {ex.Message}");
            }
        }
    }
}
