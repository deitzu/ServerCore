using TShockAPI;

namespace ServerCore
{
    public static class HelpModule
    {
        internal static ScCommandRouter Router { get; } = new();

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "",
                "servercore.help",
                "/sc help",
                ShowHelp);

            router.Register(
                "help",
                "servercore.help",
                "/sc help",
                ShowHelp);

            router.Register(
                "update auto",
                "servercore.help",
                "/sc update auto <on|off>",
                HandleAutoUpdateRoute,
                aliases: new[] { "update autoupdate", "autoupdate" });
        }

        public static void Initialize()
        {
            RegisterCommandRoutes(Router);

            // The shared entry point is not logged because token-setting routes accept secrets.
            // Legacy token commands also keep their own DoLog=false registrations.
            Commands.ChatCommands.Add(new Command(Router.Dispatch, "servercore", "sc")
            {
                HelpText = "Shows the ServerCore command list.",
                DoLog = false
            });
        }

        private static void ShowHelp(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ScChat.SendHeader(player, "Command Help");

            player.SendInfoMessage(ScChat.Section("Economy & Shop"));
            SendCommand(player, "/sc eco bal [player]", "View a balance. Aliases: /bal, /balance, /money.");
            SendCommand(player, "/sc eco pay <player> <amount>", "Transfer funds. Alias: /pay.");
            SendCommand(player, "/sc eco lb [limit]", "View the wealth leaderboard. Aliases: /lb, /leaderboard.");
            SendCommand(player, "/sc shop list", "List available ranks. Aliases: /sc shop, /shop, /ranks.");
            SendCommand(player, "/sc shop info <rank>", "View rank details. Legacy: /shop info <rank>.");
            SendCommand(player, "/sc shop buy <rank>", "Purchase a rank. Legacy: /buyrank <rank>.");

            player.SendInfoMessage(ScChat.Section("Administration"));
            SendCommand(player, "/sc eco admin <give|take|set|reload> ...", "Manage player balances. Alias: /eco.");
            SendCommand(player, "/sc shop admin <action> ...", "Manage shop entries. Legacy: /shop admin subcommands.");
            SendCommand(player, "/sc groups <grant|revoke|list> ...", "Manage group command permissions. Legacy: /egroup.");
            SendCommand(player, "/sc update auto <on|off>", "Toggle background updates. Aliases: /sc update autoupdate, /sc autoupdate.");
            SendCommand(player, "/sc update download <url|--latest>", "Stage a URL package or public release. Legacy: /scupdate, /supdate.");
            SendCommand(player, "/sc update token <github_pat>", "Set the PAT for Actions-artifact updates. Legacy: /settoken.");
            SendCommand(player, "/sc discord status", "View Discord gateway and command status.");
            SendCommand(player, "/sc discord link", "Generate a private account-link code. Legacy: /link.");
            SendCommand(player, "/sc discord token <token>", "Set the Discord bot token. Legacy: /setdiscordtoken.");

            player.SendInfoMessage(ScChat.Section("Operations"));
            SendCommand(player, "/sc ops run <cmd1; cmd2>", "Queue multiple commands. Legacy: /run.");
            SendCommand(player, "/sc ops tasks", "List scheduled task status. Legacy: /tasks.");
            SendCommand(player, "/sc ops bc <r,g,b> <message>", "Broadcast a message with the given color. Legacy: /send.");

            player.SendInfoMessage(ScChat.Section("Permissions"));
            SendCommand(player, "/sc perms find <command>", "Look up command permissions. Legacy: /findperm <command>.");
            SendCommand(player, "/sc perms list", "List commands grouped by permission. Legacy: /findperm permlist.");

            if (player.HasPermission("ecoshop.admin.manage"))
            {
                player.SendInfoMessage(ScChat.Section("Moderation"));
                SendCommand(player, "/sc mod ban <query>", "Search ban identifiers and reasons. Legacy: /bansearch.");
                SendCommand(player, "/sc mod uuid <player>", "Find accounts sharing a UUID. Legacy: /uuidmatch.");
                SendCommand(player, "/sc mod ip <player>", "Find accounts sharing an IP. Legacy: /ipmatch.");
            }
        }

        private static void SendCommand(TSPlayer player, string syntax, string description)
        {
            player.SendInfoMessage(ScChat.Command(syntax, description));
        }

        private static void HandleAutoUpdateRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count != 1)
            {
                ScChat.SendError(player, "Syntax: /sc update auto <on|off>");
                return;
            }

            if (!player.HasPermission("servercore.admin"))
            {
                ScChat.SendError(player, "You do not have permission to manage automatic updates.");
                return;
            }

            string toggle = arguments[0].ToLowerInvariant();
            if (toggle == "on" || toggle == "true")
            {
                Economy.EcoShopModule.Config.AutoUpdate = true;
                Economy.EcoShopModule.Config.Write();
                ScChat.SendSuccess(player, "Automatic updates enabled.");
            }
            else if (toggle == "off" || toggle == "false")
            {
                Economy.EcoShopModule.Config.AutoUpdate = false;
                Economy.EcoShopModule.Config.Write();
                ScChat.SendWarning(player, "Automatic updates disabled.");
            }
            else
            {
                ScChat.SendError(player, "Syntax: /sc update auto <on|off>");
            }
        }
    }
}
