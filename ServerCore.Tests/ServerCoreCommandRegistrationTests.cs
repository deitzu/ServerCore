using ServerCore;
using ServerCore.Discord;
using ServerCore.Economy;
using ServerCore.Groups;
using ServerCore.Moderation;
using ServerCore.Operations;
using ServerCore.Permissions;
using ServerCore.Updater;

namespace ServerCore.Tests
{
    public class ServerCoreCommandRegistrationTests
    {
        [Fact]
        public void RegisterAllModules_DoesNotCreateRouteCollisions()
        {
            var router = new ScCommandRouter();

            EcoShopModule.RegisterCommandRoutes(router);
            FindPermsModule.RegisterCommandRoutes(router);
            EasyGroupModule.RegisterCommandRoutes(router);
            OperationCommands.RegisterCommandRoutes(router);
            BanCommands.RegisterCommandRoutes(router);
            DiscordModule.RegisterCommandRoutes(router);
            UpdateModule.RegisterCommandRoutes(router);
            HelpModule.RegisterCommandRoutes(router);

            AssertResolved(router, Array.Empty<string>(), "");
            AssertResolved(router, new[] { "eco", "bal" }, "eco bal");
            AssertResolved(router, new[] { "shop", "admin", "list" }, "shop admin list");
            AssertResolved(router, new[] { "groups", "grant" }, "groups grant");
            AssertResolved(router, new[] { "perms", "find" }, "perms find");
            AssertResolved(router, new[] { "ops", "run" }, "ops run");
            AssertResolved(router, new[] { "mod", "ban" }, "mod ban");
            AssertResolved(router, new[] { "discord", "status" }, "discord status");
            AssertResolved(router, new[] { "update", "download" }, "update download");
            AssertResolved(router, new[] { "update", "auto" }, "update auto");
        }


        [Fact]
        public void ContextualHelp_UsesRegisteredLeafRoutesAtModuleLevel()
        {
            var router = new ScCommandRouter();

            EcoShopModule.RegisterCommandRoutes(router);
            FindPermsModule.RegisterCommandRoutes(router);
            EasyGroupModule.RegisterCommandRoutes(router);
            OperationCommands.RegisterCommandRoutes(router);
            BanCommands.RegisterCommandRoutes(router);
            DiscordModule.RegisterCommandRoutes(router);
            UpdateModule.RegisterCommandRoutes(router);
            HelpModule.RegisterCommandRoutes(router);

            var rootPaths = router.GetHelpEntries(Array.Empty<string>(), _ => true)
                .Select(entry => entry.Path)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var shopPaths = router.GetHelpEntries(new[] { "shop" }, _ => true)
                .Select(entry => entry.Path)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var economyPaths = router.GetHelpEntries(new[] { "eco" }, _ => true)
                .Select(entry => entry.Path)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var nestedShopHelp = router.GetHelpEntries(new[] { "shop", "admin" }, _ => true);
            var nestedEconomyHelp = router.GetHelpEntries(new[] { "eco", "admin", "give" }, _ => true);

            Assert.Contains("eco bal", rootPaths);
            Assert.Contains("shop admin price", rootPaths);
            Assert.Contains("discord link", rootPaths);
            Assert.DoesNotContain("eco", rootPaths);
            Assert.DoesNotContain("shop admin", rootPaths);
            Assert.Contains("shop admin rename", shopPaths);
            Assert.Contains("shop list", shopPaths);
            Assert.Contains("eco admin give", economyPaths);
            Assert.Contains("eco bal", economyPaths);
            Assert.Empty(nestedShopHelp);
            Assert.Empty(nestedEconomyHelp);
        }

        private static void AssertResolved(
            ScCommandRouter router,
            IReadOnlyList<string> parameters,
            string expectedPath)
        {
            Assert.True(router.TryResolve(parameters, out var match));
            Assert.NotNull(match);
            Assert.Equal(expectedPath, match.Path);
        }
    }
}
