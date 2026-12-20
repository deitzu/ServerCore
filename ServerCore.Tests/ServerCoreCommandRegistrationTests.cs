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
