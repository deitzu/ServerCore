using ServerCore;
using ServerCore.Economy;
using TShockAPI;

namespace ServerCore.Operations
{
    public static class OperationCommands
    {
        private const string Permission = "ecoshop.admin.manage";

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "ops",
                Permission,
                "/sc ops <run|tasks|bc> ...",
                ShowHelpRoute,
                aliases: new[] { "operations" });
            router.Register(
                "ops run",
                Permission,
                "/sc ops run <command1; command2; ...>",
                MultiRunRoute,
                aliases: new[] { "operations run" });
            router.Register(
                "ops tasks",
                Permission,
                "/sc ops tasks",
                ListTasksRoute,
                aliases: new[] { "operations tasks" });
            router.Register(
                "ops bc",
                Permission,
                "/sc ops bc <r,g,b> <message>",
                SendRoute,
                aliases: new[] { "ops broadcast", "operations bc", "operations broadcast" });
        }

        public static void MultiRun(CommandArgs args) =>
            MultiRun(args.Player, args.Parameters);

        public static void Send(CommandArgs args) =>
            Send(args.Player, args.Parameters);

        public static void ListTasks(CommandArgs args) =>
            ListTasks(args.Player, Array.Empty<string>());

        internal static IReadOnlyList<string> ParseCommands(IReadOnlyList<string> parameters)
        {
            if (parameters.Count == 0)
                return Array.Empty<string>();

            return string.Join(" ", parameters)
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(command => command.Trim())
                .Where(command => command.Length > 0)
                .ToArray();
        }

        private static void ShowHelpRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            ShowHelp(player);
            if (arguments.Count > 0 &&
                !arguments[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                ScChat.SendError(player, $"Unknown operations action '{arguments[0]}'.");
            }
        }

        private static void MultiRunRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            MultiRun(player, arguments);

        private static void ListTasksRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            ListTasks(player, arguments);

        private static void SendRoute(TSPlayer player, IReadOnlyList<string> arguments) =>
            Send(player, arguments);

        private static void ShowHelp(TSPlayer player)
        {
            ScChat.SendHeader(player, "Server Operations");
            player.SendInfoMessage(ScChat.Command("/sc ops run <command1; command2; ...>", "Queue multiple server commands."));
            player.SendInfoMessage(ScChat.Command("/sc ops tasks", "List scheduled task status."));
            player.SendInfoMessage(ScChat.Command("/sc ops bc <r,g,b> <message>", "Broadcast a message using an RGB color."));
            player.SendInfoMessage(ScChat.Field("Legacy", "/run, /tasks, /send"));
        }

        private static void MultiRun(TSPlayer player, IReadOnlyList<string> parameters)
        {
            IReadOnlyList<string> commands = ParseCommands(parameters);
            if (commands.Count == 0)
            {
                ScChat.SendError(player, "No commands to queue. Syntax: /sc ops run <command1; command2; ...>");
                return;
            }

            foreach (string command in commands)
            {
                string commandText = command.StartsWith("/", StringComparison.Ordinal)
                    ? command
                    : "/" + command;

                ServerCore.NextTick(() =>
                    TShockAPI.Commands.HandleCommand(player, commandText));
            }

            string noun = commands.Count == 1 ? "command" : "commands";
            ScChat.SendSuccess(player, $"Queued {commands.Count} {noun}.");
        }

        private static void Send(TSPlayer player, IReadOnlyList<string> parameters)
        {
            if (parameters.Count < 2)
            {
                ScChat.SendError(player, "Syntax: /sc ops bc <r,g,b> <message>");
                return;
            }

            string[] colors = parameters[0].Split(',');
            if (colors.Length != 3 ||
                !byte.TryParse(colors[0].Trim(), out byte red) ||
                !byte.TryParse(colors[1].Trim(), out byte green) ||
                !byte.TryParse(colors[2].Trim(), out byte blue))
            {
                ScChat.SendError(player, "Invalid color format. Use: 255,255,255");
                return;
            }

            string message = string.Join(" ", parameters.Skip(1));
            TShock.Utils.Broadcast(message, red, green, blue);
        }

        private static void ListTasks(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count > 0)
            {
                ScChat.SendError(player, "Syntax: /sc ops tasks");
                return;
            }

            ScChat.SendHeader(player, "Scheduled Tasks");
            var tasks = EcoShopModule.Config.ScheduledTasks;
            if (tasks == null || tasks.All(task => task == null))
            {
                ScChat.SendWarning(player, "No scheduled tasks configured.");
                return;
            }

            foreach (var task in tasks)
            {
                if (task == null)
                    continue;

                string taskName = string.IsNullOrWhiteSpace(task.Name) ? "(unnamed)" : task.Name;
                DateTime lastRun = string.IsNullOrWhiteSpace(task.Name)
                    ? DateTime.MinValue
                    : EcoShopModule.DB.GetLastRunTime(task.Name);
                string lastRunText = lastRun == DateTime.MinValue
                    ? "Never"
                    : lastRun.ToString("yyyy-MM-dd HH:mm:ss");

                string command = task.Command?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(command) && !command.StartsWith("/", StringComparison.Ordinal))
                    command = "/" + command;

                player.SendInfoMessage(ScChat.Section(taskName));
                player.SendInfoMessage(ScChat.StatusField(
                    "Status",
                    task.Enabled ? "Enabled" : "Disabled",
                    task.Enabled ? ScChat.SuccessColor : ScChat.WarningColor));
                player.SendInfoMessage(ScChat.Field("Command", string.IsNullOrEmpty(command) ? "(empty)" : command));
                player.SendInfoMessage(ScChat.Field("Interval", task.Interval));
                player.SendInfoMessage(ScChat.Field("Last run", lastRunText));
            }
        }
    }
}
