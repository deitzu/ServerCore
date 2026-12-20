using System.Data;
using Newtonsoft.Json;
using TShockAPI;
using ServerCore.Economy.Commands;
using ServerCore;

namespace ServerCore.Economy
{
    public static class EcoShopModule
    {
        public static EcoConfig Config { get; set; } = new EcoConfig();
        public static Database DB { get; private set; } = null!;

        public static void Initialize(IDbConnection db)
        {
            Config = EcoConfig.Read();
            DB = new Database(db);

            RegisterCommandRoutes(HelpModule.Router);

            // Economy User Commands
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.user.balance", EconomyCommands.Balance, "balance", "money", "bal")
            {
                HelpText = "Displays your current balance."
            });
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.user.pay", EconomyCommands.Pay, "pay")
            {
                HelpText = "Sends money to another player."
            });
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.user.balance", EconomyCommands.Leaderboard, "leaderboard", "lb")
            {
                HelpText = "Displays the top balances."
            });

            // Economy Admin Commands
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", EconomyCommands.AdminEco, "eco")
            {
                HelpText = "Admin economy management commands."
            });

            // Shop Commands
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.user.shop", ShopCommands.ListShop, "shop", "ranks")
            {
                HelpText = "Lists available ranks in the shop."
            });
            TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.user.buy", ShopCommands.BuyRank, "buyrank")
            {
                HelpText = "Purchases a rank from the shop."
            });
        }

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            // Canonical routes use the same handlers and permissions as the legacy commands.
            router.Register(
                "economy balance",
                "ecoshop.user.balance",
                "/sc economy balance [player]",
                EconomyCommands.Balance);
            router.Register(
                "economy pay",
                "ecoshop.user.pay",
                "/sc economy pay <player> <amount>",
                EconomyCommands.Pay);
            router.Register(
                "economy leaderboard",
                "ecoshop.user.balance",
                "/sc economy leaderboard [limit]",
                EconomyCommands.Leaderboard);

            const string economyAdminPermission = "ecoshop.admin.manage";
            router.Register(
                "economy admin",
                economyAdminPermission,
                "/sc economy admin <give|take|set|reload> ...",
                EconomyCommands.AdminEco);
            router.Register(
                "economy admin give",
                economyAdminPermission,
                "/sc economy admin give <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("give", arguments)));
            router.Register(
                "economy admin take",
                economyAdminPermission,
                "/sc economy admin take <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("take", arguments)));
            router.Register(
                "economy admin set",
                economyAdminPermission,
                "/sc economy admin set <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("set", arguments)));
            router.Register(
                "economy admin reload",
                economyAdminPermission,
                "/sc economy admin reload",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("reload", arguments)));
        }

        private static IReadOnlyList<string> PrependSubcommand(
            string subcommand,
            IReadOnlyList<string> arguments)
        {
            return new[] { subcommand }.Concat(arguments).ToArray();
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
