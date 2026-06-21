using Discord;
using Discord.WebSocket;
using TShockAPI;
using TShockAPI.DB;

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

        public override void SendMessage(string msg, byte red, byte green, byte blue)
        {
            string cleanMsg = CoreUtils.CleanColorTags(msg);
            _channel.SendMessageAsync($"**[Server]** {cleanMsg}").Wait();
        }

        public override void SendErrorMessage(string msg)
        {
            string cleanMsg = CoreUtils.CleanColorTags(msg);
            _channel.SendMessageAsync($":x: **Error:** {cleanMsg}").Wait();
        }

        public override void SendSuccessMessage(string msg)
        {
            string cleanMsg = CoreUtils.CleanColorTags(msg);
            _channel.SendMessageAsync($":white_check_mark: {cleanMsg}").Wait();
        }

        public override void SendInfoMessage(string msg)
        {
            string cleanMsg = CoreUtils.CleanColorTags(msg);
            _channel.SendMessageAsync($":information_source: {cleanMsg}").Wait();
        }
    }
}
