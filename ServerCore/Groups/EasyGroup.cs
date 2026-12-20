using ServerCore;
using TShockAPI;

namespace ServerCore.Groups
{
    public static class EasyGroupModule
    {
        private const string Permission = "easygroup.admin";

        public static void Initialize()
        {
            RegisterCommandRoutes(HelpModule.Router);

            TShockAPI.Commands.ChatCommands.Add(new Command(Permission, EasyGroupCommand, "egroup")
            {
                HelpText = "Easy group management commands."
            });
        }

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "groups",
                Permission,
                "/sc groups <grant|revoke|list> ...",
                ShowHelpRoute);
            router.Register(
                "groups grant",
                Permission,
                "/sc groups grant <group> <command>",
                GrantRoute,
                aliases: new[] { "groups addcommand" });
            router.Register(
                "groups revoke",
                Permission,
                "/sc groups revoke <group> <command>",
                RevokeRoute,
                aliases: new[] { "groups delcommand" });
            router.Register(
                "groups list",
                Permission,
                "/sc groups list <group>",
                ListRoute,
                aliases: new[] { "groups listcommand" });
        }

        private static void EasyGroupCommand(CommandArgs args)
        {
            IReadOnlyList<string> parameters = args.Parameters;
            if (parameters.Count == 0)
            {
                ShowHelp(args.Player);
                return;
            }

            string action = parameters[0];
            IReadOnlyList<string> arguments = parameters.Skip(1).ToArray();
            switch (action.ToLowerInvariant())
            {
                case "addcommand":
                    GrantCommand(args.Player, arguments);
                    break;
                case "delcommand":
                    RevokeCommand(args.Player, arguments);
                    break;
                case "listcommand":
                    ListGroupCommands(args.Player, arguments);
                    break;
                default:
                    ShowHelp(args.Player);
                    break;
            }
        }

        private static void ShowHelpRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ShowHelp(player);
            if (arguments.Count > 0 &&
                !arguments[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, $"Unknown group action '{arguments[0]}'.");
            }
        }

        private static void GrantRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            GrantCommand(player, arguments);

        private static void RevokeRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            RevokeCommand(player, arguments);

        private static void ListRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            ListGroupCommands(player, arguments);

        private static void ShowHelp(TSPlayer player)
        {
            ScChat.SendHeader(player, "Group Permissions");
            player.SendInfoMessage(ScChat.Command("/sc groups grant <group> <command>", "Grant a group the permissions required by a command."));
            player.SendInfoMessage(ScChat.Command("/sc groups revoke <group> <command>", "Remove those command permissions from a group."));
            player.SendInfoMessage(ScChat.Command("/sc groups list <group>", "List commands accessible to a group."));
            player.SendInfoMessage(ScChat.Field("Legacy", "/egroup addcommand|delcommand|listcommand ..."));
        }

        private static void GrantCommand(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc groups grant <group> <command>");
                return;
            }

            string groupName = arguments[0];
            string commandName = arguments[1];
            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                ScChat.SendError(player, $"Group '{groupName}' not found.");
                return;
            }

            var command = FindCommand(commandName);
            if (command == null)
            {
                ScChat.SendError(player, $"Command '{commandName}' not found.");
                return;
            }

            if (command.Permissions.Count == 0)
            {
                ScChat.SendWarning(player, $"Command '/{commandName}' has no permission requirement.");
                return;
            }

            TShock.Groups.AddPermissions(group.Name, command.Permissions);
            ScChat.SendSuccess(player, $"Granted '/{command.Name}' access to group '{group.Name}'.");
            player.SendInfoMessage(ScChat.Field("Permissions", string.Join(", ", command.Permissions)));
        }

        private static void RevokeCommand(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc groups revoke <group> <command>");
                return;
            }

            string groupName = arguments[0];
            string commandName = arguments[1];
            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                ScChat.SendError(player, $"Group '{groupName}' not found.");
                return;
            }

            var command = FindCommand(commandName);
            if (command == null)
            {
                ScChat.SendError(player, $"Command '{commandName}' not found.");
                return;
            }

            if (command.Permissions.Count == 0)
            {
                ScChat.SendWarning(player, $"Command '/{commandName}' has no permission requirement.");
                return;
            }

            TShock.Groups.DeletePermissions(group.Name, command.Permissions);
            ScChat.SendSuccess(player, $"Revoked '/{command.Name}' access from group '{group.Name}'.");
            player.SendInfoMessage(ScChat.Field("Permissions", string.Join(", ", command.Permissions)));
        }

        private static void ListGroupCommands(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count < 1)
            {
                ScChat.SendError(player, "Syntax: /sc groups list <group>");
                return;
            }

            string groupName = arguments[0];
            var group = TShock.Groups.GetGroupByName(groupName);
            if (group == null)
            {
                ScChat.SendError(player, $"Group '{groupName}' not found.");
                return;
            }

            var groupPermissions = group.TotalPermissions;
            var accessibleCommands = TShockAPI.Commands.ChatCommands
                .Where(command =>
                    command.Permissions.Count > 0 &&
                    command.Permissions.All(permission => groupPermissions.Contains(permission)))
                .GroupBy(command => string.Join(", ", command.Permissions.OrderBy(permission => permission)))
                .ToList();

            var otherPermissions = groupPermissions
                .Where(permission => !TShockAPI.Commands.ChatCommands.Any(command =>
                    command.Permissions.Contains(permission)))
                .OrderBy(permission => permission)
                .ToList();

            ScChat.SendHeader(player, $"Group: {group.Name}");
            player.SendInfoMessage(ScChat.Section("Accessible Commands"));
            if (accessibleCommands.Count == 0)
            {
                player.SendInfoMessage(ScChat.Field("Commands", "None"));
            }
            else
            {
                foreach (var permissionGroup in accessibleCommands)
                {
                    string commands = string.Join(", ", permissionGroup.Select(FormatCommand));
                    player.SendInfoMessage(ScChat.Field(permissionGroup.Key, commands));
                }
            }

            player.SendInfoMessage(ScChat.Section("Other Permissions"));
            player.SendInfoMessage(ScChat.Field(
                "Permissions",
                otherPermissions.Count > 0 ? string.Join(", ", otherPermissions) : "None"));
        }

        private static string FormatCommand(Command command)
        {
            string aliases = command.Names.Count > 1
                ? " (" + string.Join(", ", command.Names.Where(name =>
                    !name.Equals(command.Name, StringComparison.OrdinalIgnoreCase))) + ")"
                : "";
            return "/" + command.Name + aliases;
        }

        private static Command? FindCommand(string name) =>
            TShockAPI.Commands.ChatCommands.FirstOrDefault(command =>
                command.Names.Any(alias => alias.Equals(name, StringComparison.OrdinalIgnoreCase)));
    }
}
