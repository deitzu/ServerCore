using ServerCore;
using ServerCore.Discord;
using ServerCore.Updater;

namespace ServerCore.Tests
{
    public class DiscordUpdaterCommandRouteTests
    {
        [Fact]
        public void RegisterCommandRoutes_UsesExpectedPermissionsAndPaths()
        {
            var router = new ScCommandRouter();
            DiscordModule.RegisterCommandRoutes(router);
            UpdateModule.RegisterCommandRoutes(router);
            HelpModule.RegisterCommandRoutes(router);

            var discord = Resolve(router, "discord");
            var status = Resolve(router, "discord", "status");
            var link = Resolve(router, "discord", "link");
            var discordToken = Resolve(router, "discord", "token", "bot-token");
            var updater = Resolve(router, "update");
            var download = Resolve(router, "update", "download", "--latest");
            var updateToken = Resolve(router, "update", "token", "github-token");
            var autoUpdate = Resolve(router, "update", "auto", "on");
            var autoUpdateAlias = Resolve(router, "autoupdate", "on");

            Assert.Equal("discord", discord.Path);
            Assert.Equal("discord status", status.Path);
            Assert.Equal("discord link", link.Path);
            Assert.Equal("discord token", discordToken.Path);
            Assert.Equal("update", updater.Path);
            Assert.Equal("update download", download.Path);
            Assert.Equal("update token", updateToken.Path);
            Assert.Equal("update auto", autoUpdate.Path);
            Assert.Equal("autoupdate", autoUpdateAlias.Path);
            Assert.Equal(new[] { "on" }, autoUpdate.Arguments);
            Assert.Equal(new[] { "on" }, autoUpdateAlias.Arguments);
            Assert.Same(autoUpdate.Handler, autoUpdateAlias.Handler);

            Assert.Equal("servercore.help", discord.Permission);
            Assert.Equal("servercore.help", status.Permission);
            Assert.Equal("servercore.admin", status.AdditionalPermission);
            Assert.Equal("servercore.user", link.Permission);
            Assert.Equal("servercore.admin", discordToken.Permission);
            Assert.Equal("servercore.admin", updater.Permission);
            Assert.Equal("servercore.admin", download.Permission);
            Assert.Equal("servercore.admin", updateToken.Permission);
            Assert.Equal("servercore.help", autoUpdate.Permission);
            Assert.Equal("servercore.admin", autoUpdate.AdditionalPermission);
            Assert.Equal("servercore.help", autoUpdateAlias.Permission);
            Assert.Equal("servercore.admin", autoUpdateAlias.AdditionalPermission);
        }

        [Fact]
        public void RegisterCommandRoutes_UsesModuleHelpForUnknownActions()
        {
            var router = new ScCommandRouter();
            DiscordModule.RegisterCommandRoutes(router);
            UpdateModule.RegisterCommandRoutes(router);
            HelpModule.RegisterCommandRoutes(router);

            var discordRoot = Resolve(router, "discord");
            var unknownDiscord = Resolve(router, "discord", "unknown");
            var updateRoot = Resolve(router, "update");
            var unknownUpdate = Resolve(router, "update", "unknown");

            Assert.Same(discordRoot.Handler, unknownDiscord.Handler);
            Assert.Equal(new[] { "unknown" }, unknownDiscord.Arguments);
            Assert.Same(updateRoot.Handler, unknownUpdate.Handler);
            Assert.Equal(new[] { "unknown" }, unknownUpdate.Arguments);
        }

        private static ScCommandRouter.RouteMatch Resolve(
            ScCommandRouter router,
            params string[] path)
        {
            Assert.True(router.TryResolve(path, out var match));
            Assert.NotNull(match);
            return match;
        }
    }
}
