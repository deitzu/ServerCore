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
                "eco bal",
                "ecoshop.user.balance",
                "/sc eco bal [player]",
                EconomyCommands.Balance,
                aliases: new[] { "economy balance" });
            router.Register(
                "eco pay",
                "ecoshop.user.pay",
                "/sc eco pay <player> <amount>",
                EconomyCommands.Pay,
                aliases: new[] { "economy pay" });
            router.Register(
                "eco lb",
                "ecoshop.user.balance",
                "/sc eco lb [limit]",
                EconomyCommands.Leaderboard,
                aliases: new[] { "economy leaderboard", "eco leaderboard" });

            const string economyAdminPermission = "ecoshop.admin.manage";
            router.Register(
                "eco admin",
                economyAdminPermission,
                "/sc eco admin <give|take|set|reload> ...",
                EconomyCommands.AdminEco,
                aliases: new[] { "economy admin" });
            router.Register(
                "eco admin give",
                economyAdminPermission,
                "/sc eco admin give <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("give", arguments)),
                aliases: new[] { "economy admin give" });
            router.Register(
                "eco admin take",
                economyAdminPermission,
                "/sc eco admin take <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("take", arguments)),
                aliases: new[] { "economy admin take" });
            router.Register(
                "eco admin set",
                economyAdminPermission,
                "/sc eco admin set <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("set", arguments)),
                aliases: new[] { "economy admin set" });
            router.Register(
                "eco admin reload",
                economyAdminPermission,
                "/sc eco admin reload",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("reload", arguments)),
                aliases: new[] { "economy admin reload" });

            const string shopPermission = "ecoshop.user.shop";
            const string shopAdminPermission = "ecoshop.admin.manage";

            // The bare shop route is a shortcut for the public rank list.
            router.Register(
                "shop list",
                shopPermission,
                "/sc shop list",
                ShopCommands.ShowShopList,
                aliases: new[] { "shop" });
            router.Register(
                "shop info",
                shopPermission,
                "/sc shop info <rank>",
                ShopCommands.ShowRankInfoRoute);
            router.Register(
                "shop buy",
                "ecoshop.user.buy",
                "/sc shop buy <rank>",
                ShopCommands.BuyRankRoute);

            // Legacy /shop is gated by ecoshop.user.shop before its handler checks
            // ecoshop.admin.manage. The route handlers preserve both requirements.
            router.Register(
                "shop admin",
                shopAdminPermission,
                "/sc shop admin <list|add|remove|price|rename|group|clear> ...",
                ShopCommands.ShowShopAdminHelp);
            router.Register(
                "shop admin list",
                shopAdminPermission,
                "/sc shop admin list",
                ShopCommands.AdminListRoute);
            router.Register(
                "shop admin add",
                shopAdminPermission,
                "/sc shop admin add <group> <name> <price>",
                ShopCommands.AdminAddRoute);
            router.Register(
                "shop admin remove",
                shopAdminPermission,
                "/sc shop admin remove <group>",
                ShopCommands.AdminRemoveRoute,
                aliases: new[] { "shop admin del" });
            router.Register(
                "shop admin price",
                shopAdminPermission,
                "/sc shop admin price <group> <price>",
                ShopCommands.AdminPriceRoute,
                aliases: new[] { "shop admin set-price", "shop admin setprice" });
            router.Register(
                "shop admin rename",
                shopAdminPermission,
                "/sc shop admin rename <group> <name>",
                ShopCommands.AdminRenameRoute,
                aliases: new[] { "shop admin set-name", "shop admin setname" });
            router.Register(
                "shop admin group",
                shopAdminPermission,
                "/sc shop admin group <old> <new>",
                ShopCommands.AdminGroupRoute,
                aliases: new[] { "shop admin set-group", "shop admin setgroup" });
            router.Register(
                "shop admin clear",
                shopAdminPermission,
                "/sc shop admin clear",
                ShopCommands.AdminClearRoute);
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
