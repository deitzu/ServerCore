using TShockAPI;
using ServerCore.Discord;

namespace ServerCore
{
    public static class HelpModule
    {
        public static void Initialize()
        {
            Commands.ChatCommands.Add(new Command("servercore.help", ServerCoreHelp, "servercore", "sc")
            {
                HelpText = "Shows help for all ServerCore modules."
            });
        }

        private static void ServerCoreHelp(CommandArgs args)
        {
            if (args.Parameters.Count > 0 && args.Parameters[0].Equals("discord", StringComparison.OrdinalIgnoreCase))
            {
                if (!args.Player.HasPermission("servercore.admin"))
                {
                    args.Player.SendErrorMessage("You do not have permission to view Discord status.");
                    return;
                }

                if (args.Parameters.Count == 2 && args.Parameters[1].Equals("status", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string line in DiscordModule.GetStatusLines())
                        args.Player.SendInfoMessage(line);
                    return;
                }

                args.Player.SendErrorMessage("Syntax: /sc discord status");
                return;
            }

            if (args.Parameters.Count >= 2 && args.Parameters[0].ToLower() == "autoupdate")
            {
                if (!args.Player.HasPermission("servercore.admin"))
                {
                    args.Player.SendErrorMessage("You do not have permission to manage automatic updates.");
                    return;
                }

                string toggle = args.Parameters[1].ToLower();
                if (toggle == "on" || toggle == "true")
                {
                    Economy.EcoShopModule.Config.AutoUpdate = true;
                    Economy.EcoShopModule.Config.Write();
                    args.Player.SendSuccessMessage("Automatic updates enabled.");
                }
                else if (toggle == "off" || toggle == "false")
                {
                    Economy.EcoShopModule.Config.AutoUpdate = false;
                    Economy.EcoShopModule.Config.Write();
                    args.Player.SendSuccessMessage("Automatic updates disabled.");
                }
                else
                {
                    args.Player.SendErrorMessage("Syntax: /sc autoupdate <on|off>");
                }
                return;
            }

            args.Player.SendInfoMessage("--- ServerCore Management Utilities ---");
            
            args.Player.SendInfoMessage("Economy & Shop:");
            args.Player.SendInfoMessage("  /bal [player] - View currency balance.");
            args.Player.SendInfoMessage("  /pay <player> <amount> - Transfer funds.");
            args.Player.SendInfoMessage("  /lb [limit] - View wealth leaderboard.");
            args.Player.SendInfoMessage("  /shop - List available ranks.");
            args.Player.SendInfoMessage("  /shop info <rank> - View rank details.");
            args.Player.SendInfoMessage("  /buyrank <rank> - Purchase a rank.");

            args.Player.SendInfoMessage("Administration:");
            args.Player.SendInfoMessage("  /eco <give|take|set|reload> <player> [amount] - Manage economy.");
            args.Player.SendInfoMessage("  /egroup <addcommand|delcommand|listcommand> <group> [cmd] - Manage groups.");
            args.Player.SendInfoMessage("  /shop <add|del|setprice|setname|setgroup|list|clear> - Shop editor.");
            args.Player.SendInfoMessage("  /sc autoupdate <on|off> - Toggle background updates (requires a GitHub PAT).");
            args.Player.SendInfoMessage("  /sc discord status - View Discord gateway and command timing status (admin).");
            args.Player.SendInfoMessage("  /scupdate <url|--latest> - Download a URL or the latest public release (no GitHub PAT needed).");
            args.Player.SendInfoMessage("  /settoken <token> - Set the GitHub PAT for background auto-updates only.");
            args.Player.SendInfoMessage("  /setdiscordtoken <token> - Encrypt Discord token.");
            args.Player.SendInfoMessage("  /link - Link your account to Discord.");
            
            args.Player.SendInfoMessage("Operations:");
            args.Player.SendInfoMessage("  /sc run <cmd1; cmd2> - Run multiple commands.");
            args.Player.SendInfoMessage("  /tasks - List scheduled tasks status.");
            args.Player.SendInfoMessage("  /send <r,g,b> <msg> - Raw colored broadcast.");

            args.Player.SendInfoMessage("Permissions:");
            args.Player.SendInfoMessage("  /findperm <command> - Lookup permissions.");
            args.Player.SendInfoMessage("  /findperm permlist - List all server permissions.");

            if (args.Player.HasPermission("ecoshop.admin.manage"))
            {
                args.Player.SendInfoMessage("Moderation (Admin):");
                args.Player.SendInfoMessage("  /bansearch <query> - Search detailed ban info.");
                args.Player.SendInfoMessage("  /uuidmatch <player> - Find accounts with same UUID.");
                args.Player.SendInfoMessage("  /ipmatch <player> - Find accounts with same IP.");
            }
        }
    }
}
