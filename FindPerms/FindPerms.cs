using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace FindPerms
{
    [ApiVersion(2, 1)]
    public class FindPerms : TerrariaPlugin
    {
        public override string Name => "FindPerms";
        public override string Author => "Gemini CLI";
        public override string Description => "Finds permissions for a given command.";
        public override Version Version => new Version(1, 0, 0);

        public FindPerms(Main game) : base(game)
        {
        }

        public override void Initialize()
        {
            Commands.ChatCommands.Add(new Command("findperms.use", FindPermCommand, "findperm")
            {
                HelpText = "Finds the permissions required for a specified command."
            });
        }

        private void FindPermCommand(CommandArgs args)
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

            // Existing logic for searching specific command
            string commandName = args.Parameters[0];
            
            // Search for commands that have the specified name in their Names list
            var foundCommands = Commands.ChatCommands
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

        private void ShowPermList(TSPlayer player)
        {
            var groupedCommands = Commands.ChatCommands
                .GroupBy(c => string.Join(", ", c.Permissions.OrderBy(p => p)))
                .ToList();

            var otherPerms = new HashSet<string>();
            foreach (var cmd in Commands.ChatCommands)
            {
                foreach (var perm in cmd.Permissions)
                {
                    otherPerms.Add(perm);
                }
            }

            player.SendInfoMessage("--- Command Permissions ---");
            foreach (var group in groupedCommands)
            {
                string permString = string.IsNullOrEmpty(group.Key) ? "None" : group.Key;
                var cmdDisplayList = group.Select(c => 
                {
                    string aliases = c.Names.Count > 1 ? " (" + string.Join(", ", c.Names.Where(n => n != c.Name)) + ")" : "";
                    return "/" + c.Name + aliases;
                });
                player.SendInfoMessage($"{permString} => {string.Join(", ", cmdDisplayList)}");
            }
            
            player.SendInfoMessage("Note: Other permissions (no command) omitted due to current API restrictions.");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Cleanup if necessary
            }
            base.Dispose(disposing);
        }
    }
}
