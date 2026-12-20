using Newtonsoft.Json;
using TShockAPI;

namespace ServerCore.Economy
{
    public class RankItem
    {
        public string GroupName { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public int Price { get; set; } = 0;
    }

    public class ScheduledTask
    {
        public string Name { get; set; } = "";
        public string Command { get; set; } = "";
        public string Interval { get; set; } = "1h";
        public bool Enabled { get; set; } = true;
    }

    public class LoggingConfig
    {
        public bool Enabled { get; set; } = false;
        public ulong ModerationChannelId { get; set; } = 0;
        public ulong SecurityChannelId { get; set; } = 0;
        public ulong EconomyChannelId { get; set; } = 0;
        public ulong SystemChannelId { get; set; } = 0;
    }

    public class EcoConfig
    {
        public string CurrencyName { get; set; } = "Credits";
        public string CurrencyFormat { get; set; } = "${0:N0}";
        public string GitHubToken { get; set; } = "";
        public string DiscordToken { get; set; } = "";
        public ulong DiscordChannelId { get; set; } = 0;
        public string DiscordCommandPrefix { get; set; } = "/";
        public bool DiscordEnabled { get; set; } = false;
        public long LastArtifactId { get; set; } = 0;
        public bool AutoUpdate { get; set; } = false;
        public int DefaultBalance { get; set; } = 100;
        public List<RankItem> Ranks { get; set; } = new List<RankItem>();
        public List<ScheduledTask> ScheduledTasks { get; set; } = new List<ScheduledTask>();
        public LoggingConfig Logging { get; set; } = new LoggingConfig();

        public static EcoConfig Read()
        {
            string path = Path.Combine(TShock.SavePath, "ecoshop.json");
            if (!File.Exists(path))
            {
                var firstTimeConfig = new EcoConfig();
                // Add default example ranks only for first-time creation
                firstTimeConfig.Ranks.Add(new RankItem { GroupName = "vip", DisplayName = "VIP", Price = 1000 });
                firstTimeConfig.Ranks.Add(new RankItem { GroupName = "mvp", DisplayName = "MVP+", Price = 5000 });
                
                // Add default scheduled tasks
                firstTimeConfig.ScheduledTasks.Add(new ScheduledTask { Name = "AutoSave", Command = "save", Interval = "1h", Enabled = true });
                firstTimeConfig.ScheduledTasks.Add(new ScheduledTask { Name = "Broadcast", Command = "send 255,255,255 This is a scheduled broadcast.", Interval = "24h", Enabled = false });

                File.WriteAllText(path, JsonConvert.SerializeObject(firstTimeConfig, Formatting.Indented));
                return firstTimeConfig;
            }
            var config = JsonConvert.DeserializeObject<EcoConfig>(File.ReadAllText(path)) ?? new EcoConfig();
            config.Ranks = config.Ranks?.Where(rank => rank != null).ToList() ?? new List<RankItem>();
            config.ScheduledTasks = config.ScheduledTasks?.Where(task => task != null).ToList() ?? new List<ScheduledTask>();
            config.Logging ??= new LoggingConfig();
            config.DiscordCommandPrefix = string.IsNullOrEmpty(config.DiscordCommandPrefix) ? "/" : config.DiscordCommandPrefix;
            config.GitHubToken ??= "";
            config.DiscordToken ??= "";
            return config;
        }

        public void Write()
        {
            string path = Path.Combine(TShock.SavePath, "ecoshop.json");
            File.WriteAllText(path, JsonConvert.SerializeObject(this, Formatting.Indented));
        }
    }
}
