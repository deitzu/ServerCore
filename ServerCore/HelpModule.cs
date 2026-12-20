using TShockAPI;
using ServerCore.Discord;

namespace ServerCore
{
    public static class HelpModule
    {
        private static readonly ScCommandRouter Router = new();

        public static void Initialize()
        {
            Router.Register(
                "",
                null,
                "/sc help",
                ShowHelp);

            Router.Register(
                "help",
                null,
                "/sc help",
                ShowHelp);

            Router.Register(
                "discord",
                null,
                "/sc discord status",
                HandleDiscordRoute);

            Router.Register(
                "autoupdate",
                null,
                "/sc autoupdate <on|off>",
                HandleAutoUpdateRoute,
                aliases: new[] { "update autoupdate" });

            Commands.ChatCommands.Add(new Command("servercore.help", Router.Dispatch, "servercore", "sc")
            {
                HelpText = "Shows the ServerCore command list."
            });
        }

        private static void ShowHelp(TSPlayer player, IReadOnlyList<string> arguments)
        {
            player.SendInfoMessage("--- ServerCore Management Utilities ---");

            player.SendInfoMessage("Economy & Shop:");
            player.SendInfoMessage("  /bal [player] - View currency balance.");
            player.SendInfoMessage("  /pay <player> <amount> - Transfer funds.");
            player.SendInfoMessage("  /lb [limit] - View wealth leaderboard.");
            player.SendInfoMessage("  /shop - List available ranks.");
            player.SendInfoMessage("  /shop info <rank> - View rank details.");
            player.SendInfoMessage("  /buyrank <rank> - Purchase a rank.");

            player.SendInfoMessage("Administration:");
            player.SendInfoMessage("  /eco <give|take|set|reload> <player> [amount] - Manage economy.");
            player.SendInfoMessage("  /egroup <addcommand|delcommand|listcommand> <group> [cmd] - Manage groups.");
            player.SendInfoMessage("  /shop <add|del|setprice|setname|setgroup|list|clear> - Shop editor.");
            player.SendInfoMessage("  /sc autoupdate <on|off> - Toggle background updates (requires a GitHub PAT).");
            player.SendInfoMessage("  /sc discord status - View Discord gateway and command timing status (admin).");
            player.SendInfoMessage("  /scupdate <url|--latest> - Download a URL or the latest public release (no GitHub PAT needed).");
            player.SendInfoMessage("  /settoken <token> - Set the GitHub PAT for background auto-updates only.");
            player.SendInfoMessage("  /setdiscordtoken <token> - Encrypt Discord token.");
            player.SendInfoMessage("  /link - Link your account to Discord.");

            player.SendInfoMessage("Operations:");
            player.SendInfoMessage("  /run <cmd1; cmd2> - Run multiple commands.");
            player.SendInfoMessage("  /tasks - List scheduled tasks status.");
            player.SendInfoMessage("  /send <r,g,b> <msg> - Raw colored broadcast.");

            player.SendInfoMessage("Permissions:");
            player.SendInfoMessage("  /findperm <command> - Lookup permissions.");
            player.SendInfoMessage("  /findperm permlist - List all server permissions.");

            if (player.HasPermission("ecoshop.admin.manage"))
            {
                player.SendInfoMessage("Moderation (Admin):");
                player.SendInfoMessage("  /bansearch <query> - Search detailed ban info.");
                player.SendInfoMessage("  /uuidmatch <player> - Find accounts with same UUID.");
                player.SendInfoMessage("  /ipmatch <player> - Find accounts with same IP.");
            }
        }

        private static void HandleDiscordRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!player.HasPermission("servercore.admin"))
            {
                player.SendErrorMessage("You do not have permission to view Discord status.");
                return;
            }

            if (arguments.Count == 1 &&
                arguments[0].Equals("status", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string line in DiscordModule.GetStatusLines())
                    player.SendInfoMessage(line);

                return;
            }

            player.SendErrorMessage("Syntax: /sc discord status");
        }

        private static void HandleAutoUpdateRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count == 0)
            {
                ShowHelp(player, arguments);
                return;
            }

            if (!player.HasPermission("servercore.admin"))
            {
                player.SendErrorMessage("You do not have permission to manage automatic updates.");
                return;
            }

            string toggle = arguments[0].ToLowerInvariant();
            if (toggle == "on" || toggle == "true")
            {
                Economy.EcoShopModule.Config.AutoUpdate = true;
                Economy.EcoShopModule.Config.Write();
                player.SendSuccessMessage("Automatic updates enabled.");
            }
            else if (toggle == "off" || toggle == "false")
            {
                Economy.EcoShopModule.Config.AutoUpdate = false;
                Economy.EcoShopModule.Config.Write();
                player.SendSuccessMessage("Automatic updates disabled.");
            }
            else
            {
                player.SendErrorMessage("Syntax: /sc autoupdate <on|off>");
            }
        }
    }
}
