using Discord;
using TShockAPI;
using TShockAPI.DB;
using System.Collections.Generic;

namespace ServerCore.Discord
{
    public class DiscordPlayer : TSPlayer
    {
        private readonly IMessageChannel _channel;
        private readonly object _outputLock = new();
        private readonly List<DiscordOutputEntry> _output = new();

        public DiscordPlayer(string name, UserAccount account, IMessageChannel channel) : base(name)
        {
            _channel = channel;
            Account = account;
            Group = TShock.Groups.GetGroupByName(account.Group);
        }

        private void CaptureOutput(DiscordOutputKind kind, string message)
        {
            string cleanMessage = CoreUtils.CleanColorTags(message);
            if (string.IsNullOrEmpty(cleanMessage))
                return;

            lock (_outputLock)
                _output.Add(new DiscordOutputEntry(kind, cleanMessage));
        }

        internal DiscordOutputEntry[] GetOutputSnapshot()
        {
            lock (_outputLock)
                return _output.ToArray();
        }

        internal Task SendOutputAsync(string username, string command, TimeSpan executionTime)
        {
            var messages = DiscordOutputFormatter.FormatCommandOutput(
                username,
                command,
                executionTime,
                GetOutputSnapshot(),
                Account?.Name);

            return DiscordModule.SendDiscordMessagesAsync(_channel, messages);
        }

        public override void SendMessage(string msg, byte red, byte green, byte blue)
        {
            CaptureOutput(DiscordOutputKind.Server, msg);
        }

        public override void SendErrorMessage(string msg)
        {
            CaptureOutput(DiscordOutputKind.Error, msg);
        }

        public override void SendSuccessMessage(string msg)
        {
            CaptureOutput(DiscordOutputKind.Success, msg);
        }

        public override void SendInfoMessage(string msg)
        {
            CaptureOutput(DiscordOutputKind.Info, msg);
        }
    }
}
