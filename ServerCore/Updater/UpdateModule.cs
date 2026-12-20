using ServerCore;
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
        private const string Permission = "servercore.admin";

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "update",
                Permission,
                "/sc update <download|token|auto> ...",
                ShowHelpRoute);

            router.Register(
                "update download",
                Permission,
                "/sc update download <url|--latest>",
                DownloadRoute);

            router.Register(
                "update token",
                Permission,
                "/sc update token <github_pat>",
                SetTokenRoute);
        }

        private static void ShowHelpRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ScChat.SendHeader(player, "Updater");
            player.SendInfoMessage(ScChat.Command("/sc update download <url|--latest>", "Stage a URL package or public GitHub release."));
            player.SendInfoMessage(ScChat.Command("/sc update token <github_pat>", "Set the token used for Actions-artifact updates."));
            player.SendInfoMessage(ScChat.Command("/sc update auto <on|off>", "Toggle background update checks."));

            if (arguments.Count > 0 &&
                !arguments[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, $"Unknown updater action '{arguments[0]}'.");
            }
        }

        private static void DownloadRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            _ = SUpdateCommandAsync(player, arguments);

        private static void SetTokenRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            SetTokenCommand(player, arguments);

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
                HelpText = "Legacy alias for /sc update download <url|--latest>."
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
                        TShock.Log.Warn("ServerCore: Automatic updates are enabled, but no GitHub PAT is configured. Use /sc update token with a token that has Actions read access (legacy: /settoken).");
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
            ServerCore.NextTick(() => ScChat.SendSuccess(player, message));
        }

        private static void SendPlayerError(TSPlayer player, string message)
        {
            ServerCore.NextTick(() => ScChat.SendError(player, message));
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
                    SendPlayerError(player, "The latest public release does not contain the ServerCore package.");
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
                SendPlayerSuccess(player, $"Public release {tag} staged. Restart the server to apply it.");
            }
            catch (Exception ex)
            {
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                TShock.Log.Error($"ServerCore: Public release download failed: {ex}");
                SendPlayerError(player, "Public release download failed. Check the server log.");
            }
        }

        private static void SetTokenCommand(CommandArgs args) =>
            SetTokenCommand(args.Player, args.Parameters);

        private static void SetTokenCommand(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (parameters.Count != 1)
            {
                ScChat.SendError(player, "Syntax: /sc update token <github_pat>");
                return;
            }

            try
            {
                EcoShopModule.Config.GitHubToken = EncryptionHelper.Encrypt(parameters[0]);
                EcoShopModule.Config.Write();
                ScChat.SendSuccess(player, "GitHub Actions token encrypted and saved.");
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Failed to save GitHub token: {ex}");
                ScChat.SendError(player, "Could not save the GitHub token. Check the server log.");
            }
        }

        private static void SUpdateCommand(CommandArgs args) =>
            _ = SUpdateCommandAsync(args.Player, args.Parameters);

        private static async Task SUpdateCommandAsync(TSPlayer player, IReadOnlyList<string> parameters)
        {
            try
            {
                if (parameters.Count < 1)
                {
                    ScChat.SendError(player, "Syntax: /sc update download <url|--latest>");
                    return;
                }

                string input = parameters[0];
                string stagingDir = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");
                Directory.CreateDirectory(stagingDir);

                if (input == "--latest" || input == "-f")
                {
                    ScChat.SendHeader(player, "Updater");
                    player.SendInfoMessage(ScChat.StatusField("Status", "Downloading", ScChat.WarningColor));
                    player.SendInfoMessage(ScChat.Field("Source", "Latest public release"));
                    await DownloadLatestReleaseAsync(player);
                    return;
                }

                string url = input.Trim();
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    url = "https://" + url;

                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uriResult) ||
                    (uriResult.Scheme != Uri.UriSchemeHttp && uriResult.Scheme != Uri.UriSchemeHttps))
                {
                    ScChat.SendError(player, "Invalid URL. Supply a valid HTTP or HTTPS URL.");
                    return;
                }

                string fileName = Path.GetFileName(uriResult.AbsolutePath);
                if (string.IsNullOrEmpty(fileName))
                    fileName = "update.dll";

                string tempFilePath = Path.Combine(stagingDir, fileName);
                ScChat.SendHeader(player, "Updater");
                player.SendInfoMessage(ScChat.StatusField("Status", "Downloading", ScChat.WarningColor));
                player.SendInfoMessage(ScChat.Field("Source", uriResult.Host));

                using (HttpClient client = new HttpClient())
                {
                    byte[] data = await client.GetByteArrayAsync(url);
                    await File.WriteAllBytesAsync(tempFilePath, data);
                }

                if (fileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ZipFile.ExtractToDirectory(tempFilePath, stagingDir, true);
                    File.Delete(tempFilePath);
                    SendPlayerSuccess(player, "ZIP package staged. Restart the server to apply it.");
                }
                else
                {
                    string targetPath = Path.Combine(stagingDir, "ServerCore.dll");
                    if (File.Exists(targetPath))
                        File.Delete(targetPath);

                    File.Move(tempFilePath, targetPath);
                    SendPlayerSuccess(player, "ServerCore DLL staged. Restart the server to apply it.");
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Manual update failed: {ex}");
                SendPlayerError(player, "Update download failed. Check the server log.");
            }
        }
    }
}
