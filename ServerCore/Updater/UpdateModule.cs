using System.Net.Http;
using TShockAPI;

namespace ServerCore.Updater
{
    public static class UpdateModule
    {
        public static void Initialize()
        {
            // Swap on startup if pending update exists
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
                HelpText = "Downloads latest ServerCore update."
            });
        }

        private static async void SUpdateCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /scupdate <url>");
                return;
            }

            string url = args.Parameters[0];
            string stagingPath = Path.Combine(TShock.SavePath, "..", "ServerPlugins", "updates");

            if (!Directory.Exists(stagingPath))
                Directory.CreateDirectory(stagingPath);

            string filePath = Path.Combine(stagingPath, "ServerCore.dll");

            args.Player.SendInfoMessage("Downloading update...");
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    byte[] data = await client.GetByteArrayAsync(url);
                    File.WriteAllBytes(filePath, data);
                }
                args.Player.SendSuccessMessage("Update downloaded to staging. Restart server to apply.");
            }
            catch (Exception ex)
            {
                args.Player.SendErrorMessage($"Update failed: {ex.Message}");
            }
        }
    }
}
