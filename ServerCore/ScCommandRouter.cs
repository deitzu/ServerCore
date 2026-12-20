using TShockAPI;

namespace ServerCore
{
    internal sealed class ScCommandRouter
    {
        internal delegate void ScCommandHandler(TSPlayer player, IReadOnlyList<string> arguments);

        internal sealed record RouteMatch(
            string Path,
            string CanonicalPath,
            string? Permission,
            string Usage,
            string? PermissionDeniedMessage,
            ScCommandHandler Handler,
            IReadOnlyList<string> Arguments,
            string? HelpText,
            string? AdditionalPermission,
            bool IsHelpGroup,
            bool IsAlias);

        internal sealed record RouteHelp(
            string Path,
            string Usage,
            string Description);

        private sealed record Route(
            string Path,
            string CanonicalPath,
            string[] Segments,
            string? Permission,
            string Usage,
            string? PermissionDeniedMessage,
            ScCommandHandler Handler,
            string? HelpText,
            string? AdditionalPermission,
            bool IsHelpGroup,
            bool IsAlias);

        private readonly List<Route> _routes = new();

        internal void Register(
            string path,
            string? permission,
            string usage,
            ScCommandHandler handler,
            string? permissionDeniedMessage = null,
            string? helpText = null,
            string? additionalPermission = null,
            bool isHelpGroup = false,
            IReadOnlyList<string>? aliases = null)
        {
            ArgumentNullException.ThrowIfNull(handler);

            RegisterPath(
                path,
                permission,
                usage,
                handler,
                permissionDeniedMessage,
                helpText,
                additionalPermission,
                isHelpGroup,
                isAlias: false,
                canonicalPath: path);

            if (aliases == null)
                return;

            foreach (string alias in aliases)
            {
                RegisterPath(
                    alias,
                    permission,
                    usage,
                    handler,
                    permissionDeniedMessage,
                    helpText,
                    additionalPermission,
                    isHelpGroup,
                    isAlias: true,
                    canonicalPath: path);
            }
        }

        private void RegisterPath(
            string path,
            string? permission,
            string usage,
            ScCommandHandler handler,
            string? permissionDeniedMessage,
            string? helpText,
            string? additionalPermission,
            bool isHelpGroup,
            bool isAlias,
            string canonicalPath)
        {
            string[] segments = SplitPath(path);
            string normalizedCanonicalPath = string.Join(" ", SplitPath(canonicalPath));
            string normalizedPath = string.Join(" ", segments);

            if (_routes.Any(route => route.Path.Equals(normalizedPath, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"The ServerCore route '{normalizedPath}' is already registered.");

            _routes.Add(new Route(
                normalizedPath,
                normalizedCanonicalPath,
                segments,
                permission,
                usage,
                permissionDeniedMessage,
                handler,
                helpText,
                additionalPermission,
                isHelpGroup,
                isAlias));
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
                route.CanonicalPath,
                route.Permission,
                route.Usage,
                route.PermissionDeniedMessage,
                route.Handler,
                parameters.Skip(route.Segments.Length).ToArray(),
                route.HelpText,
                route.AdditionalPermission,
                route.IsHelpGroup,
                route.IsAlias);

            return true;
        }

        internal IReadOnlyList<RouteHelp> GetHelpEntries(
            IReadOnlyList<string> prefix,
            Func<string, bool> hasPermission)
        {
            ArgumentNullException.ThrowIfNull(prefix);
            ArgumentNullException.ThrowIfNull(hasPermission);

            // Help is intentionally available at the root or one module level only.
            if (prefix.Count > 1)
                return Array.Empty<RouteHelp>();

            Route[] visibleRoutes = _routes
                .Where(route => !route.IsAlias)
                .Where(route => StartsWith(route.Segments, prefix))
                .Where(route => CanViewHelp(route, hasPermission))
                .ToArray();

            if (visibleRoutes.Length == 0)
            {
                Route? alias = _routes.FirstOrDefault(route =>
                    route.IsAlias &&
                    route.Segments.Length == prefix.Count &&
                    StartsWith(route.Segments, prefix) &&
                    CanViewHelp(route, hasPermission));

                if (alias != null && !alias.CanonicalPath.Equals(alias.Path, StringComparison.OrdinalIgnoreCase))
                    return GetHelpEntries(SplitPath(alias.CanonicalPath), hasPermission);
            }

            Route[] descendants = visibleRoutes
                .Where(route => route.Segments.Length > prefix.Count)
                .ToArray();

            return descendants
                .Where(route =>
                    !route.IsHelpGroup &&
                    !descendants.Any(other =>
                        other.Segments.Length > route.Segments.Length &&
                        StartsWith(other.Segments, route.Segments)))
                .OrderBy(route => route.Path, StringComparer.OrdinalIgnoreCase)
                .Select(route => new RouteHelp(
                    route.Path,
                    route.Usage,
                    route.HelpText ?? "Command syntax and arguments."))
                .ToArray();
        }

        internal void Dispatch(CommandArgs args)
        {
            ArgumentNullException.ThrowIfNull(args);

            string[] parameters = args.Parameters.ToArray();

            if (TryGetModuleHelpPrefix(parameters, out string[] prefix))
            {
                if (!CanAccessHelp(args.Player, prefix))
                    return;

                HelpModule.ShowContextHelp(args.Player, prefix);
                return;
            }

            if (!TryResolve(parameters, out RouteMatch? match) || match == null)
            {
                ScChat.SendError(args.Player, "Unknown command. Use /sc help.");
                return;
            }

            if (!HasRoutePermissions(args.Player, match.Permission, match.AdditionalPermission))
            {
                SendPermissionDenied(args.Player, match);
                return;
            }

            if (match.IsHelpGroup && match.Arguments.Count == 0)
            {
                HelpModule.ShowContextHelp(args.Player, SplitPath(match.CanonicalPath));
                return;
            }

            match.Handler(args.Player, match.Arguments);
        }

        internal static bool TryGetModuleHelpPrefix(
            IReadOnlyList<string> parameters,
            out string[] prefix)
        {
            ArgumentNullException.ThrowIfNull(parameters);

            if (parameters.Count == 2 &&
                parameters[1].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                prefix = new[] { parameters[0] };
                return true;
            }

            prefix = Array.Empty<string>();
            return false;
        }

        private bool CanAccessHelp(TSPlayer player, IReadOnlyList<string> prefix)
        {
            if (prefix.Count != 1 ||
                !TryResolve(prefix, out RouteMatch? context) ||
                context == null ||
                context.Path.Length == 0)
            {
                ScChat.SendError(player, $"No module help is available for '/sc {string.Join(" ", prefix)}'. Use /sc help.");
                return false;
            }

            bool hasModuleRoutes = _routes.Any(route =>
                !route.IsAlias &&
                route.Segments.Length > prefix.Count &&
                StartsWith(route.Segments, prefix));
            bool isModuleAlias = context.IsAlias && SplitPath(context.CanonicalPath).Length == 1;

            if (!hasModuleRoutes && !isModuleAlias)
            {
                ScChat.SendError(player, $"'{prefix[0]}' is not a help module. Use /sc help.");
                return false;
            }

            if (!HasRoutePermissions(player, context.Permission, context.AdditionalPermission))
            {
                SendPermissionDenied(player, context);
                return false;
            }

            return true;
        }

        private static bool HasRoutePermissions(TSPlayer player, string? permission, string? additionalPermission)
        {
            return (string.IsNullOrWhiteSpace(permission) || player.HasPermission(permission)) &&
                   (string.IsNullOrWhiteSpace(additionalPermission) || player.HasPermission(additionalPermission));
        }

        private static bool CanViewHelp(Route route, Func<string, bool> hasPermission)
        {
            return (string.IsNullOrWhiteSpace(route.Permission) || hasPermission(route.Permission)) &&
                   (string.IsNullOrWhiteSpace(route.AdditionalPermission) || hasPermission(route.AdditionalPermission));
        }

        private static void SendPermissionDenied(TSPlayer player, RouteMatch match)
        {
            ScChat.SendError(
                player,
                match.PermissionDeniedMessage ?? "You do not have permission to use this command.");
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

        private static bool StartsWith(IReadOnlyList<string> value, IReadOnlyList<string> prefix)
        {
            if (prefix.Count > value.Count)
                return false;

            for (int i = 0; i < prefix.Count; i++)
            {
                if (!value[i].Equals(prefix[i], StringComparison.OrdinalIgnoreCase))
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
