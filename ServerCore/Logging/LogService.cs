using Discord;
using TShockAPI;
using ServerCore.Economy;
using ServerCore.Discord;
using System.Threading.Tasks;

namespace ServerCore.Logging
{
    public enum LogCategory { Moderation, Security, Economy, System }

    public static class LogService
    {
        public static void Log(LogCategory category, string message)
        {
            if (!EcoShopModule.Config.Logging.Enabled) return;

            ulong channelId = category switch
            {
                LogCategory.Moderation => EcoShopModule.Config.Logging.ModerationChannelId,
                LogCategory.Security => EcoShopModule.Config.Logging.SecurityChannelId,
                LogCategory.Economy => EcoShopModule.Config.Logging.EconomyChannelId,
                LogCategory.System => EcoShopModule.Config.Logging.SystemChannelId,
                _ => 0
            };

            if (channelId == 0) return;

            // Use the bot to send the message
            Task.Run(async () => {
                try {
                    var bot = DiscordModule.GetClient();
                    if (bot != null && bot.ConnectionState == global::Discord.ConnectionState.Connected)
                    {
                        var channel = await bot.GetChannelAsync(channelId) as IMessageChannel;
                        if (channel != null)
                        {
                            await DiscordModule.SendDiscordMessageAsync(channel, $"**[{category}]** {message}");
                        }
                    }
                } catch { /* Ignore logging failures */ }
            });
        }
    }
}
