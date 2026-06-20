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
                return;
            }

            if (args.Parameters.Count >= 2 && args.Parameters[0].ToLower() == "info")
            {
                ShowRankInfo(args);
                return;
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
                        string aliases = c.Names.Count > 1 ? " (" + string.Join(", ", c.Names.Where(n => n != c.Name)) + ")" : "";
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
