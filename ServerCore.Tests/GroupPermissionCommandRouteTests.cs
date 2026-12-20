using ServerCore;
using ServerCore.Groups;
using ServerCore.Permissions;

namespace ServerCore.Tests
{
    public class GroupPermissionCommandRouteTests
    {
        [Fact]
        public void GroupRoutes_UseExistingPermissionAndPreserveLegacySubcommandNames()
        {
            var router = new ScCommandRouter();
            EasyGroupModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "groups", "grant", "vip", "warp" }, out var grant));
            Assert.True(router.TryResolve(new[] { "groups", "addcommand", "vip", "warp" }, out var grantAlias));
            Assert.True(router.TryResolve(new[] { "groups", "revoke", "vip", "warp" }, out var revoke));
            Assert.True(router.TryResolve(new[] { "groups", "delcommand", "vip", "warp" }, out var revokeAlias));
            Assert.True(router.TryResolve(new[] { "groups", "list", "vip" }, out var list));
            Assert.True(router.TryResolve(new[] { "groups", "listcommand", "vip" }, out var listAlias));

            Assert.NotNull(grant);
            Assert.NotNull(grantAlias);
            Assert.NotNull(revoke);
            Assert.NotNull(revokeAlias);
            Assert.NotNull(list);
            Assert.NotNull(listAlias);
            Assert.Equal("easygroup.admin", grant.Permission);
            Assert.Equal("easygroup.admin", revoke.Permission);
            Assert.Equal("easygroup.admin", list.Permission);
            Assert.Same(grant.Handler, grantAlias.Handler);
            Assert.Same(revoke.Handler, revokeAlias.Handler);
            Assert.Same(list.Handler, listAlias.Handler);
            Assert.Equal(new[] { "vip", "warp" }, grant.Arguments);
            Assert.Equal(new[] { "vip" }, list.Arguments);
        }

        [Fact]
        public void GroupRoutes_UseHelpFallbackForRootAndUnknownActions()
        {
            var router = new ScCommandRouter();
            EasyGroupModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "groups" }, out var root));
            Assert.True(router.TryResolve(new[] { "groups", "unknown" }, out var unknown));

            Assert.NotNull(root);
            Assert.NotNull(unknown);
            Assert.Equal("groups", root.Path);
            Assert.Equal("groups", unknown.Path);
            Assert.Equal("easygroup.admin", root.Permission);
            Assert.Same(root.Handler, unknown.Handler);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
        }

        [Fact]
        public void PermissionRoutes_UseExistingPermissionAndPreserveLongNamespaceAliases()
        {
            var router = new ScCommandRouter();
            FindPermsModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "perms", "find", "sc" }, out var find));
            Assert.True(router.TryResolve(new[] { "permissions", "find", "sc" }, out var findAlias));
            Assert.True(router.TryResolve(new[] { "perms", "list" }, out var list));
            Assert.True(router.TryResolve(new[] { "permissions", "list" }, out var listAlias));

            Assert.NotNull(find);
            Assert.NotNull(findAlias);
            Assert.NotNull(list);
            Assert.NotNull(listAlias);
            Assert.Equal("findperms.use", find.Permission);
            Assert.Equal("findperms.use", list.Permission);
            Assert.Same(find.Handler, findAlias.Handler);
            Assert.Same(list.Handler, listAlias.Handler);
            Assert.Equal(new[] { "sc" }, find.Arguments);
            Assert.Empty(list.Arguments);
        }

        [Fact]
        public void PermissionRoutes_UseHelpFallbackForRootAndUnknownActions()
        {
            var router = new ScCommandRouter();
            FindPermsModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "perms" }, out var root));
            Assert.True(router.TryResolve(new[] { "perms", "unknown" }, out var unknown));

            Assert.NotNull(root);
            Assert.NotNull(unknown);
            Assert.Equal("perms", root.Path);
            Assert.Equal("perms", unknown.Path);
            Assert.Equal("findperms.use", root.Permission);
            Assert.Same(root.Handler, unknown.Handler);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
        }
    }
}
