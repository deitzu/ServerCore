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
        private const string ReleaseAssetName = "ServerCore-dll.zip";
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
                HelpText = "Downloads a public GitHub release or a DLL/ZIP from a URL. Use /scupdate --latest for the latest release."
            });

            TShockAPI.Commands.ChatCommands.Add(new Command("servercore.admin", SetTokenCommand, "settoken")
            {
                HelpText = "Sets the GitHub PAT used only by automatic Actions-artifact updates.",
                DoLog = false
            });

            _updateTimer = new System.Timers.Timer(30 * 60 * 1000);
            _updateTimer.Elapsed += OnUpdateCheck;
            _updateTimer.AutoReset = true;
            _updateTimer.Enabled = true;

            if (EcoShopModule.Config.AutoUpdate)
            {
                Task.Run(() => PerformAutoUpdateCheck());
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
                Task.Run(() => PerformAutoUpdateCheck());
            }
        }

        private static async Task PerformAutoUpdateCheck()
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
                    if (string.IsNullOrWhiteSpace(decryptedToken))
                    {
                        TShock.Log.Warn("ServerCore: Automatic updates are enabled, but no GitHub PAT is configured. Use /settoken with a token that has Actions read access.");
                        return;
                    }

                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", decryptedToken);

                    string apiUrl = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/actions/artifacts?name={Uri.EscapeDataString(ArtifactName)}&per_page=100";
                    string jsonResponse = await client.GetStringAsync(apiUrl);
                    var json = JObject.Parse(jsonResponse);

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
                        TShock.Log.Warn("ServerCore: No active main-branch build artifacts found on GitHub.");
                        return;
                    }

                    long artifactId = latestArtifact["id"]?.Value<long>() ?? 0;
                    if (artifactId != 0 && artifactId == EcoShopModule.Config.LastArtifactId)
                    {
                        return;
                    }

                    string? downloadUrl = latestArtifact["archive_download_url"]?.ToString();
                    if (string.IsNullOrEmpty(downloadUrl))
                    {
                        TShock.Log.Warn("ServerCore: The latest artifact has no download URL.");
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
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Automatic update check failed: {ex}");
            }
            finally
            {
                Interlocked.Exchange(ref _updateCheckRunning, 0);
            }
        }


        private static void SendPlayerSuccess(TSPlayer player, string message)
        {
            ServerCore.NextTick(() => player.SendSuccessMessage(message));
        }

        private static void SendPlayerError(TSPlayer player, string message)
        {
            ServerCore.NextTick(() => player.SendErrorMessage(message));
        }

        private static async Task DownloadLatestReleaseAsync(TSPlayer player)
        {
            string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
            string zipPath = Path.Combine(stagingDir, "latest-release.zip");

            try
            {
                using HttpClient client = new HttpClient();
                string pluginVersion = typeof(UpdateModule).Assembly.GetName().Version?.ToString(3) ?? "1.0.5";
                client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ServerCore", pluginVersion));
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

                string releaseUrl = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/releases/latest";
                JObject release = JObject.Parse(await client.GetStringAsync(releaseUrl));
                JObject? asset = release["assets"]?
                    .Children<JObject>()
                    .FirstOrDefault(item => string.Equals(
                        item.Value<string>("name"),
                        ReleaseAssetName,
                        StringComparison.Ordinal));

                string? downloadUrl = asset?.Value<string>("browser_download_url");
                if (string.IsNullOrWhiteSpace(downloadUrl))
                {
                    SendPlayerError(player, "ServerCore: The latest GitHub release does not contain ServerCore-dll.zip.");
                    return;
                }

                using HttpResponseMessage response = await client.GetAsync(downloadUrl);
                response.EnsureSuccessStatusCode();
                byte[] data = await response.Content.ReadAsByteArrayAsync();

                Directory.CreateDirectory(stagingDir);
                await File.WriteAllBytesAsync(zipPath, data);
                ZipFile.ExtractToDirectory(zipPath, stagingDir, true);
                File.Delete(zipPath);

                string tag = release.Value<string>("tag_name") ?? "latest";
                TShock.Log.ConsoleInfo($"ServerCore: Public release {tag} staged. Restart the server to apply it.");
                SendPlayerSuccess(player, $"ServerCore: Release {tag} staged. Restart the server to apply it.");
            }
            catch (Exception ex)
            {
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                TShock.Log.Error($"ServerCore: Public release download failed: {ex}");
                SendPlayerError(player, $"ServerCore: Release download failed: {ex.Message}");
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
                    args.Player.SendInfoMessage("Downloading the latest public ServerCore release...");
                    await DownloadLatestReleaseAsync(args.Player);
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
