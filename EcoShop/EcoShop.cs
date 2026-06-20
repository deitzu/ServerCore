using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace EcoShop
{
    [ApiVersion(2, 1)]
    public class EcoShop : TerrariaPlugin
    {
        public override string Name => "EcoShop";
        public override string Author => "Gemini CLI";
        public override string Description => "Economy and Rank Shop plugin.";
        public override Version Version => new Version(1, 0, 0);

        public static EcoConfig Config { get; set; } = new EcoConfig();
        public static Database DB { get; private set; } = null!;

        public EcoShop(Main game) : base(game)
        {
        }

        public override void Initialize()
        {
            Config = EcoConfig.Read();
            DB = new Database(TShock.DB);

            // Economy User Commands
            Commands.ChatCommands.Add(new Command("ecoshop.user.balance", EconomyCommands.Balance, "balance", "money", "bal")
            {
                HelpText = "Displays your current balance."
            });
            Commands.ChatCommands.Add(new Command("ecoshop.user.pay", EconomyCommands.Pay, "pay")
            {
                HelpText = "Sends money to another player."
            });
            Commands.ChatCommands.Add(new Command("ecoshop.user.balance", EconomyCommands.Leaderboard, "leaderboard", "lb")
            {
                HelpText = "Displays the top balances."
            });

            // Economy Admin Commands
            Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", EconomyCommands.AdminEco, "eco")
            {
                HelpText = "Admin economy management commands."
            });

            // Shop Commands
            Commands.ChatCommands.Add(new Command("ecoshop.user.shop", ShopCommands.ListShop, "shop", "ranks")
            {
                HelpText = "Lists available ranks in the shop."
            });
            Commands.ChatCommands.Add(new Command("ecoshop.user.buy", ShopCommands.BuyRank, "buyrank")
            {
                HelpText = "Purchases a rank from the shop."
            });
        }

        public static string FormatCurrency(int amount)
        {
            try
            {
                return string.Format(Config.CurrencyFormat, amount);
            }
            catch
            {
                return $"{amount} {Config.CurrencyName}";
            }
        }
    }
}
