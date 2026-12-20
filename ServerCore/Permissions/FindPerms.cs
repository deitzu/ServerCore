using ServerCore;
using TShockAPI;

namespace ServerCore.Permissions
{
    public static class FindPermsModule
    {
        private const string Permission = "findperms.use";

        public static void Initialize()
        {
            RegisterCommandRoutes(HelpModule.Router);

            TShockAPI.Commands.ChatCommands.Add(new Command(Permission, FindPermCommand, "findperm")
            {
                HelpText = "Finds the permissions required for a specified command."
            });
        }

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "perms",
                Permission,
                "/sc perms <find|list> ...",
                ShowHelpRoute,
                aliases: new[] { "permissions" });
            router.Register(
                "perms find",
                Permission,
                "/sc perms find <command>",
                FindPermissionRoute,
                aliases: new[] { "permissions find" });
            router.Register(
                "perms list",
                Permission,
                "/sc perms list",
                ShowPermListRoute,
                aliases: new[] { "permissions list" });
        }

        private static void FindPermCommand(CommandArgs args)
        {
            if (args.Parameters.Count == 0)
            {
                ShowHelp(args.Player);
                return;
            }

            string action = args.Parameters[0];
            if (action.Equals("permlist", StringComparison.OrdinalIgnoreCase))
            {
                ShowPermList(args.Player);
                return;
            }

            if (action.Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ShowHelp(args.Player);
                return;
            }

            FindPermission(args.Player, new[] { action });
        }

        private static void ShowHelpRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ShowHelp(player);
            if (arguments.Count > 0 &&
                !arguments[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, $"Unknown permissions action '{arguments[0]}'.");
            }
        }

        private static void FindPermissionRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            FindPermission(player, arguments);

        private static void ShowPermListRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count > 0)
            {
                ScChat.SendError(player, "Syntax: /sc perms list");
                return;
            }

            ShowPermList(player);
        }

        private static void ShowHelp(TSPlayer player)
        {
            ScChat.SendHeader(player, "Permission Lookup");
            player.SendInfoMessage(ScChat.Command("/sc perms find <command>", "Show the permissions required by a command."));
            player.SendInfoMessage(ScChat.Command("/sc perms list", "List commands grouped by permission."));
            player.SendInfoMessage(ScChat.Field("Legacy", "/findperm <command> and /findperm permlist"));
        }

        private static void FindPermission(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count != 1)
            {
                ScChat.SendError(player, "Syntax: /sc perms find <command>");
                return;
            }

            string commandName = arguments[0];
            var foundCommands = TShockAPI.Commands.ChatCommands
                .Where(command => command.Names.Any(name =>
                    name.Equals(commandName, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (foundCommands.Count == 0)
            {
                ScChat.SendError(player, $"No command matches '{commandName}'.");
                return;
            }

            foreach (var command in foundCommands)
            {
                ScChat.SendHeader(player, $"/{command.Name}");
                player.SendInfoMessage(ScChat.Field(
                    "Aliases",
                    string.Join(", ", command.Names.Select(name => "/" + name))));
                player.SendInfoMessage(ScChat.Field(
                    "Permissions",
                    command.Permissions.Count > 0
                        ? string.Join(", ", command.Permissions)
                        : "None (everyone can use this command)"));

                if (!string.IsNullOrWhiteSpace(command.HelpText))
                    player.SendInfoMessage(ScChat.Field("Help", command.HelpText));
            }
        }

        private static void ShowPermList(TSPlayer player)
        {
            var groupedCommands = TShockAPI.Commands.ChatCommands
                .GroupBy(command => string.Join(", ", command.Permissions.OrderBy(permission => permission)))
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ScChat.SendHeader(player, "Command Permissions");
            foreach (var group in groupedCommands)
            {
                string permissionLabel = string.IsNullOrEmpty(group.Key) ? "None" : group.Key;
                string commands = string.Join(", ", group.Select(command =>
                {
                    string aliases = command.Names.Count > 1
                        ? " (" + string.Join(", ", command.Names.Where(name =>
                            !name.Equals(command.Name, StringComparison.OrdinalIgnoreCase))) + ")"
                        : "";
                    return "/" + command.Name + aliases;
                }));
                player.SendInfoMessage(ScChat.Field(permissionLabel, commands));
            }

            player.SendInfoMessage(ScChat.Field(
                "Note",
                "Permissions not attached to commands are omitted by the current API."));
        }
    }
}
