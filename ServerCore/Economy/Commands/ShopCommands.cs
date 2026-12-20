using TShockAPI;
using System.Linq;
using System.Collections.Generic;

namespace ServerCore.Economy.Commands
{
    public static class ShopCommands
    {
        public static void ListShop(CommandArgs args)
        {
            if (args.Parameters.Count > 0 && args.Parameters[0].ToLower() == "help")
            {
                args.Player.SendInfoMessage("--- Shop Help ---");
                args.Player.SendInfoMessage("/shop - List all ranks available for purchase.");
                args.Player.SendInfoMessage("/shop info <rankName> - View detailed info about a rank.");
                args.Player.SendInfoMessage("/buyrank <rankName> - Buy a specific rank from the shop.");
                if (args.Player.HasPermission("ecoshop.admin.manage"))
                {
                    args.Player.SendInfoMessage("/shop add <group> <displayName> <price> - Add rank to shop.");
                    args.Player.SendInfoMessage("/shop del <group> - Remove rank from shop.");
                    args.Player.SendInfoMessage("/shop setprice <group> <price> - Update rank price.");
                    args.Player.SendInfoMessage("/shop setname <group> <newDisplayName> - Update rank display name.");
                    args.Player.SendInfoMessage("/shop setgroup <oldGroup> <newGroup> - Change rank's TShock group.");
                    args.Player.SendInfoMessage("/shop clear - Remove all ranks from shop.");
                    args.Player.SendInfoMessage("/shop list - Detailed admin rank list.");
                }
                return;
            }

            if (args.Parameters.Count >= 1)
            {
                string sub = args.Parameters[0].ToLower();
                if (sub == "info" && args.Parameters.Count >= 2)
                {
                    ShowRankInfo(args);
                    return;
                }

                if (args.Player.HasPermission("ecoshop.admin.manage"))
                {
                    switch (sub)
                    {
                        case "list":
                            args.Player.SendInfoMessage("--- Admin Rank List ---");
                            foreach (var r in EcoShopModule.Config.Ranks)
                            {
                                args.Player.SendInfoMessage($"Group: {r.GroupName} | Display: {r.DisplayName} | Price: {r.Price}");
                            }
                            return;

                        case "clear":
                            EcoShopModule.Config.Ranks.Clear();
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage("Shop cleared successfully.");
                            return;

                        case "add":
                            if (args.Parameters.Count < 4)
                            {
                                args.Player.SendErrorMessage("Syntax: /shop add <group> <displayName> <price>");
                                return;
                            }
                            string group = args.Parameters[1];
                            string display = args.Parameters[2];
                            if (!int.TryParse(args.Parameters[3], out int price) || price < 0)
                            {
                                args.Player.SendErrorMessage("Invalid price. Prices must be zero or greater.");
                                return;
                            }
                            if (TShock.Groups.GetGroupByName(group) == null)
                            {
                                args.Player.SendErrorMessage($"TShock group '{group}' does not exist.");
                                return;
                            }
                            if (EcoShopModule.Config.Ranks.Any(r => r.GroupName.Equals(group, StringComparison.OrdinalIgnoreCase)))
                            {
                                args.Player.SendErrorMessage($"Rank '{group}' already exists in shop.");
                                return;
                            }
                            EcoShopModule.Config.Ranks.Add(new RankItem { GroupName = group, DisplayName = display, Price = price });
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage($"Added '{display}' ({group}) to shop for {EcoShopModule.FormatCurrency(price)}.");
                            return;

                        case "del":
                            if (args.Parameters.Count < 2)
                            {
                                args.Player.SendErrorMessage("Syntax: /shop del <group>");
                                return;
                            }
                            string delGroup = args.Parameters[1];
                            var toRemove = EcoShopModule.Config.Ranks.FirstOrDefault(r => r.GroupName.Equals(delGroup, StringComparison.OrdinalIgnoreCase));
                            if (toRemove == null)
                            {
                                args.Player.SendErrorMessage($"Rank '{delGroup}' not found in shop.");
                                return;
                            }
                            EcoShopModule.Config.Ranks.Remove(toRemove);
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage($"Removed rank '{delGroup}' from shop.");
                            return;

                        case "setprice":
                            if (args.Parameters.Count < 3)
                            {
                                args.Player.SendErrorMessage("Syntax: /shop setprice <group> <price>");
                                return;
                            }
                            string priceGroup = args.Parameters[1];
                            if (!int.TryParse(args.Parameters[2], out int newPrice) || newPrice < 0)
                            {
                                args.Player.SendErrorMessage("Invalid price. Prices must be zero or greater.");
                                return;
                            }
                            var rPrice = EcoShopModule.Config.Ranks.FirstOrDefault(r => r.GroupName.Equals(priceGroup, StringComparison.OrdinalIgnoreCase));
                            if (rPrice == null)
                            {
                                args.Player.SendErrorMessage($"Rank '{priceGroup}' not found in shop.");
                                return;
                            }
                            rPrice.Price = newPrice;
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage($"Updated price for '{priceGroup}' to {EcoShopModule.FormatCurrency(newPrice)}.");
                            return;

                        case "setname":
                            if (args.Parameters.Count < 3)
                            {
                                args.Player.SendErrorMessage("Syntax: /shop setname <group> <newDisplayName>");
                                return;
                            }
                            string nameGroup = args.Parameters[1];
                            string newName = args.Parameters[2];
                            var rName = EcoShopModule.Config.Ranks.FirstOrDefault(r => r.GroupName.Equals(nameGroup, StringComparison.OrdinalIgnoreCase));
                            if (rName == null)
                            {
                                args.Player.SendErrorMessage($"Rank '{nameGroup}' not found in shop.");
                                return;
                            }
                            rName.DisplayName = newName;
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage($"Updated display name for '{nameGroup}' to '{newName}'.");
                            return;

                        case "setgroup":
                            if (args.Parameters.Count < 3)
                            {
                                args.Player.SendErrorMessage("Syntax: /shop setgroup <oldGroup> <newGroup>");
                                return;
                            }
                            string oldG = args.Parameters[1];
                            string newG = args.Parameters[2];
                            var rGrp = EcoShopModule.Config.Ranks.FirstOrDefault(r => r.GroupName.Equals(oldG, StringComparison.OrdinalIgnoreCase));
                            if (rGrp == null)
                            {
                                args.Player.SendErrorMessage($"Rank '{oldG}' not found in shop.");
                                return;
                            }
                            if (EcoShopModule.Config.Ranks.Any(r => r.GroupName.Equals(newG, StringComparison.OrdinalIgnoreCase)))
                            {
                                args.Player.SendErrorMessage($"A rank for group '{newG}' already exists.");
                                return;
                            }
                            if (TShock.Groups.GetGroupByName(newG) == null)
                            {
                                args.Player.SendErrorMessage($"TShock group '{newG}' does not exist.");
                                return;
                            }
                            rGrp.GroupName = newG;
                            EcoShopModule.Config.Write();
                            args.Player.SendSuccessMessage($"Updated group for '{oldG}' to '{newG}'.");
                            return;
                    }
                }
            }

            args.Player.SendInfoMessage("--- Rank Shop ---");
            if (EcoShopModule.Config.Ranks.Count == 0)
            {
                args.Player.SendErrorMessage("No ranks available in the shop.");
                return;
            }

            foreach (var rank in EcoShopModule.Config.Ranks)
            {
                args.Player.SendInfoMessage($"{rank.DisplayName} ({rank.GroupName}): {EcoShopModule.FormatCurrency(rank.Price)}");
            }
            args.Player.SendInfoMessage("Use /shop info <rankName> for details or /buyrank <rankName> to purchase.");
        }

        private static void ShowRankInfo(CommandArgs args)
        {
            string inputRank = args.Parameters[1];
            var rank = EcoShopModule.Config.Ranks.FirstOrDefault(r => 
                r.GroupName.Equals(inputRank, StringComparison.OrdinalIgnoreCase) || 
                r.DisplayName.Equals(inputRank, StringComparison.OrdinalIgnoreCase));

            if (rank == null)
            {
                args.Player.SendErrorMessage($"Rank '{inputRank}' not found in the shop.");
                return;
            }

            var tshockGroup = TShock.Groups.GetGroupByName(rank.GroupName);
            if (tshockGroup == null)
            {
                args.Player.SendErrorMessage($"The TShock group '{rank.GroupName}' does not exist on this server.");
                return;
            }

            args.Player.SendInfoMessage($"--- Rank Info: {rank.DisplayName} ---");
            args.Player.SendInfoMessage($"Price: {EcoShopModule.FormatCurrency(rank.Price)}");
            args.Player.SendInfoMessage($"Prefix: '{tshockGroup.Prefix}'");
            args.Player.SendInfoMessage($"Suffix: '{tshockGroup.Suffix}'");

            // Permissions logic
            var allPerms = tshockGroup.TotalPermissions;
            var commandGroups = TShockAPI.Commands.ChatCommands
                .Where(c => c.Permissions.Any(p => allPerms.Contains(p)))
                .GroupBy(c => string.Join(", ", c.Permissions.OrderBy(p => p)))
                .ToList();

            var nonCommandPerms = allPerms.Where(p => !TShockAPI.Commands.ChatCommands.Any(c => c.Permissions.Contains(p))).OrderBy(p => p).ToList();

            args.Player.SendInfoMessage("--- Accessible Commands ---");
            if (commandGroups.Count > 0)
            {
                foreach (var g in commandGroups)
                {
                    var cmdDisplayList = g.Select(c => 
                    {
                        string aliases = c.Names.Count > 1 ? "(" + string.Join(", ", c.Names.Where(n => n != c.Name)) + ")" : "";
                        return "/" + c.Name + aliases;
                    });
                    args.Player.SendInfoMessage(string.Join(", ", cmdDisplayList));
                }
            }
            else
            {
                args.Player.SendInfoMessage("None");
            }

            args.Player.SendInfoMessage("--- Other Permissions (no command) ---");
            if (nonCommandPerms.Count > 0)
                nonCommandPerms.ForEach(p => args.Player.SendInfoMessage(p));
            else
                args.Player.SendInfoMessage("None");
        }

        public static void BuyRank(CommandArgs args)
        {
            if (args.Player.Account == null)
            {
                args.Player.SendErrorMessage("You must be logged in to purchase a rank.");
                return;
            }

            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /buyrank <rankName>");
                return;
            }

            string inputRank = args.Parameters[0];
            var rank = EcoShopModule.Config.Ranks.FirstOrDefault(r => 
                r.GroupName.Equals(inputRank, StringComparison.OrdinalIgnoreCase) || 
                r.DisplayName.Equals(inputRank, StringComparison.OrdinalIgnoreCase));

            if (rank == null)
            {
                args.Player.SendErrorMessage($"Rank '{inputRank}' not found in the shop.");
                return;
            }

            if (rank.Price < 0)
            {
                args.Player.SendErrorMessage("This rank has an invalid price. Contact an administrator.");
                return;
            }

            if (TShock.Groups.GetGroupByName(rank.GroupName) == null)
            {
                args.Player.SendErrorMessage($"The TShock group '{rank.GroupName}' does not exist on this server.");
                return;
            }

            if (args.Player.Group.Name.Equals(rank.GroupName, StringComparison.OrdinalIgnoreCase))
            {
                args.Player.SendErrorMessage("You already have this rank!");
                return;
            }

            int balance = EcoShopModule.DB.GetBalance(args.Player.Account.ID, EcoShopModule.Config.DefaultBalance);
            if (balance < rank.Price)
            {
                args.Player.SendErrorMessage($"Insufficient funds! You need {EcoShopModule.FormatCurrency(rank.Price)}.");
                return;
            }

            EcoShopModule.DB.UpdateBalance(args.Player.Account.ID, -rank.Price);
            TShock.UserAccounts.SetUserGroup(args.Player.Account, rank.GroupName);
            args.Player.SendSuccessMessage($"Successfully purchased rank {rank.DisplayName}!");
            TShock.Log.Info($"{args.Player.Name} purchased rank {rank.DisplayName} ({rank.GroupName}) for {rank.Price}.");
        }
    }
}
