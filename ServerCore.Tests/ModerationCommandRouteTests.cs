using ServerCore;
using ServerCore.Moderation;

namespace ServerCore.Tests
{
    public class ModerationCommandRouteTests
    {
        [Fact]
        public void RegisterCommandRoutes_UsesExistingPermissionAndCanonicalPaths()
        {
            var router = new ScCommandRouter();
            BanCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "mod", "ban", "reason" }, out var ban));
            Assert.True(router.TryResolve(new[] { "mod", "uuid", "player" }, out var uuid));
            Assert.True(router.TryResolve(new[] { "mod", "ip", "player" }, out var ip));

            Assert.NotNull(ban);
            Assert.NotNull(uuid);
            Assert.NotNull(ip);
            Assert.Equal("mod ban", ban.Path);
            Assert.Equal("mod uuid", uuid.Path);
            Assert.Equal("mod ip", ip.Path);
            Assert.Equal("ecoshop.admin.manage", ban.Permission);
            Assert.Equal("ecoshop.admin.manage", uuid.Permission);
            Assert.Equal("ecoshop.admin.manage", ip.Permission);
            Assert.Equal(new[] { "reason" }, ban.Arguments);
            Assert.Equal(new[] { "player" }, uuid.Arguments);
            Assert.Equal(new[] { "player" }, ip.Arguments);
        }

        [Fact]
        public void RegisterCommandRoutes_PreservesLongNamespaceAliases()
        {
            var router = new ScCommandRouter();
            BanCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "moderation", "ban-search", "reason" }, out var banAlias));
            Assert.True(router.TryResolve(new[] { "moderation", "uuid-match", "player" }, out var uuidAlias));
            Assert.True(router.TryResolve(new[] { "moderation", "ip-match", "player" }, out var ipAlias));

            Assert.NotNull(banAlias);
            Assert.NotNull(uuidAlias);
            Assert.NotNull(ipAlias);
            Assert.Equal("ecoshop.admin.manage", banAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", uuidAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", ipAlias.Permission);
            Assert.Same(banAlias.Handler, GetHandler(router, "mod", "ban", "reason"));
            Assert.Same(uuidAlias.Handler, GetHandler(router, "mod", "uuid", "player"));
            Assert.Same(ipAlias.Handler, GetHandler(router, "mod", "ip", "player"));
        }

        [Fact]
        public void RegisterCommandRoutes_UsesHelpFallbackForRootAndUnknownActions()
        {
            var router = new ScCommandRouter();
            BanCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "mod" }, out var root));
            Assert.True(router.TryResolve(new[] { "moderation", "unknown" }, out var unknown));

            Assert.NotNull(root);
            Assert.NotNull(unknown);
            Assert.Equal("mod", root.Path);
            Assert.Equal("moderation", unknown.Path);
            Assert.Equal("mod", unknown.CanonicalPath);
            Assert.Equal("ecoshop.admin.manage", root.Permission);
            Assert.Same(root.Handler, unknown.Handler);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
        }

        private static ScCommandRouter.ScCommandHandler GetHandler(
            ScCommandRouter router,
            params string[] path)
        {
            Assert.True(router.TryResolve(path, out var match));
            Assert.NotNull(match);
            return match.Handler;
        }
    }
}
