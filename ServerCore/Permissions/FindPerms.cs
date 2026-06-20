using System;
using System.Collections.Generic;
using System.Linq;
using TShockAPI;

namespace ServerCore.Permissions
{
    public static class FindPermsModule
    {
        public static void Initialize()
        {
            TShockAPI.Commands.ChatCommands.Add(new Command("findperms.use", FindPermCommand, "findperm")
            {
                HelpText = "Finds the permissions required for a specified command."
            });
        }

        private static void FindPermCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /findperm <command name> OR /findperm permlist");
                return;
            }

            string subCommand = args.Parameters[0].ToLower();
            if (subCommand == "permlist")
            {
                ShowPermList(args.Player);
                return;
            }

            if (subCommand == "help")
            {
                args.Player.SendInfoMessage("--- FindPerms Help ---");
                args.Player.SendInfoMessage("/findperm <command name> - Shows the permission(s) required for that command.");
                args.Player.SendInfoMessage("/findperm permlist - Shows a grouped list of all command permissions on the server.");
                return;
            }

            // Existing logic for searching specific command
            string commandName = args.Parameters[0];
            
            // Search for commands that have the specified name in their Names list
            var foundCommands = TShockAPI.Commands.ChatCommands
                .Where(c => c.Names.Any(n => n.Equals(commandName, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (foundCommands.Count == 0)
            {
                args.Player.SendErrorMessage($"Could not find any command matching '{commandName}'.");
                return;
            }

            foreach (var cmd in foundCommands)
            {
                string perms = (cmd.Permissions != null && cmd.Permissions.Count > 0) 
                    ? string.Join(", ", cmd.Permissions) 
                    : "None (Everyone can use this command)";

                args.Player.SendSuccessMessage($"Command: /{cmd.Name}");
                args.Player.SendInfoMessage($"Aliases: {string.Join(", ", cmd.Names)}");
                args.Player.SendInfoMessage($"Permissions: {perms}");
                if (!string.IsNullOrEmpty(cmd.HelpText))
                {
                    args.Player.SendInfoMessage($"Help: {cmd.HelpText}");
                }
            }
        }

        private static void ShowPermList(TSPlayer player)
        {
            var groupedCommands = TShockAPI.Commands.ChatCommands
                .GroupBy(c => string.Join(", ", c.Permissions.OrderBy(p => p)))
                .ToList();

            player.SendInfoMessage("--- Command Permissions ---");
            foreach (var group in groupedCommands)
            {
                string permString = string.IsNullOrEmpty(group.Key) ? "None" : group.Key;
                var cmdDisplayList = group.Select(c => 
                {
                    string aliases = c.Names.Count > 1 ? "(" + string.Join(", ", c.Names.Where(n => n != c.Name)) + ")" : "";
                    return "/" + c.Name + aliases;
                });
                player.SendInfoMessage($"{string.Join(", ", cmdDisplayList)} [{permString}]");
            }

            player.SendInfoMessage("Note: Other permissions (no command) omitted due to current API restrictions.");
        }

    }
}
