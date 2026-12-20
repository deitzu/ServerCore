using TShockAPI;
using ServerCore;

namespace ServerCore.Economy.Commands
{
    public static class EconomyCommands
    {
        public static void Balance(CommandArgs args) =>
            Balance(args.Player, args.Parameters);

        internal static void Balance(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (parameters.Count > 0 &&
                parameters[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendHeader(player, "Economy Help");
                player.SendInfoMessage(ScChat.Command("/sc eco bal [player]", "Check your balance or another player's."));
                player.SendInfoMessage(ScChat.Command("/sc eco pay <player> <amount>", "Transfer funds."));
                player.SendInfoMessage(ScChat.Command("/sc eco lb [limit]", "View the highest balances."));
                return;
            }

            if (parameters.Count == 0)
            {
                if (player.Account == null)
                {
                    ScChat.SendError(player, "You must be logged in to check your balance.");
                    return;
                }

                int balance = EcoShopModule.DB.GetBalance(player.Account.ID, EcoShopModule.Config.DefaultBalance);
                ScChat.SendHeader(player, "Balance");
                player.SendInfoMessage(ScChat.Field("Your balance", EcoShopModule.FormatCurrency(balance)));
                return;
            }

            string targetName = parameters[0];
            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                ScChat.SendError(player, $"User '{targetName}' not found.");
                return;
            }

            int targetBalance = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
            ScChat.SendHeader(player, "Balance");
            player.SendInfoMessage(ScChat.Field($"{user.Name}'s balance", EcoShopModule.FormatCurrency(targetBalance)));
        }

        public static void Leaderboard(CommandArgs args) =>
            Leaderboard(args.Player, args.Parameters);

        internal static void Leaderboard(TSPlayer player, IReadOnlyList<string> parameters)
        {
            int limit = 5;
            if (parameters.Count > 0 && int.TryParse(parameters[0], out int customLimit))
                limit = Math.Clamp(customLimit, 1, 20);

            var topBalances = EcoShopModule.DB.GetTopBalances(limit);
            if (topBalances.Count == 0)
            {
                ScChat.SendError(player, "Leaderboard is empty.");
                return;
            }

            ScChat.SendHeader(player, $"Top {topBalances.Count} Balances");
            for (int i = 0; i < topBalances.Count; i++)
            {
                string rank = ScChat.Color(ScChat.HeadingColor, $"#{i + 1}");
                string name = ScChat.Color(ScChat.SecondaryColor, $"{topBalances[i].Key}:");
                string balance = ScChat.Color(ScChat.ValueColor, EcoShopModule.FormatCurrency(topBalances[i].Value));
                player.SendInfoMessage($"{rank} {name} {balance}");
            }
        }

        public static void Pay(CommandArgs args) =>
            Pay(args.Player, args.Parameters);

        internal static void Pay(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (player.Account == null)
            {
                ScChat.SendError(player, "You must be logged in to use this command.");
                return;
            }

            if (parameters.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc eco pay <player> <amount> (alias: /pay)");
                return;
            }

            string targetName = parameters[0];
            if (!int.TryParse(parameters[1], out int amount) || amount <= 0)
            {
                ScChat.SendError(player, "Invalid amount. Enter a positive integer.");
                return;
            }

            var players = TSPlayer.FindByNameOrID(targetName);
            if (players.Count == 0)
            {
                ScChat.SendError(player, "Player not found.");
                return;
            }
            if (players.Count > 1)
            {
                player.SendMultipleMatchError(players.Select(p => p.Name));
                return;
            }

            TSPlayer target = players[0];
            if (target.Account == null)
            {
                ScChat.SendError(player, "Target player must be logged in.");
                return;
            }

            if (target.Account.ID == player.Account.ID)
            {
                ScChat.SendError(player, "You cannot pay yourself.");
                return;
            }

            int senderBalance = EcoShopModule.DB.GetBalance(player.Account.ID, EcoShopModule.Config.DefaultBalance);
            if (senderBalance < amount)
            {
                ScChat.SendError(player, "Insufficient funds.");
                return;
            }

            int targetBalance = EcoShopModule.DB.GetBalance(target.Account.ID, EcoShopModule.Config.DefaultBalance);
            if ((long)targetBalance + amount > int.MaxValue)
            {
                ScChat.SendError(player, "The target balance would exceed the supported maximum.");
                return;
            }

            EcoShopModule.DB.UpdateBalance(player.Account.ID, -amount);
            EcoShopModule.DB.UpdateBalance(target.Account.ID, amount);

            ScChat.SendSuccess(player, $"You paid {EcoShopModule.FormatCurrency(amount)} to {target.Name}.");
            ScChat.SendSuccess(target, $"{player.Name} paid you {EcoShopModule.FormatCurrency(amount)}.");
        }

        public static void AdminEco(CommandArgs args) =>
            AdminEco(args.Player, args.Parameters);

        internal static void AdminEco(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (parameters.Count < 1)
            {
                ScChat.SendError(player, "Syntax: /sc eco admin <give|take|set|reload> (alias: /eco)");
                return;
            }

            string subCommand = parameters[0].ToLowerInvariant();

            if (subCommand == "help")
            {
                ScChat.SendHeader(player, "Economy Administration");
                player.SendInfoMessage(ScChat.Command("/sc eco admin give <player> <amount>", "Add funds to a player's balance."));
                player.SendInfoMessage(ScChat.Command("/sc eco admin take <player> <amount>", "Remove funds from a player's balance."));
                player.SendInfoMessage(ScChat.Command("/sc eco admin set <player> <amount>", "Set a player's balance."));
                player.SendInfoMessage(ScChat.Command("/sc eco admin reload", "Reload the economy configuration."));
                return;
            }

            if (subCommand == "reload")
            {
                EcoShopModule.Config = EcoConfig.Read();
                ScChat.SendSuccess(player, "Economy configuration reloaded.");
                return;
            }

            if (parameters.Count < 3)
            {
                ScChat.SendError(player, $"Syntax: /sc eco admin {subCommand} <player> <amount> (alias: /eco {subCommand})");
                return;
            }

            string targetName = parameters[1];
            if (!int.TryParse(parameters[2], out int amount))
            {
                ScChat.SendError(player, "Invalid amount.");
                return;
            }

            if ((subCommand == "give" || subCommand == "take") && amount <= 0)
            {
                ScChat.SendError(player, "Give and take amounts must be positive.");
                return;
            }

            if (subCommand == "set" && amount < 0)
            {
                ScChat.SendError(player, "Balance cannot be negative.");
                return;
            }

            if (subCommand != "give" && subCommand != "take" && subCommand != "set")
            {
                ScChat.SendError(player, "Invalid subcommand. Use give, take, set, or reload.");
                return;
            }

            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                ScChat.SendError(player, "User not found.");
                return;
            }

            switch (subCommand)
            {
                case "give":
                {
                    int currentBalance = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
                    if ((long)currentBalance + amount > int.MaxValue)
                    {
                        ScChat.SendError(player, "The resulting balance would exceed the supported maximum.");
                        return;
                    }
                    EcoShopModule.DB.UpdateBalance(user.ID, amount);
                    ScChat.SendSuccess(player, $"Gave {EcoShopModule.FormatCurrency(amount)} to {user.Name}.");
                    break;
                }
                case "take":
                {
                    int balanceBeforeTake = EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance);
                    if ((long)balanceBeforeTake - amount < int.MinValue)
                    {
                        ScChat.SendError(player, "The resulting balance would be below the supported minimum.");
                        return;
                    }
                    EcoShopModule.DB.UpdateBalance(user.ID, -amount);
                    ScChat.SendSuccess(player, $"Took {EcoShopModule.FormatCurrency(amount)} from {user.Name}.");
                    break;
                }
                case "set":
                    EcoShopModule.DB.GetBalance(user.ID, EcoShopModule.Config.DefaultBalance); // Create the balance row if needed.
                    EcoShopModule.DB.SetBalance(user.ID, amount);
                    ScChat.SendSuccess(player, $"Set {user.Name}'s balance to {EcoShopModule.FormatCurrency(amount)}.");
                    break;
            }
        }
    }
}
