using ServerCore;
using ServerCore.Economy;

namespace ServerCore.Tests
{
    public class EconomyCommandRouteTests
    {
        [Fact]
        public void RegisterCommandRoutes_UsesExistingPlayerPermissionNodes()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "economy", "balance" }, out var balance));
            Assert.True(router.TryResolve(new[] { "economy", "pay" }, out var pay));
            Assert.True(router.TryResolve(new[] { "economy", "leaderboard" }, out var leaderboard));

            Assert.NotNull(balance);
            Assert.NotNull(pay);
            Assert.NotNull(leaderboard);
            Assert.Equal("ecoshop.user.balance", balance.Permission);
            Assert.Equal("ecoshop.user.pay", pay.Permission);
            Assert.Equal("ecoshop.user.balance", leaderboard.Permission);
        }

        [Fact]
        public void RegisterCommandRoutes_PrefersSpecificAdminActions()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(
                router.TryResolve(new[] { "economy", "admin", "give", "Player", "250" }, out var give));

            Assert.True(router.TryResolve(new[] { "economy", "admin", "reload" }, out var reload));

            Assert.NotNull(give);
            Assert.NotNull(reload);
            Assert.Equal("economy admin give", give.Path);
            Assert.Equal("economy admin reload", reload.Path);
            Assert.Equal("ecoshop.admin.manage", give.Permission);
            Assert.Equal("ecoshop.admin.manage", reload.Permission);
            Assert.Equal(new[] { "Player", "250" }, give.Arguments);
            Assert.Empty(reload.Arguments);
        }

        [Fact]
        public void RegisterCommandRoutes_KeepsAdminFallbackForHelpAndUnknownSubcommands()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "economy", "admin", "help" }, out var help));
            Assert.True(router.TryResolve(new[] { "economy", "admin", "unknown" }, out var unknown));

            Assert.NotNull(help);
            Assert.NotNull(unknown);
            Assert.Equal("economy admin", help.Path);
            Assert.Equal("economy admin", unknown.Path);
            Assert.Equal(new[] { "help" }, help.Arguments);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
            Assert.Equal("ecoshop.admin.manage", help.Permission);
            Assert.Equal("ecoshop.admin.manage", unknown.Permission);
        }
    }
}
