using System;
using System.Linq;
using System.Collections.Generic;
using TShockAPI;
using TShockAPI.DB;
using ServerCore.Logging;

namespace ServerCore.Moderation
{
    public static class BanCommands
    {
        public static void BanSearch(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /bansearch <query>");
                return;
            }

            string query = args.Parameters[0];
            var bans = TShock.Bans.Bans.Values.Where(b =>
                (b.Identifier != null && b.Identifier.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (b.Reason != null && b.Reason.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();

            if (bans.Count == 0)
            {
                args.Player.SendErrorMessage("No bans found matching your query.");
                return;
            }

            args.Player.SendInfoMessage($"--- Ban Search Results ({bans.Count}) ---");
            foreach (var ban in bans.Take(5))
            {
                args.Player.SendInfoMessage($"[c/FF0000:Identifier: {ban.Identifier}]");
                args.Player.SendInfoMessage($"  Reason: {ban.Reason}");
            }
            if (bans.Count > 5) args.Player.SendInfoMessage("...and more results.");
        }

        public static void UuidMatch(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /uuidmatch <player>");
                return;
            }

            string targetName = args.Parameters[0];
            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                var players = TSPlayer.FindByNameOrID(targetName);
                if (players.Count == 0) { args.Player.SendErrorMessage("Player not found."); return; }
                user = players[0].Account;
            }

            if (user == null) { args.Player.SendErrorMessage("Player has no account."); return; }

            var matches = TShock.UserAccounts.GetUserAccounts().Where(a => a.UUID == user.UUID && a.ID != user.ID).ToList();
            args.Player.SendInfoMessage($"--- UUID Matches for {user.Name} ---");
            if (matches.Count == 0) args.Player.SendInfoMessage("No matches found.");
            else args.Player.SendInfoMessage(string.Join(", ", matches.Select(a => a.Name)));
        }

        public static void IpMatch(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /ipmatch <player>");
                return;
            }

            string targetName = args.Parameters[0];
            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            string displayName;
            string[] targetIps;

            if (user != null)
            {
                displayName = user.Name;
                targetIps = IpUtils.ParseKnownIps(user.KnownIps);
            }
            else
            {
                var players = TSPlayer.FindByNameOrID(targetName);
                if (players.Count == 0)
                {
                    args.Player.SendErrorMessage("Player not found.");
                    return;
                }

                var target = players[0];
                displayName = target.Name;
                targetIps = IpUtils.ParseKnownIps(target.IP);
            }

            if (targetIps.Length == 0)
            {
                args.Player.SendErrorMessage("No IP found for player.");
                return;
            }

            var matches = TShock.UserAccounts.GetUserAccounts()
                .Where(account =>
                    (user == null || account.ID != user.ID) &&
                    targetIps.Any(ip => IpUtils.Contains(account.KnownIps, ip)))
                .ToList();

            args.Player.SendInfoMessage($"--- IP Matches for {displayName} ---");
            if (matches.Count == 0) args.Player.SendInfoMessage("No matches found.");
            else args.Player.SendInfoMessage(string.Join(", ", matches.Select(account => account.Name)));
        }
        }
    }
}
