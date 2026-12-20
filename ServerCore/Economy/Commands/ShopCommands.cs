using ServerCore;
using TShockAPI;

namespace ServerCore.Economy.Commands
{
    public static class ShopCommands
    {
        private const string ShopPermission = "ecoshop.user.shop";
        private const string AdminPermission = "ecoshop.admin.manage";

        public static void ListShop(CommandArgs args)
        {
            TSPlayer player = args.Player;
            IReadOnlyList<string> parameters = args.Parameters;

            if (parameters.Count > 0 && parameters[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ShowHelp(player);
                return;
            }

            if (parameters.Count > 0 &&
                parameters[0].Equals("info", StringComparison.OrdinalIgnoreCase))
            {
                ShowRankInfo(player, parameters.Skip(1).ToArray());
                return;
            }

            if (parameters.Count > 0 && player.HasPermission(AdminPermission))
            {
                switch (parameters[0].ToLowerInvariant())
                {
                    case "list":
                        AdminList(player);
                        return;
                    case "clear":
                        AdminClear(player);
                        return;
                    case "add":
                        AdminAdd(player, parameters.Skip(1).ToArray());
                        return;
                    case "del":
                        AdminRemove(player, parameters.Skip(1).ToArray());
                        return;
                    case "setprice":
                        AdminPrice(player, parameters.Skip(1).ToArray());
                        return;
                    case "setname":
                        AdminRename(player, parameters.Skip(1).ToArray());
                        return;
                    case "setgroup":
                        AdminGroup(player, parameters.Skip(1).ToArray());
                        return;
                }
            }

            ShowPublicShop(player);
        }

        public static void BuyRank(CommandArgs args) =>
            BuyRank(args.Player, args.Parameters);

        internal static void ShowShopList(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count != 0)
            {
                ScChat.SendError(player, "Syntax: /sc shop list");
                return;
            }

            ShowPublicShop(player);
        }

        internal static void ShowRankInfoRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            ShowRankInfo(player, arguments);

        internal static void BuyRankRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            BuyRank(player, arguments);

        internal static void ShowShopAdminHelp(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            ScChat.SendHeader(player, "Shop Administration");
            player.SendInfoMessage(ScChat.Command("/sc shop admin list", "List configured ranks."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin add <group> <name> <price>", "Add a rank."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin remove <group>", "Remove a rank."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin price <group> <price>", "Change a rank price. Aliases: set-price, setprice."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin rename <group> <name>", "Change a rank display name. Aliases: set-name, setname."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin group <old> <new>", "Change the TShock group assigned to a rank. Aliases: set-group, setgroup."));
            player.SendInfoMessage(ScChat.Command("/sc shop admin clear", "Remove all ranks."));
            player.SendInfoMessage(ScChat.Command("/shop <add|del|setprice|setname|setgroup|list|clear>", "Legacy shop administration syntax."));
            if (arguments.Count > 0)
                ScChat.SendError(player, $"Unknown shop admin action '{arguments[0]}'.");
        }

        internal static void AdminListRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (CanManageShop(player))
                ShowAdminList(player);
        }

        internal static void AdminAddRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminAdd(player, arguments);

        internal static void AdminRemoveRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminRemove(player, arguments);

        internal static void AdminPriceRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminPrice(player, arguments);

        internal static void AdminRenameRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminRename(player, arguments);

        internal static void AdminGroupRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminGroup(player, arguments);

        internal static void AdminClearRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            AdminClear(player);

        private static void ShowHelp(TSPlayer player)
        {
            ScChat.SendHeader(player, "Shop Help");
            player.SendInfoMessage(ScChat.Command("/sc shop list", "List ranks. Alias: /sc shop; legacy: /shop, /ranks."));
            player.SendInfoMessage(ScChat.Command("/sc shop info <rank>", "View rank details. Legacy: /shop info <rank>."));
            player.SendInfoMessage(ScChat.Command("/sc shop buy <rank>", "Purchase a rank. Legacy: /buyrank <rank>."));

            if (player.HasPermission(AdminPermission) && player.HasPermission(ShopPermission))
            {
                player.SendInfoMessage(ScChat.Section("Administration"));
                player.SendInfoMessage(ScChat.Command("/sc shop admin <action> ...", "Manage shop ranks."));
                player.SendInfoMessage(ScChat.Command("/shop add|del|setprice|setname|setgroup|clear|list", "Legacy admin syntax."));
            }
        }

        private static void ShowPublicShop(TSPlayer player)
        {
            ScChat.SendHeader(player, "Rank Shop");
            if (EcoShopModule.Config.Ranks.Count == 0)
            {
                ScChat.SendWarning(player, "No ranks are currently available in the shop.");
                return;
            }

            foreach (RankItem rank in EcoShopModule.Config.Ranks)
            {
                player.SendInfoMessage(
                    $"{ScChat.Color(ScChat.SecondaryColor, "Rank:")} {rank.DisplayName} ({rank.GroupName}) " +
                    $"{ScChat.Color(ScChat.SecondaryColor, "Price:")} {EcoShopModule.FormatCurrency(rank.Price)}");
            }

            player.SendInfoMessage(ScChat.Command("/sc shop info <rank>", "View rank details."));
            player.SendInfoMessage(ScChat.Command("/sc shop buy <rank>", "Purchase a rank."));
        }

        private static void ShowRankInfo(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count < 1)
            {
                ScChat.SendError(player, "Syntax: /sc shop info <rank>");
                return;
            }

            string inputRank = arguments[0];
            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(inputRank, StringComparison.OrdinalIgnoreCase) ||
                r.DisplayName.Equals(inputRank, StringComparison.OrdinalIgnoreCase));

            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{inputRank}' not found in the shop.");
                return;
            }

            var tshockGroup = TShock.Groups.GetGroupByName(rank.GroupName);
            if (tshockGroup == null)
            {
                ScChat.SendError(player, $"The TShock group '{rank.GroupName}' does not exist on this server.");
                return;
            }

            ScChat.SendHeader(player, "Rank Info");
            player.SendInfoMessage($"{ScChat.Color(ScChat.SecondaryColor, "Name:")} {rank.DisplayName}");
            player.SendInfoMessage(ScChat.Field("Group", rank.GroupName));
            player.SendInfoMessage(ScChat.Field("Price", EcoShopModule.FormatCurrency(rank.Price)));
            string prefix = string.IsNullOrEmpty(tshockGroup.Prefix) ? "(none)" : tshockGroup.Prefix;
            string suffix = string.IsNullOrEmpty(tshockGroup.Suffix) ? "(none)" : tshockGroup.Suffix;
            player.SendInfoMessage($"{ScChat.Color(ScChat.SecondaryColor, "Prefix:")} {prefix}");
            player.SendInfoMessage($"{ScChat.Color(ScChat.SecondaryColor, "Suffix:")} {suffix}");

            var allPerms = tshockGroup.TotalPermissions;
            var commandGroups = TShockAPI.Commands.ChatCommands
                .Where(c => c.Permissions.Any(p => allPerms.Contains(p)))
                .GroupBy(c => string.Join(", ", c.Permissions.OrderBy(p => p)))
                .ToList();

            var nonCommandPerms = allPerms
                .Where(p => !TShockAPI.Commands.ChatCommands.Any(c => c.Permissions.Contains(p)))
                .OrderBy(p => p)
                .ToList();

            player.SendInfoMessage(ScChat.Section("Accessible Commands"));
            if (commandGroups.Count > 0)
            {
                foreach (var group in commandGroups)
                {
                    var commands = group.Select(command =>
                    {
                        string aliases = command.Names.Count > 1
                            ? " (" + string.Join(", ", command.Names.Where(name => name != command.Name)) + ")"
                            : "";
                        return "/" + command.Name + aliases;
                    });
                    player.SendInfoMessage(ScChat.Field("Commands", string.Join(", ", commands)));
                }
            }
            else
            {
                player.SendInfoMessage(ScChat.Field("Commands", "None"));
            }

            player.SendInfoMessage(ScChat.Section("Other Permissions"));
            if (nonCommandPerms.Count > 0)
            {
                foreach (string permission in nonCommandPerms)
                    player.SendInfoMessage(ScChat.Field("Permission", permission));
            }
            else
            {
                player.SendInfoMessage(ScChat.Field("Permissions", "None"));
            }
        }

        private static void BuyRank(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (player.Account == null)
            {
                ScChat.SendError(player, "You must be logged in to purchase a rank.");
                return;
            }

            if (parameters.Count < 1)
            {
                ScChat.SendError(player, "Syntax: /sc shop buy <rank>");
                return;
            }

            string inputRank = parameters[0];
            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(inputRank, StringComparison.OrdinalIgnoreCase) ||
                r.DisplayName.Equals(inputRank, StringComparison.OrdinalIgnoreCase));

            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{inputRank}' not found in the shop.");
                return;
            }

            if (rank.Price < 0)
            {
                ScChat.SendError(player, "This rank has an invalid price. Contact an administrator.");
                return;
            }

            if (TShock.Groups.GetGroupByName(rank.GroupName) == null)
            {
                ScChat.SendError(player, $"The TShock group '{rank.GroupName}' does not exist on this server.");
                return;
            }

            if (player.Group.Name.Equals(rank.GroupName, StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, "You already have this rank.");
                return;
            }

            int balance = EcoShopModule.DB.GetBalance(player.Account.ID, EcoShopModule.Config.DefaultBalance);
            if (balance < rank.Price)
            {
                ScChat.SendError(player, $"Insufficient funds. You need {EcoShopModule.FormatCurrency(rank.Price)}.");
                return;
            }

            EcoShopModule.DB.UpdateBalance(player.Account.ID, -rank.Price);
            TShock.UserAccounts.SetUserGroup(player.Account, rank.GroupName);
            ScChat.SendSuccess(player, $"Purchased {rank.DisplayName} for {EcoShopModule.FormatCurrency(rank.Price)}.");
            TShock.Log.Info($"{player.Name} purchased rank {rank.DisplayName} ({rank.GroupName}) for {rank.Price}.");
        }

        private static bool CanManageShop(TSPlayer player)
        {
            if (!player.HasPermission(ShopPermission))
            {
                ScChat.SendError(player, "You do not have permission to access the shop administration commands.");
                return false;
            }

            if (!player.HasPermission(AdminPermission))
            {
                ScChat.SendError(player, "You do not have permission to manage the shop.");
                return false;
            }

            return true;
        }

        private static void AdminList(TSPlayer player)
        {
            if (CanManageShop(player))
                ShowAdminList(player);
        }

        private static void ShowAdminList(TSPlayer player)
        {
            ScChat.SendHeader(player, "Shop Rank List");
            if (EcoShopModule.Config.Ranks.Count == 0)
            {
                ScChat.SendWarning(player, "The shop has no configured ranks.");
                return;
            }

            foreach (RankItem rank in EcoShopModule.Config.Ranks)
            {
                player.SendInfoMessage(
                    $"{ScChat.Color(ScChat.SecondaryColor, "Group:")} {rank.GroupName} " +
                    $"({rank.DisplayName}) {ScChat.Color(ScChat.SecondaryColor, "Price:")} " +
                    EcoShopModule.FormatCurrency(rank.Price));
            }
        }

        private static void AdminAdd(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            if (arguments.Count < 3)
            {
                ScChat.SendError(player, "Syntax: /sc shop admin add <group> <name> <price>");
                return;
            }

            string group = arguments[0];
            string display = arguments[1];
            if (!int.TryParse(arguments[2], out int price) || price < 0)
            {
                ScChat.SendError(player, "Invalid price. Prices must be zero or greater.");
                return;
            }

            if (TShock.Groups.GetGroupByName(group) == null)
            {
                ScChat.SendError(player, $"TShock group '{group}' does not exist.");
                return;
            }

            if (EcoShopModule.Config.Ranks.Any(r => r.GroupName.Equals(group, StringComparison.OrdinalIgnoreCase)))
            {
                ScChat.SendError(player, $"Rank '{group}' already exists in the shop.");
                return;
            }

            EcoShopModule.Config.Ranks.Add(new RankItem { GroupName = group, DisplayName = display, Price = price });
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, $"Added '{display}' ({group}) to the shop for {EcoShopModule.FormatCurrency(price)}.");
        }

        private static void AdminRemove(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            if (arguments.Count < 1)
            {
                ScChat.SendError(player, "Syntax: /sc shop admin remove <group>");
                return;
            }

            string group = arguments[0];
            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(group, StringComparison.OrdinalIgnoreCase));
            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{group}' not found in the shop.");
                return;
            }

            EcoShopModule.Config.Ranks.Remove(rank);
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, $"Removed rank '{group}' from the shop.");
        }

        private static void AdminPrice(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            if (arguments.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc shop admin price <group> <price>");
                return;
            }

            string group = arguments[0];
            if (!int.TryParse(arguments[1], out int price) || price < 0)
            {
                ScChat.SendError(player, "Invalid price. Prices must be zero or greater.");
                return;
            }

            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(group, StringComparison.OrdinalIgnoreCase));
            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{group}' not found in the shop.");
                return;
            }

            rank.Price = price;
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, $"Updated price for '{group}' to {EcoShopModule.FormatCurrency(price)}.");
        }

        private static void AdminRename(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            if (arguments.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc shop admin rename <group> <name>");
                return;
            }

            string group = arguments[0];
            string name = arguments[1];
            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(group, StringComparison.OrdinalIgnoreCase));
            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{group}' not found in the shop.");
                return;
            }

            rank.DisplayName = name;
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, $"Renamed '{group}' to '{name}'.");
        }

        private static void AdminGroup(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!CanManageShop(player))
                return;

            if (arguments.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc shop admin group <old> <new>");
                return;
            }

            string oldGroup = arguments[0];
            string newGroup = arguments[1];
            RankItem? rank = EcoShopModule.Config.Ranks.FirstOrDefault(r =>
                r.GroupName.Equals(oldGroup, StringComparison.OrdinalIgnoreCase));
            if (rank == null)
            {
                ScChat.SendError(player, $"Rank '{oldGroup}' not found in the shop.");
                return;
            }

            if (EcoShopModule.Config.Ranks.Any(r => r.GroupName.Equals(newGroup, StringComparison.OrdinalIgnoreCase)))
            {
                ScChat.SendError(player, $"A rank for group '{newGroup}' already exists.");
                return;
            }

            if (TShock.Groups.GetGroupByName(newGroup) == null)
            {
                ScChat.SendError(player, $"TShock group '{newGroup}' does not exist.");
                return;
            }

            rank.GroupName = newGroup;
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, $"Updated group for '{oldGroup}' to '{newGroup}'.");
        }

        private static void AdminClear(TSPlayer player)
        {
            if (!CanManageShop(player))
                return;

            EcoShopModule.Config.Ranks.Clear();
            EcoShopModule.Config.Write();
            ScChat.SendSuccess(player, "Shop cleared successfully.");
        }
    }
}
