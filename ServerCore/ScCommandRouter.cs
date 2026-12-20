using TShockAPI;

namespace ServerCore
{
    internal sealed class ScCommandRouter
    {
        internal delegate void ScCommandHandler(TSPlayer player, IReadOnlyList<string> arguments);

        internal sealed record RouteMatch(
            string Path,
            string? Permission,
            string Usage,
            string? PermissionDeniedMessage,
            ScCommandHandler Handler,
            IReadOnlyList<string> Arguments);

        private sealed record Route(
            string Path,
            string[] Segments,
            string? Permission,
            string Usage,
            string? PermissionDeniedMessage,
            ScCommandHandler Handler);

        private readonly List<Route> _routes = new();

        internal void Register(
            string path,
            string? permission,
            string usage,
            ScCommandHandler handler,
            string? permissionDeniedMessage = null,
            params string[] aliases)
        {
            ArgumentNullException.ThrowIfNull(handler);

            RegisterPath(path, permission, usage, handler, permissionDeniedMessage);

            foreach (string alias in aliases)
                RegisterPath(alias, permission, usage, handler, permissionDeniedMessage);
        }

        private void RegisterPath(
            string path,
            string? permission,
            string usage,
            ScCommandHandler handler,
            string? permissionDeniedMessage)
        {
            string[] segments = SplitPath(path);
            string normalizedPath = string.Join(" ", segments);

            if (_routes.Any(route => route.Path.Equals(normalizedPath, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"The ServerCore route '{normalizedPath}' is already registered.");

            _routes.Add(new Route(
                normalizedPath,
                segments,
                permission,
                usage,
                permissionDeniedMessage,
                handler));
        }

        internal bool TryResolve(IReadOnlyList<string> parameters, out RouteMatch? match)
        {
            ArgumentNullException.ThrowIfNull(parameters);

            Route? route = _routes
                .Where(candidate => Matches(candidate.Segments, parameters))
                .OrderByDescending(candidate => candidate.Segments.Length)
                .FirstOrDefault();

            if (route == null)
            {
                match = null;
                return false;
            }

            match = new RouteMatch(
                route.Path,
                route.Permission,
                route.Usage,
                route.PermissionDeniedMessage,
                route.Handler,
                parameters.Skip(route.Segments.Length).ToArray());

            return true;
        }

        internal void Dispatch(CommandArgs args)
        {
            ArgumentNullException.ThrowIfNull(args);

            string[] parameters = args.Parameters.ToArray();
            if (!TryResolve(parameters, out RouteMatch? match) || match == null)
            {
                ScChat.SendError(args.Player, "Unknown command. Use /sc help.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(match.Permission) &&
                !args.Player.HasPermission(match.Permission))
            {
                ScChat.SendError(
                    args.Player,
                    match.PermissionDeniedMessage ?? "You do not have permission to use this command.");
                return;
            }

            match.Handler(args.Player, match.Arguments);
        }

        private static bool Matches(IReadOnlyList<string> route, IReadOnlyList<string> parameters)
        {
            if (route.Count > parameters.Count)
                return false;

            for (int i = 0; i < route.Count; i++)
            {
                if (!route[i].Equals(parameters[i], StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        private static string[] SplitPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return Array.Empty<string>();

            string[] segments = path.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Any(segment => segment.Any(char.IsWhiteSpace)))
                throw new ArgumentException("Route paths must contain space-separated command tokens.", nameof(path));

            return segments;
        }
    }
}
