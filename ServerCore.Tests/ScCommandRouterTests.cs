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
                "No permission.",
                "update autoupdate",
                "autoupdate");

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
