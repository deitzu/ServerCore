using System.Net.Http;
using System.Net.Http.Headers;
using System.IO.Compression;
using Newtonsoft.Json.Linq;
using TShockAPI;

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
                try
                {
                    File.Copy(stagingPath, targetPath, true);
                    File.Delete(stagingPath);
                    TShock.Log.Info("ServerCore updated successfully to the latest version.");
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"Failed to update ServerCore: {ex.Message}");
                }
            }

            Commands.ChatCommands.Add(new Command("servercore.admin", SUpdateCommand, "scupdate", "supdate")
            {
                HelpText = "Downloads latest ServerCore update. Use /scupdate --latest to fetch from GitHub."
            });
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
                args.Player.SendInfoMessage("Fetching latest build from GitHub...");
                try
                {
                    using (HttpClient client = new HttpClient())
                    {
                        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ServerCore", "1.0.1"));
                        string apiUrl = "https://api.github.com/repos/darynx/ServerCore/actions/artifacts";
                        string jsonResponse = await client.GetStringAsync(apiUrl);
                        var json = JObject.Parse(jsonResponse);
                        var latestArtifact = json["artifacts"]?.FirstOrDefault();

                        if (latestArtifact == null)
                        {
                            args.Player.SendErrorMessage("No artifacts found on GitHub.");
                            return;
                        }

                        string downloadUrl = latestArtifact["archive_download_url"]?.ToString();
                        // Note: This URL requires Auth for private repos or special handling.
                        args.Player.SendInfoMessage("GitHub API found artifact. Downloading...");
                        
                        byte[] data = await client.GetByteArrayAsync(downloadUrl);
                        string zipPath = Path.Combine(stagingDir, "latest.zip");
                        File.WriteAllBytes(zipPath, data);
                        
                        ZipFile.ExtractToDirectory(zipPath, stagingDir, true);
                        File.Delete(zipPath);
                        args.Player.SendSuccessMessage("Latest update staged. Restart to apply.");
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
                string fileName = Path.GetFileName(new Uri(url).AbsolutePath);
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
