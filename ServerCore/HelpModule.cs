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
            args.Player.SendInfoMessage("  /settoken <token> - Securely store GitHub token.");
            
            args.Player.SendInfoMessage("Permissions:");
            args.Player.SendInfoMessage("  /findperm <command> - Lookup command permissions.");
            args.Player.SendInfoMessage("  /findperm permlist - List all server permissions.");
        }
    }
}
