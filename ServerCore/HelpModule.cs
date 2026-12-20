using TShockAPI;
using ServerCore.Discord;

namespace ServerCore
{
    public static class HelpModule
    {
        internal static ScCommandRouter Router { get; } = new();

        public static void Initialize()
        {
            Router.Register(
                "",
                "servercore.help",
                "/sc help",
                ShowHelp);

            Router.Register(
                "help",
                "servercore.help",
                "/sc help",
                ShowHelp);

            Router.Register(
                "discord",
                "servercore.help",
                "/sc discord status",
                HandleDiscordRoute);

            Router.Register(
                "update auto",
                "servercore.help",
                "/sc update auto <on|off>",
                HandleAutoUpdateRoute,
                aliases: new[] { "update autoupdate", "autoupdate" });

            // Use the no-permission overload; the router checks the resolved route's permission.
            Commands.ChatCommands.Add(new Command(Router.Dispatch, "servercore", "sc")
            {
                HelpText = "Shows the ServerCore command list."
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
            SendCommand(player, "/sc shop admin <action> ...", "Manage shop entries. Legacy: /shop <add|del|setprice|setname|setgroup|list|clear>.");
            SendCommand(player, "/sc groups <grant|revoke|list> ...", "Manage group command permissions. Legacy: /egroup addcommand|delcommand|listcommand.");
            SendCommand(player, "/sc update auto <on|off>", "Toggle background updates. Aliases: /sc update autoupdate, /sc autoupdate.");
            SendCommand(player, "/sc discord status", "View Discord gateway and command status.");
            SendCommand(player, "/scupdate|/supdate <url|--latest>", "Stage a public release or URL update.");
            SendCommand(player, "/settoken <token>", "Set the background updater GitHub token.");
            SendCommand(player, "/setdiscordtoken <token>", "Set the Discord bot token.");
            SendCommand(player, "/link", "Generate a Discord account-link code.");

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

        private static void HandleDiscordRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (!player.HasPermission("servercore.admin"))
            {
                ScChat.SendError(player, "You do not have permission to view Discord status.");
                return;
            }

            if (arguments.Count != 1 ||
                !arguments[0].Equals("status", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, "Syntax: /sc discord status");
                return;
            }

            SendDiscordStatus(player);
        }

        private static void SendDiscordStatus(TSPlayer player)
        {
            string[] lines = DiscordModule.GetStatusLines();

            ScChat.SendHeader(player, "Discord Status");
            player.SendInfoMessage(ScChat.Section("Gateway"));

            foreach (string line in lines.Take(3))
                player.SendInfoMessage(FormatDiscordStatusLine(line));

            player.SendInfoMessage(ScChat.Section("Recent Activity"));

            foreach (string line in lines.Skip(3))
                player.SendInfoMessage(FormatDiscordStatusLine(line));
        }

        private static string FormatDiscordStatusLine(string line)
        {
            int separator = line.IndexOf(':');
            if (separator < 0)
                return ScChat.Field("Status", line);

            string label = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim();

            if (label.Equals("Discord gateway", StringComparison.OrdinalIgnoreCase))
            {
                string color = value.StartsWith("Connected", StringComparison.OrdinalIgnoreCase)
                    ? ScChat.SuccessColor
                    : value.StartsWith("Not initialized", StringComparison.OrdinalIgnoreCase)
                        ? ScChat.WarningColor
                        : ScChat.ErrorColor;
                return ScChat.StatusField("Connection", value, color);
            }

            if (label.Equals("Discord ready", StringComparison.OrdinalIgnoreCase))
            {
                string color = value.StartsWith("yes", StringComparison.OrdinalIgnoreCase)
                    ? ScChat.SuccessColor
                    : ScChat.WarningColor;
                return ScChat.StatusField("Ready", value, color);
            }

            if (label.Equals("Gateway latency", StringComparison.OrdinalIgnoreCase))
            {
                string latency = value.TrimEnd('.');
                return latency.StartsWith("not available", StringComparison.OrdinalIgnoreCase)
                    ? ScChat.StatusField("Latency", latency, ScChat.WarningColor)
                    : ScChat.Field("Latency", latency);
            }

            if (label.Equals("Last connected", StringComparison.OrdinalIgnoreCase))
            {
                string[] timestamps = value.Split(';', 2, StringSplitOptions.TrimEntries);
                string connected = timestamps.Length > 0 ? timestamps[0] : "never";
                string disconnected = timestamps.Length > 1
                    ? timestamps[1].Replace("last disconnected:", "", StringComparison.OrdinalIgnoreCase).Trim()
                    : "never";

                return ScChat.Field(
                    "Connections",
                    $"connected {connected}; disconnected {disconnected.TrimEnd('.')}");
            }

            if (label.Equals("Last disconnect", StringComparison.OrdinalIgnoreCase))
            {
                string color = value.Equals("none", StringComparison.OrdinalIgnoreCase)
                    ? ScChat.ValueColor
                    : ScChat.WarningColor;
                return ScChat.StatusField("Last disconnect", value, color);
            }

            if (label.Equals("Last Discord command", StringComparison.OrdinalIgnoreCase))
                return ScChat.Field("Last command", value.TrimEnd('.'));

            return ScChat.Field(label, value.TrimEnd('.'));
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
