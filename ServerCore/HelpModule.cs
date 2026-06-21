using TShockAPI;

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
            
            args.Player.SendInfoMessage("Economy:");
            args.Player.SendInfoMessage("  /bal [player] - View balance.");
            args.Player.SendInfoMessage("  /pay <player> <amount> - Transfer funds.");
            args.Player.SendInfoMessage("  /lb [limit] - View top balances.");
            args.Player.SendInfoMessage("  /shop - List available ranks.");
            args.Player.SendInfoMessage("  /shop info <rank> - View rank details.");
            args.Player.SendInfoMessage("  /buyrank <rank> - Purchase rank.");

            args.Player.SendInfoMessage("Administration:");
            args.Player.SendInfoMessage("  /eco <give|take|set|reload> <player> <amount> - Manage economy.");
            args.Player.SendInfoMessage("  /egroup <addcommand|delcommand|listcommand> <group> [cmd] - Manage group permissions.");
            args.Player.SendInfoMessage("  /shop <add|del|setprice|setname|setgroup|list|clear> - In-game shop editor.");
            args.Player.SendInfoMessage("  /scupdate <url|--latest> - Download/Update ServerCore.");
            args.Player.SendInfoMessage("  /sc autoupdate <on|off> - Toggle background automatic updates.");
            args.Player.SendInfoMessage("  /link - Start Discord account linking process.");
            args.Player.SendInfoMessage("  /settoken <token> - Securely store GitHub token.");
            args.Player.SendInfoMessage("  /setdiscordtoken <token> - Securely store Discord bot token.");

            
            args.Player.SendInfoMessage("Permissions:");
            args.Player.SendInfoMessage("  /findperm <command> - Lookup command permissions.");
            args.Player.SendInfoMessage("  /findperm permlist - List all server permissions.");
        }
    }
}
