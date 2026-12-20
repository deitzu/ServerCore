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
                "eco",
                "servercore.help",
                "/sc eco help",
                (player, arguments) => HelpModule.ShowUnknownAction(
                    player, new[] { "eco" }, arguments, "economy"),
                helpText: "Browse balance, payment, leaderboard, and administration commands.",
                isHelpGroup: true);
            router.Register(
                "eco bal",
                "ecoshop.user.balance",
                "/sc eco bal [player]",
                EconomyCommands.Balance,
                helpText: "View your balance or look up another account. Legacy: /balance, /bal, /money.",
                aliases: new[] { "economy balance" });
            router.Register(
                "eco pay",
                "ecoshop.user.pay",
                "/sc eco pay <player> <amount>",
                EconomyCommands.Pay,
                helpText: "Send credits to an online, logged-in player. Legacy: /pay.",
                aliases: new[] { "economy pay" });
            router.Register(
                "eco lb",
                "ecoshop.user.balance",
                "/sc eco lb [limit]",
                EconomyCommands.Leaderboard,
                helpText: "Show the accounts with the highest balances. Legacy: /leaderboard, /lb.",
                aliases: new[] { "economy leaderboard", "eco leaderboard" });

            const string economyAdminPermission = "ecoshop.admin.manage";
            router.Register(
                "eco admin",
                economyAdminPermission,
                "/sc eco admin <give|take|set|reload> ...",
                (player, arguments) => HelpModule.ShowUnknownAction(
                    player, new[] { "eco", "admin" }, arguments, "economy admin"),
                helpText: "Manage player balances with the listed administrative actions.",
                aliases: new[] { "economy admin" });
            router.Register(
                "eco admin give",
                economyAdminPermission,
                "/sc eco admin give <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("give", arguments)),
                helpText: "Add credits to a player's balance. Legacy: /eco give.",
                aliases: new[] { "economy admin give" });
            router.Register(
                "eco admin take",
                economyAdminPermission,
                "/sc eco admin take <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("take", arguments)),
                helpText: "Remove credits from a player's balance. Legacy: /eco take.",
                aliases: new[] { "economy admin take" });
            router.Register(
                "eco admin set",
                economyAdminPermission,
                "/sc eco admin set <player> <amount>",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("set", arguments)),
                helpText: "Set a player's balance. Legacy: /eco set.",
                aliases: new[] { "economy admin set" });
            router.Register(
                "eco admin reload",
                economyAdminPermission,
                "/sc eco admin reload",
                (player, arguments) => EconomyCommands.AdminEco(player, PrependSubcommand("reload", arguments)),
                helpText: "Reload the economy configuration. Legacy: /eco reload.",
                aliases: new[] { "economy admin reload" });

            const string shopPermission = "ecoshop.user.shop";
            const string shopAdminPermission = "ecoshop.admin.manage";

            // The bare shop route is a shortcut for the public rank list.
            router.Register(
                "shop list",
                shopPermission,
                "/sc shop list",
                ShopCommands.ShowShopList,
                helpText: "List available ranks. Legacy: /shop, /ranks.",
                aliases: new[] { "shop" });
            router.Register(
                "shop info",
                shopPermission,
                "/sc shop info <rank>",
                ShopCommands.ShowRankInfoRoute,
                helpText: "View a rank's price, group, and permissions. Legacy: /shop info.");
            router.Register(
                "shop buy",
                "ecoshop.user.buy",
                "/sc shop buy <rank>",
                ShopCommands.BuyRankRoute,
                helpText: "Purchase a configured rank. Legacy: /buyrank.");

            // Legacy /shop is gated by ecoshop.user.shop before its handler checks
            // ecoshop.admin.manage. The route handlers preserve both requirements.
            router.Register(
                "shop admin",
                shopAdminPermission,
                "/sc shop admin <list|add|remove|price|rename|group|clear> ...",
                ShopCommands.ShowShopAdminHelp,
                helpText: "Manage shop ranks with the listed administrative actions.",
                additionalPermission: shopPermission);
            router.Register(
                "shop admin list",
                shopAdminPermission,
                "/sc shop admin list",
                ShopCommands.AdminListRoute,
                helpText: "List all configured shop ranks.",
                additionalPermission: shopPermission);
            router.Register(
                "shop admin add",
                shopAdminPermission,
                "/sc shop admin add <group> <name> <price>",
                ShopCommands.AdminAddRoute,
                helpText: "Add a rank mapped to a TShock group.",
                additionalPermission: shopPermission);
            router.Register(
                "shop admin remove",
                shopAdminPermission,
                "/sc shop admin remove <group>",
                ShopCommands.AdminRemoveRoute,
                helpText: "Remove a rank from the shop. Alias: /sc shop admin del.",
                additionalPermission: shopPermission,
                aliases: new[] { "shop admin del" });
            router.Register(
                "shop admin price",
                shopAdminPermission,
                "/sc shop admin price <group> <price>",
                ShopCommands.AdminPriceRoute,
                helpText: "Change a rank's price. Aliases: set-price, setprice.",
                additionalPermission: shopPermission,
                aliases: new[] { "shop admin set-price", "shop admin setprice" });
            router.Register(
                "shop admin rename",
                shopAdminPermission,
                "/sc shop admin rename <group> <name>",
                ShopCommands.AdminRenameRoute,
                helpText: "Change a rank's display name. Aliases: set-name, setname.",
                additionalPermission: shopPermission,
                aliases: new[] { "shop admin set-name", "shop admin setname" });
            router.Register(
                "shop admin group",
                shopAdminPermission,
                "/sc shop admin group <old> <new>",
                ShopCommands.AdminGroupRoute,
                helpText: "Change the TShock group assigned to a rank. Aliases: set-group, setgroup.",
                additionalPermission: shopPermission,
                aliases: new[] { "shop admin set-group", "shop admin setgroup" });
            router.Register(
                "shop admin clear",
                shopAdminPermission,
                "/sc shop admin clear",
                ShopCommands.AdminClearRoute,
                helpText: "Remove every configured rank from the shop.",
                additionalPermission: shopPermission);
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
