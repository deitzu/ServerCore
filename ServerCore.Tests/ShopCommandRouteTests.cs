using ServerCore;
using ServerCore.Economy;

namespace ServerCore.Tests
{
    public class ShopCommandRouteTests
    {
        [Fact]
        public void RegisterCommandRoutes_UsesExistingPublicShopPermissions()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "shop", "list" }, out var list));
            Assert.True(router.TryResolve(new[] { "shop" }, out var shopAlias));
            Assert.True(router.TryResolve(new[] { "shop", "info", "VIP" }, out var info));
            Assert.True(router.TryResolve(new[] { "shop", "buy", "VIP" }, out var buy));

            Assert.NotNull(list);
            Assert.NotNull(shopAlias);
            Assert.NotNull(info);
            Assert.NotNull(buy);
            Assert.Equal("shop list", list.Path);
            Assert.Equal("shop list", shopAlias.CanonicalPath);
            Assert.False(shopAlias.IsHelpGroup);
            Assert.Equal("ecoshop.user.shop", list.Permission);
            Assert.Equal("ecoshop.user.shop", shopAlias.Permission);
            Assert.Equal("ecoshop.user.shop", info.Permission);
            Assert.Equal("ecoshop.user.buy", buy.Permission);
            Assert.Same(list.Handler, shopAlias.Handler);
            Assert.Equal(new[] { "VIP" }, info.Arguments);
            Assert.Equal(new[] { "VIP" }, buy.Arguments);
        }

        [Fact]
        public void RegisterCommandRoutes_UsesAdminPermissionForShopManagement()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "shop", "admin", "list" }, out var list));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "add", "vip", "VIP", "1000" }, out var add));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "remove", "vip" }, out var remove));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "price", "vip", "1200" }, out var price));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "rename", "vip", "VIP+" }, out var rename));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "group", "vip", "mvp" }, out var group));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "clear" }, out var clear));

            Assert.NotNull(list);
            Assert.NotNull(add);
            Assert.NotNull(remove);
            Assert.NotNull(price);
            Assert.NotNull(rename);
            Assert.NotNull(group);
            Assert.NotNull(clear);

            foreach (var route in new[] { list!, add!, remove!, price!, rename!, group!, clear! })
            {
                Assert.Equal("ecoshop.admin.manage", route.Permission);
                Assert.Equal("ecoshop.user.shop", route.AdditionalPermission);
            }

            Assert.Equal("shop admin list", list.Path);
            Assert.Equal("shop admin add", add.Path);
            Assert.Equal("shop admin remove", remove.Path);
            Assert.Equal("shop admin price", price.Path);
            Assert.Equal("shop admin rename", rename.Path);
            Assert.Equal("shop admin group", group.Path);
            Assert.Equal("shop admin clear", clear.Path);
            Assert.Equal(new[] { "vip", "VIP", "1000" }, add.Arguments);
            Assert.Equal(new[] { "vip", "1200" }, price.Arguments);
        }

        [Fact]
        public void RegisterCommandRoutes_PreservesLongShopAdminSpellingsAsAliases()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "shop", "admin", "set-price", "vip", "1200" }, out var priceAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "setprice", "vip", "1200" }, out var compactPriceAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "set-name", "vip", "VIP+" }, out var renameAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "setname", "vip", "VIP+" }, out var compactRenameAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "set-group", "vip", "mvp" }, out var groupAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "setgroup", "vip", "mvp" }, out var compactGroupAlias));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "del", "vip" }, out var removeAlias));

            Assert.NotNull(priceAlias);
            Assert.NotNull(compactPriceAlias);
            Assert.NotNull(renameAlias);
            Assert.NotNull(compactRenameAlias);
            Assert.NotNull(groupAlias);
            Assert.NotNull(compactGroupAlias);
            Assert.NotNull(removeAlias);
            Assert.Equal("ecoshop.admin.manage", priceAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", renameAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", groupAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", removeAlias.Permission);
            Assert.Equal("ecoshop.user.shop", priceAlias.AdditionalPermission);
            Assert.Equal("ecoshop.user.shop", renameAlias.AdditionalPermission);
            Assert.Equal("ecoshop.user.shop", groupAlias.AdditionalPermission);
            Assert.Equal("ecoshop.user.shop", removeAlias.AdditionalPermission);
            Assert.Same(priceAlias.Handler, compactPriceAlias.Handler);
            Assert.Same(renameAlias.Handler, compactRenameAlias.Handler);
            Assert.Same(groupAlias.Handler, compactGroupAlias.Handler);
            Assert.Same(priceAlias.Handler, GetHandler(router, "shop", "admin", "price", "vip", "1200"));
            Assert.Same(renameAlias.Handler, GetHandler(router, "shop", "admin", "rename", "vip", "VIP+"));
            Assert.Same(groupAlias.Handler, GetHandler(router, "shop", "admin", "group", "vip", "mvp"));
            Assert.Same(removeAlias.Handler, GetHandler(router, "shop", "admin", "remove", "vip"));
        }

        [Fact]
        public void RegisterCommandRoutes_PrefersSpecificShopAdminActions()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "shop", "admin", "rename", "vip", "VIP+" }, out var rename));
            Assert.True(router.TryResolve(new[] { "shop", "admin", "unknown" }, out var fallback));

            Assert.NotNull(rename);
            Assert.NotNull(fallback);
            Assert.Equal("shop admin rename", rename.Path);
            Assert.Equal("shop admin", fallback.Path);
            Assert.Equal(new[] { "vip", "VIP+" }, rename.Arguments);
            Assert.Equal(new[] { "unknown" }, fallback.Arguments);
            Assert.Equal("ecoshop.admin.manage", fallback.Permission);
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
