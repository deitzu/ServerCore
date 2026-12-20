using System;
using System.Linq;
using System.Collections.Generic;
using TShockAPI;
using TShockAPI.DB;

namespace ServerCore.Moderation
{
    public static class BanCommands
    {
        private const string Permission = "ecoshop.admin.manage";

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "mod",
                Permission,
                "/sc mod <ban|uuid|ip> ...",
                ShowHelpRoute,
                aliases: new[] { "moderation" });

            router.Register(
                "mod ban",
                Permission,
                "/sc mod ban <query>",
                BanSearchRoute,
                aliases: new[] { "moderation ban-search" });

            router.Register(
                "mod uuid",
                Permission,
                "/sc mod uuid <player>",
                UuidMatchRoute,
                aliases: new[] { "moderation uuid-match" });

            router.Register(
                "mod ip",
                Permission,
                "/sc mod ip <player>",
                IpMatchRoute,
                aliases: new[] { "moderation ip-match" });
        }

        public static void BanSearch(CommandArgs args) =>
            BanSearch(args.Player, args.Parameters);

        public static void UuidMatch(CommandArgs args) =>
            UuidMatch(args.Player, args.Parameters);

        public static void IpMatch(CommandArgs args) =>
            IpMatch(args.Player, args.Parameters);

        private static void BanSearchRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            BanSearch(player, arguments);

        private static void UuidMatchRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            UuidMatch(player, arguments);

        private static void IpMatchRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            IpMatch(player, arguments);

        private static void ShowHelpRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ScChat.SendHeader(player, "Moderation Tools");
            player.SendInfoMessage(ScChat.Command("/sc mod ban <query>", "Search ban identifiers and reasons."));
            player.SendInfoMessage(ScChat.Command("/sc mod uuid <player>", "Find accounts sharing a UUID."));
            player.SendInfoMessage(ScChat.Command("/sc mod ip <player>", "Find accounts sharing an IP."));
            player.SendInfoMessage(ScChat.Field("Legacy", "/bansearch, /uuidmatch, /ipmatch"));

            if (arguments.Count > 0 &&
                !arguments[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, $"Unknown moderation action '{arguments[0]}'.");
            }
        }

        private static void BanSearch(TSPlayer player, IReadOnlyList<string> parameters)
        {
            string query = string.Join(" ", parameters).Trim();
            if (query.Length == 0)
            {
                ScChat.SendError(player, "Syntax: /sc mod ban <query>");
                return;
            }

            var bans = TShock.Bans.Bans.Values.Where(ban =>
                (ban.Identifier != null && ban.Identifier.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (ban.Reason != null && ban.Reason.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            ScChat.SendHeader(player, "Ban Search");
            player.SendInfoMessage(ScChat.Field("Query", query));

            if (bans.Count == 0)
            {
                ScChat.SendWarning(player, "No bans found matching your query.");
                return;
            }

            var displayed = bans.Take(5).ToArray();
            player.SendInfoMessage(ScChat.Field("Results", $"{displayed.Length} shown / {bans.Count} total"));

            foreach (var ban in displayed)
            {
                string identifier = string.IsNullOrWhiteSpace(ban.Identifier)
                    ? "(no identifier)"
                    : ban.Identifier;
                string reason = string.IsNullOrWhiteSpace(ban.Reason)
                    ? "(no reason)"
                    : ban.Reason;

                player.SendInfoMessage(ScChat.Field("Identifier", identifier));
                player.SendInfoMessage(ScChat.Field("Reason", reason));
            }

            if (bans.Count > displayed.Length)
                ScChat.SendWarning(player, "More results are available. Narrow the query to see other matches.");
        }

        private static void UuidMatch(TSPlayer player, IReadOnlyList<string> parameters)
        {
            string targetName = string.Join(" ", parameters).Trim();
            if (targetName.Length == 0)
            {
                ScChat.SendError(player, "Syntax: /sc mod uuid <player>");
                return;
            }

            var user = TShock.UserAccounts.GetUserAccountByName(targetName);
            if (user == null)
            {
                var players = TSPlayer.FindByNameOrID(targetName);
                if (players.Count == 0)
                {
                    ScChat.SendError(player, "Player not found.");
                    return;
                }

                user = players[0].Account;
            }

            if (user == null)
            {
                ScChat.SendError(player, "Player has no account.");
                return;
            }

            var matches = TShock.UserAccounts.GetUserAccounts()
                .Where(account =>
                    !string.IsNullOrWhiteSpace(account.UUID) &&
                    account.UUID.Equals(user.UUID, StringComparison.OrdinalIgnoreCase) &&
                    account.ID != user.ID)
                .ToList();

            ScChat.SendHeader(player, "UUID Matches");
            player.SendInfoMessage(ScChat.Field("Target", user.Name));
            player.SendInfoMessage(ScChat.Field("Matches", matches.Count.ToString()));

            if (matches.Count == 0)
            {
                ScChat.SendWarning(player, "No other accounts share this UUID.");
                return;
            }

            foreach (var match in matches)
                player.SendInfoMessage(ScChat.Field("Account", match.Name));
        }

        private static void IpMatch(TSPlayer player, IReadOnlyList<string> parameters)
        {
            string targetName = string.Join(" ", parameters).Trim();
            if (targetName.Length == 0)
            {
                ScChat.SendError(player, "Syntax: /sc mod ip <player>");
                return;
            }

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
                    ScChat.SendError(player, "Player not found.");
                    return;
                }

                var target = players[0];
                displayName = target.Name;
                targetIps = IpUtils.ParseKnownIps(target.IP);
            }

            if (targetIps.Length == 0)
            {
                ScChat.SendError(player, "No IP data is available for this player.");
                return;
            }

            var matches = TShock.UserAccounts.GetUserAccounts()
                .Where(account =>
                    (user == null || account.ID != user.ID) &&
                    targetIps.Any(ip => IpUtils.Contains(account.KnownIps, ip)))
                .ToList();

            ScChat.SendHeader(player, "IP Matches");
            player.SendInfoMessage(ScChat.Field("Target", displayName));
            player.SendInfoMessage(ScChat.Field("Matches", matches.Count.ToString()));

            if (matches.Count == 0)
            {
                ScChat.SendWarning(player, "No other accounts share a known IP.");
                return;
            }

            foreach (var match in matches)
                player.SendInfoMessage(ScChat.Field("Account", match.Name));
        }
    }
}
