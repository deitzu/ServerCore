using TShockAPI;

namespace ServerCore.Economy.Commands
{
    public static class EconomyCommands
    {
        public static void Balance(CommandArgs args)
        {
            if (args.Parameters.Count > 0 && args.Parameters[0].ToLower() == "help")
            {
                args.Player.SendInfoMessage("--- Economy Help ---");
                args.Player.SendInfoMessage("/balance [player] - Check your current balance or another player's.");
                args.Player.SendInfoMessage("/pay <player> <amount> - Send money to another player.");
                args.Player.SendInfoMessage("/lb [number] - View the highest balance leaderboard.");
                return;
            }

            // Check own balance if no parameters
            if (args.Parameters.Count == 0)
            {
                if (args.Player.Account == null)
                {
                    args.Player.SendErrorMessage("You must be logged in to check your balance.");
                    return;
                }

                int balance = EcoShopModule.DB.GetBalance(args.Player.Account.ID, EcoShopModule.Config.DefaultBalance);
                args.Player.SendSuccessMessage($"Your balance: {EcoShopModule.FormatCurrency(balance)}");
                return;
            }

            // Check other player's balance
            string targetName = args.Parameters[0];
            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                args.Player.SendErrorMessage($"User '{targetName}' not found.");
                return;
            }

            int targetBalance = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
            args.Player.SendSuccessMessage($"{user.Name}'s balance: {EcoShopModule.FormatCurrency(targetBalance)}");
        }

        public static void Leaderboard(CommandArgs args)
        {
            int limit = 5;
            if (args.Parameters.Count > 0 && int.TryParse(args.Parameters[0], out int customLimit))
            {
                limit = Math.Clamp(customLimit, 1, 20);
            }

            var topBalances = EcoShopModule.DB.GetTopBalances(limit);
            if (topBalances.Count == 0)
            {
                args.Player.SendErrorMessage("Leaderboard is empty.");
                return;
            }

            args.Player.SendInfoMessage($"--- Top {topBalances.Count} Balances ---");
            for (int i = 0; i < topBalances.Count; i++)
            {
                args.Player.SendInfoMessage($"{i + 1}. {topBalances[i].Key}: {EcoShopModule.FormatCurrency(topBalances[i].Value)}");
            }
        }

        public static void Pay(CommandArgs args)
        {
            if (args.Player.Account == null)
            {
                args.Player.SendErrorMessage("You must be logged in to use this command.");
                return;
            }

            if (args.Parameters.Count < 2)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /pay <player> <amount>");
                return;
            }

            string targetName = args.Parameters[0];
            if (!int.TryParse(args.Parameters[1], out int amount) || amount <= 0)
            {
                args.Player.SendErrorMessage("Invalid amount! Please enter a positive integer.");
                return;
            }

            var players = TSPlayer.FindByNameOrID(targetName);
            if (players.Count == 0)
            {
                args.Player.SendErrorMessage("Invalid player!");
                return;
            }
            if (players.Count > 1)
            {
                args.Player.SendMultipleMatchError(players.Select(p => p.Name));
                return;
            }

            TSPlayer target = players[0];
            if (target.Account == null)
            {
                args.Player.SendErrorMessage("Target player must be logged in.");
                return;
            }

            if (target.Account.ID == args.Player.Account.ID)
            {
                args.Player.SendErrorMessage("You cannot pay yourself!");
                return;
            }

            int senderBalance = EcoShopModule.DB.GetBalance(args.Player.Account.ID, EcoShopModule.Config.DefaultBalance);
            if (senderBalance < amount)
            {
                args.Player.SendErrorMessage("Insufficient funds!");
                return;
            }

            int targetBalance = EcoShopModule.DB.GetBalance(target.Account.ID, EcoShopModule.Config.DefaultBalance);
            if ((long)targetBalance + amount > int.MaxValue)
            {
                args.Player.SendErrorMessage("The target balance would exceed the supported maximum.");
                return;
            }

            EcoShopModule.DB.UpdateBalance(args.Player.Account.ID, -amount);
            EcoShopModule.DB.UpdateBalance(target.Account.ID, amount);

            args.Player.SendSuccessMessage($"You paid {EcoShopModule.FormatCurrency(amount)} to {target.Name}.");
            target.SendSuccessMessage($"{args.Player.Name} paid you {EcoShopModule.FormatCurrency(amount)}.");
        }

        public static void AdminEco(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Invalid syntax! Subcommands: give, take, set, reload");
                return;
            }

            string subCommand = args.Parameters[0].ToLower();

            if (subCommand == "help")
            {
                args.Player.SendInfoMessage("--- EcoShopModule.Admin Help ---");
                args.Player.SendInfoMessage("/eco give <player> <amount> - Adds money to a player's balance.");
                args.Player.SendInfoMessage("/eco take <player> <amount> - Removes money from a player's balance.");
                args.Player.SendInfoMessage("/eco set <player> <amount> - Sets a player's balance to a specific amount.");
                args.Player.SendInfoMessage("/eco reload - Reloads the plugin configuration (ecoshop.json).");
                return;
            }

            if (subCommand == "reload")
            {
                EcoShopModule.Config = EcoConfig.Read();
                args.Player.SendSuccessMessage("EcoShopModule.configuration reloaded.");
                return;
            }

            if (args.Parameters.Count < 3)
            {
                args.Player.SendErrorMessage($"Invalid syntax! Proper syntax: /eco {subCommand} <player> <amount>");
                return;
            }

            string targetName = args.Parameters[1];
            if (!int.TryParse(args.Parameters[2], out int amount))
            {
                args.Player.SendErrorMessage("Invalid amount!");
                return;
            }

            if ((subCommand == "give" || subCommand == "take") && amount <= 0)
            {
                args.Player.SendErrorMessage("Give and take amounts must be positive.");
                return;
            }

            if (subCommand == "set" && amount < 0)
            {
                args.Player.SendErrorMessage("Balance cannot be negative.");
                return;
            }

            if (subCommand != "give" && subCommand != "take" && subCommand != "set")
            {
                args.Player.SendErrorMessage("Invalid subcommand! Use: give, take, set, reload");
                return;
            }

            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                args.Player.SendErrorMessage("User not found!");
                return;
            }

            switch (subCommand)
            {
                case "give":
                {
                    int currentBalance = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
                    if ((long)currentBalance + amount > int.MaxValue)
                    {
                        args.Player.SendErrorMessage("The resulting balance would exceed the supported maximum.");
                        return;
                    }
                    EcoShopModule.DB.UpdateBalance(user.ID, amount);
                    args.Player.SendSuccessMessage($"Gave {EcoShopModule.FormatCurrency(amount)} to {user.Name}.");
                    break;
                }
                case "take":
                {
                    int balanceBeforeTake = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
                    if ((long)balanceBeforeTake - amount < int.MinValue)
                    {
                        args.Player.SendErrorMessage("The resulting balance would be below the supported minimum.");
                        return;
                    }
                    EcoShopModule.DB.UpdateBalance(user.ID, -amount);
                    args.Player.SendSuccessMessage($"Took {EcoShopModule.FormatCurrency(amount)} from {user.Name}.");
                    break;
                }
                case "set":
                    EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance); // Ensure user exists in table
                    EcoShopModule.DB.SetBalance(user.ID, amount);
                    args.Player.SendSuccessMessage($"Set {user.Name}'s balance to {EcoShopModule.FormatCurrency(amount)}.");
                    break;
                default:
                    args.Player.SendErrorMessage("Invalid subcommand! Use: give, take, set, reload");
                    break;
            }
        }
    }
}
