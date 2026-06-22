using Discord;
using Discord.WebSocket;
using TShockAPI;
using TShockAPI.DB;
using System.Threading.Tasks;

namespace ServerCore.Discord
{
    public class DiscordPlayer : TSPlayer
    {
        private readonly IMessageChannel _channel;

        public DiscordPlayer(string name, UserAccount account, IMessageChannel channel) : base(name)
        {
            _channel = channel;
            Account = account;
            Group = TShock.Groups.GetGroupByName(account.Group);
        }

        private void SendToDiscord(string msg, string prefix = "")
        {
            string cleanMsg = CoreUtils.CleanColorTags(msg);
            // Run in background to avoid blocking the game thread
            Task.Run(async () => {
                try 
                {
                    await _channel.SendMessageAsync($"{prefix}{cleanMsg}");
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Failed to send message: {ex.Message}");
                }
            });
        }

        public override void SendMessage(string msg, byte red, byte green, byte blue)
        {
            SendToDiscord(msg, "**[Server]** ");
        }

        public override void SendErrorMessage(string msg)
        {
            SendToDiscord(msg, ":x: **Error:** ");
        }

        public override void SendSuccessMessage(string msg)
        {
            SendToDiscord(msg, ":white_check_mark: ");
        }

        public override void SendInfoMessage(string msg)
        {
            SendToDiscord(msg, ":information_source: ");
        }
    }
}
