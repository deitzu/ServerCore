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

            Assert.True(router.TryResolve(new[] { "eco", "bal" }, out var balance));
            Assert.True(router.TryResolve(new[] { "eco", "pay" }, out var pay));
            Assert.True(router.TryResolve(new[] { "economy", "pay" }, out var legacyPay));
            Assert.True(router.TryResolve(new[] { "eco", "lb" }, out var leaderboard));

            Assert.True(router.TryResolve(new[] { "economy", "balance" }, out var legacyBalance));
            Assert.True(router.TryResolve(new[] { "economy", "leaderboard" }, out var legacyLeaderboard));

            Assert.NotNull(balance);
            Assert.NotNull(pay);
            Assert.NotNull(leaderboard);
            Assert.NotNull(legacyPay);
            Assert.NotNull(legacyBalance);
            Assert.NotNull(legacyLeaderboard);
            Assert.Equal("eco bal", balance.Path);
            Assert.Equal("eco lb", leaderboard.Path);
            Assert.Equal("ecoshop.user.balance", balance.Permission);
            Assert.Equal("ecoshop.user.pay", pay.Permission);
            Assert.Equal("ecoshop.user.pay", legacyPay.Permission);
            Assert.Equal("ecoshop.user.balance", leaderboard.Permission);
            Assert.Same(pay.Handler, legacyPay.Handler);
            Assert.Same(balance.Handler, legacyBalance.Handler);
            Assert.Same(leaderboard.Handler, legacyLeaderboard.Handler);
        }

        [Fact]
        public void RegisterCommandRoutes_PrefersSpecificAdminActions()
        {
            var router = new ScCommandRouter();
            EcoShopModule.RegisterCommandRoutes(router);

            Assert.True(
                router.TryResolve(new[] { "eco", "admin", "give", "Player", "250" }, out var give));

            Assert.True(router.TryResolve(new[] { "eco", "admin", "reload" }, out var reload));
            Assert.True(router.TryResolve(new[] { "economy", "admin", "give", "Player", "250" }, out var legacyGive));
            Assert.True(router.TryResolve(new[] { "economy", "admin", "reload" }, out var legacyReload));

            Assert.NotNull(give);
            Assert.NotNull(reload);
            Assert.NotNull(legacyGive);
            Assert.NotNull(legacyReload);
            Assert.Equal("eco admin give", give.Path);
            Assert.Equal("eco admin reload", reload.Path);
            Assert.Same(give.Handler, legacyGive.Handler);
            Assert.Same(reload.Handler, legacyReload.Handler);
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

            Assert.True(router.TryResolve(new[] { "eco", "admin", "help" }, out var help));
            Assert.True(router.TryResolve(new[] { "eco", "admin", "unknown" }, out var unknown));

            Assert.NotNull(help);
            Assert.NotNull(unknown);
            Assert.Equal("eco admin", help.Path);
            Assert.Equal("eco admin", unknown.Path);
            Assert.Equal(new[] { "help" }, help.Arguments);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
            Assert.Equal("ecoshop.admin.manage", help.Permission);
            Assert.Equal("ecoshop.admin.manage", unknown.Permission);
        }
    }
}
