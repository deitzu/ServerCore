using Terraria;
using TerrariaApi.Server;
using TShockAPI;

namespace EasyGroup
{
    [ApiVersion(2, 1)]
    public class EasyGroup : TerrariaPlugin
    {
        public override string Name => "EasyGroup";
        public override string Author => "Gemini CLI";
        public override string Description => "Simplifies group management by using command names.";
        public override Version Version => new Version(1, 0, 0);

        public EasyGroup(Main game) : base(game)
        {
        }

        public override void Initialize()
        {
            Commands.ChatCommands.Add(new Command("easygroup.admin", EasyGroupCommand, "egroup")
            {
                HelpText = "Easy group management commands."
            });
        }

        private void EasyGroupCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                SendHelp(args.Player);
                return;
            }

            string subCommand = args.Parameters[0].ToLower();

            switch (subCommand)
            {
                case "addcommand":
                    AddCommand(args);
                    break;
                case "delcommand":
                    DelCommand(args);
                    break;
                case "listcommand":
                    ListCommand(args);
                    break;
                default:
                    SendHelp(args.Player);
                    break;
            }
        }

        private void SendHelp(TSPlayer player)
        {
            player.SendInfoMessage("--- EasyGroup Help ---");
            player.SendInfoMessage("/egroup addcommand <group> <command> - Grants a group access to a command.");
            player.SendInfoMessage("/egroup delcommand <group> <command> - Removes a command's permissions from a group.");
            player.SendInfoMessage("/egroup listcommand <group> - Lists all commands a group has access to.");
        }

        private void AddCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 3)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /egroup addcommand <group> <command>");
                return;
            }

            string groupName = args.Parameters[1];
            string commandName = args.Parameters[2].ToLower();

            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                args.Player.SendErrorMessage($"Group '{groupName}' not found.");
                return;
            }

            var cmd = Commands.ChatCommands.FirstOrDefault(c => c.Names.Contains(commandName));
            if (cmd == null)
            {
                args.Player.SendErrorMessage($"Command '{commandName}' not found.");
                return;
            }

            if (cmd.Permissions.Count == 0)
            {
                args.Player.SendInfoMessage($"Command '/{commandName}' has no permissions required (Everyone can use it).");
                return;
            }

            TShock.Groups.AddPermissions(group.Name, cmd.Permissions);
            args.Player.SendSuccessMessage($"Added permissions for '/{commandName}' to group '{group.Name}': {string.Join(", ", cmd.Permissions)}");
        }

        private void DelCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 3)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /egroup delcommand <group> <command>");
                return;
            }

            string groupName = args.Parameters[1];
            string commandName = args.Parameters[2].ToLower();

            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                args.Player.SendErrorMessage($"Group '{groupName}' not found.");
                return;
            }

            var cmd = Commands.ChatCommands.FirstOrDefault(c => c.Names.Contains(commandName));
            if (cmd == null)
            {
                args.Player.SendErrorMessage($"Command '{commandName}' not found.");
                return;
            }

            if (cmd.Permissions.Count == 0)
            {
                args.Player.SendInfoMessage($"Command '/{commandName}' has no permissions (Everyone can use it).");
                return;
            }

            TShock.Groups.DeletePermissions(group.Name, cmd.Permissions);
            args.Player.SendSuccessMessage($"Removed permissions for '/{commandName}' from group '{group.Name}': {string.Join(", ", cmd.Permissions)}");
        }

        private void ListCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 2)
            {
                args.Player.SendErrorMessage("Invalid syntax! Proper syntax: /egroup listcommand <group>");
                return;
            }

            string groupName = args.Parameters[1];
            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                args.Player.SendErrorMessage($"Group '{groupName}' not found.");
                return;
            }

            var groupPerms = group.TotalPermissions;
            var accessibleCommands = Commands.ChatCommands
                .Where(c => c.Permissions.Count > 0 && c.Permissions.All(p => groupPerms.Contains(p)))
                .GroupBy(c => string.Join(", ", c.Permissions.OrderBy(p => p)))
                .ToList();

            var otherPerms = groupPerms.Where(p => !Commands.ChatCommands.Any(c => c.Permissions.Contains(p))).OrderBy(p => p).ToList();

            args.Player.SendInfoMessage($"--- Commands accessible by group '{group.Name}' ---");
            if (accessibleCommands.Count > 0)
            {
                foreach (var g in accessibleCommands)
                {
                    string permString = g.Key;
                    var cmdDisplayList = g.Select(c => 
                    {
                        string aliases = c.Names.Count > 1 ? " (" + string.Join(", ", c.Names.Where(n => n != c.Name)) + ")" : "";
                        return "/" + c.Name + aliases;
                    });
                    args.Player.SendInfoMessage($"[{permString}] => {string.Join(", ", cmdDisplayList)}");
                }
            }
            else
            {
                args.Player.SendInfoMessage("None");
            }
            
            args.Player.SendInfoMessage($"--- Other Permissions (no command) ---");
            args.Player.SendInfoMessage(otherPerms.Count > 0 ? string.Join(", ", otherPerms) : "None");
        }
    }
}
