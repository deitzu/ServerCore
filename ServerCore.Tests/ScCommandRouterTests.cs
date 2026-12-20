using ServerCore;

namespace ServerCore.Tests
{
    public class ScCommandRouterTests
    {
        [Fact]
        public void TryResolve_PrefersLongestMatchingRoute()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register("shop", "shop.use", "/sc shop", handler);
            router.Register("shop info", "shop.info", "/sc shop info <rank>", handler);

            Assert.True(router.TryResolve(new[] { "SHOP", "INFO", "VIP" }, out var match));
            Assert.NotNull(match);
            Assert.Equal("shop info", match.Path);
            Assert.Equal("shop.info", match.Permission);
            Assert.Equal(new[] { "VIP" }, match.Arguments);
        }

        [Fact]
        public void TryResolve_PreservesRouteSpecificPermissionForFallbackAndCanonicalRoutes()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register(string.Empty, "servercore.help", "/sc help", handler);
            router.Register("economy balance", "ecoshop.user.balance", "/sc economy balance", handler);

            Assert.True(router.TryResolve(Array.Empty<string>(), out var help));
            Assert.True(router.TryResolve(new[] { "unknown" }, out var fallback));
            Assert.True(router.TryResolve(new[] { "economy", "balance" }, out var economy));

            Assert.NotNull(help);
            Assert.NotNull(fallback);
            Assert.NotNull(economy);
            Assert.Equal("servercore.help", help.Permission);
            Assert.Equal("servercore.help", fallback.Permission);
            Assert.Equal("ecoshop.user.balance", economy.Permission);
        }

        [Fact]
        public void TryResolve_MatchesRoutesCaseInsensitively()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register("discord status", null, "/sc discord status", handler);

            Assert.True(router.TryResolve(new[] { "DiScOrD", "StAtUs" }, out var match));
            Assert.NotNull(match);
            Assert.Equal("discord status", match.Path);
        }

        [Fact]
        public void Register_AllowsAliasesToShareTheSameHandlerAndPermission()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register(
                "update auto",
                "servercore.help",
                "/sc update auto <on|off>",
                handler,
                permissionDeniedMessage: "No permission.",
                aliases: new[] { "update autoupdate", "autoupdate" });

            Assert.True(router.TryResolve(new[] { "update", "auto", "on" }, out var canonical));
            Assert.True(router.TryResolve(new[] { "update", "autoupdate", "off" }, out var longAlias));
            Assert.True(router.TryResolve(new[] { "autoupdate", "off" }, out var shortAlias));

            Assert.NotNull(canonical);
            Assert.NotNull(longAlias);
            Assert.NotNull(shortAlias);
            Assert.Equal(canonical.Permission, longAlias.Permission);
            Assert.Equal(canonical.Permission, shortAlias.Permission);
            Assert.Same(canonical.Handler, longAlias.Handler);
            Assert.Same(canonical.Handler, shortAlias.Handler);
            Assert.Equal(new[] { "on" }, canonical.Arguments);
            Assert.Equal(new[] { "off" }, longAlias.Arguments);
            Assert.Equal(new[] { "off" }, shortAlias.Arguments);
        }

        [Fact]
        public void Register_RejectsDuplicateRoutes()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register("shop list", null, "/sc shop list", handler);

            Assert.Throws<InvalidOperationException>(() =>
                router.Register("SHOP LIST", null, "/sc shop list", handler));
        }


        [Fact]
        public void GetHelpEntries_ListsCanonicalLeafCommandsForRootAndModule()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register(
                "eco",
                "servercore.help",
                "/sc eco help",
                handler,
                helpText: "Economy commands.",
                isHelpGroup: true);
            router.Register(
                "eco bal",
                "eco.balance",
                "/sc eco bal [player]",
                handler,
                helpText: "View a balance.");
            router.Register(
                "eco admin",
                "eco.admin",
                "/sc eco admin <action> ...",
                handler,
                helpText: "Economy administration.");
            router.Register(
                "eco admin give",
                "eco.admin",
                "/sc eco admin give <player> <amount>",
                handler,
                helpText: "Add funds to a balance.",
                aliases: new[] { "economy admin give" });
            router.Register(
                "eco admin take",
                "eco.admin",
                "/sc eco admin take <player> <amount>",
                handler,
                helpText: "Remove funds from a balance.");

            var root = router.GetHelpEntries(Array.Empty<string>(), _ => true);
            var economy = router.GetHelpEntries(new[] { "eco" }, _ => true);
            var nestedAdmin = router.GetHelpEntries(new[] { "eco", "admin" }, _ => true);

            string[] expected = { "eco admin give", "eco admin take", "eco bal" };
            Assert.Equal(expected, root.Select(entry => entry.Path).OrderBy(path => path, StringComparer.Ordinal));
            Assert.Equal(expected, economy.Select(entry => entry.Path).OrderBy(path => path, StringComparer.Ordinal));
            Assert.Empty(nestedAdmin);
            Assert.DoesNotContain(root, entry => entry.Path == "eco" || entry.Path == "eco admin" ||
                                                   entry.Path == "economy admin give");
        }

        [Fact]
        public void GetHelpEntries_ResolvesModuleAliasesToCanonicalRoutes()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register(
                "perms",
                "findperms.use",
                "/sc perms <find|list>",
                handler,
                helpText: "Permission lookup.",
                isHelpGroup: true,
                aliases: new[] { "permissions" });
            router.Register(
                "perms find",
                "findperms.use",
                "/sc perms find <command>",
                handler,
                helpText: "Find command permissions.");

            var aliasHelp = router.GetHelpEntries(new[] { "permissions" }, _ => true);
            var nestedHelp = router.GetHelpEntries(new[] { "perms", "find" }, _ => true);

            Assert.Single(aliasHelp);
            Assert.Equal("perms find", aliasHelp[0].Path);
            Assert.Empty(nestedHelp);
        }


        [Fact]
        public void TryGetModuleHelpPrefix_OnlyAcceptsOneModuleLevel()
        {
            Assert.True(ScCommandRouter.TryGetModuleHelpPrefix(new[] { "mod", "help" }, out var prefix));
            Assert.Equal(new[] { "mod" }, prefix);

            Assert.False(ScCommandRouter.TryGetModuleHelpPrefix(new[] { "mod", "ban", "help" }, out _));
            Assert.False(ScCommandRouter.TryGetModuleHelpPrefix(new[] { "shop", "admin", "help" }, out _));
            Assert.False(ScCommandRouter.TryGetModuleHelpPrefix(new[] { "help" }, out _));
        }

        [Fact]
        public void GetHelpEntries_DoesNotExposeHelpGroupsWithoutVisibleCommands()
        {
            var router = new ScCommandRouter();
            router.Register(
                "discord",
                "servercore.help",
                "/sc discord <status|link|token>",
                (_, _) => { },
                helpText: "Discord integration.",
                isHelpGroup: true);

            var rootEntries = router.GetHelpEntries(Array.Empty<string>(), permission =>
                permission == "servercore.help");
            var discordEntries = router.GetHelpEntries(new[] { "discord" }, permission =>
                permission == "servercore.help");

            Assert.Empty(rootEntries);
            Assert.Empty(discordEntries);
        }

        [Fact]
        public void GetHelpEntries_RespectsSecondaryAdditionalPermissions()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler handler = (_, _) => { };

            router.Register("discord", "servercore.help", "/sc discord help", handler, isHelpGroup: true);
            router.Register(
                "discord status",
                "servercore.help",
                "/sc discord status",
                handler,
                helpText: "View diagnostics.",
                additionalPermission: "servercore.admin");
            router.Register(
                "discord link",
                "servercore.user",
                "/sc discord link",
                handler,
                helpText: "Link an account.");

            var entries = router.GetHelpEntries(new[] { "discord" }, permission =>
                permission == "servercore.help" || permission == "servercore.user");

            Assert.Single(entries);
            Assert.Equal("discord link", entries[0].Path);
        }

        [Fact]
        public void TryResolve_ReturnsFalseWhenNoRouteMatchesAndNoFallbackIsRegistered()
        {
            var router = new ScCommandRouter();
            router.Register("help", null, "/sc help", (_, _) => { });

            Assert.False(router.TryResolve(new[] { "not-a-route" }, out var match));
            Assert.Null(match);
        }

        [Fact]
        public void TryResolve_UsesEmptyPathAsFallbackForHelpAndUnknownCommands()
        {
            var router = new ScCommandRouter();
            ScCommandRouter.ScCommandHandler helpHandler = (_, _) => { };

            router.Register(string.Empty, null, "/sc help", helpHandler);
            router.Register("discord", null, "/sc discord status", (_, _) => { });

            Assert.True(router.TryResolve(Array.Empty<string>(), out var root));
            Assert.True(router.TryResolve(new[] { "unknown" }, out var fallback));
            Assert.True(router.TryResolve(new[] { "discord", "status" }, out var discord));

            Assert.NotNull(root);
            Assert.NotNull(fallback);
            Assert.NotNull(discord);
            Assert.Equal(string.Empty, root.Path);
            Assert.Equal(string.Empty, fallback.Path);
            Assert.Equal("discord", discord.Path);
            Assert.Same(helpHandler, fallback.Handler);
        }
    }
}
