using ServerCore;
using ServerCore.Operations;

namespace ServerCore.Tests
{
    public class OperationCommandRouteTests
    {
        [Fact]
        public void RegisterCommandRoutes_UsesExistingPermissionAndCanonicalPaths()
        {
            var router = new ScCommandRouter();
            OperationCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "ops", "run", "save; who" }, out var run));
            Assert.True(router.TryResolve(new[] { "ops", "tasks" }, out var tasks));
            Assert.True(router.TryResolve(new[] { "ops", "bc", "255,255,255", "Hello" }, out var broadcast));

            Assert.NotNull(run);
            Assert.NotNull(tasks);
            Assert.NotNull(broadcast);
            Assert.Equal("ops run", run.Path);
            Assert.Equal("ops tasks", tasks.Path);
            Assert.Equal("ops bc", broadcast.Path);
            Assert.Equal("ecoshop.admin.manage", run.Permission);
            Assert.Equal("ecoshop.admin.manage", tasks.Permission);
            Assert.Equal("ecoshop.admin.manage", broadcast.Permission);
            Assert.Equal(new[] { "save; who" }, run.Arguments);
            Assert.Equal(new[] { "255,255,255", "Hello" }, broadcast.Arguments);
        }

        [Fact]
        public void RegisterCommandRoutes_PreservesLongNamespaceAliases()
        {
            var router = new ScCommandRouter();
            OperationCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "operations" }, out var operationsRoot));
            Assert.True(router.TryResolve(new[] { "operations", "run", "save" }, out var runAlias));
            Assert.True(router.TryResolve(new[] { "operations", "tasks" }, out var tasksAlias));
            Assert.True(router.TryResolve(new[] { "operations", "broadcast", "255,255,255", "Hello" }, out var broadcastAlias));
            Assert.True(router.TryResolve(new[] { "operations", "bc", "255,255,255", "Hello" }, out var shortBroadcastAlias));

            Assert.NotNull(operationsRoot);
            Assert.NotNull(runAlias);
            Assert.NotNull(tasksAlias);
            Assert.NotNull(broadcastAlias);
            Assert.NotNull(shortBroadcastAlias);
            Assert.Equal("ops", operationsRoot.CanonicalPath);
            Assert.True(operationsRoot.IsHelpGroup);
            Assert.Equal("ecoshop.admin.manage", runAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", tasksAlias.Permission);
            Assert.Equal("ecoshop.admin.manage", broadcastAlias.Permission);
            Assert.Same(runAlias.Handler, GetHandler(router, "ops", "run", "save"));
            Assert.Same(tasksAlias.Handler, GetHandler(router, "ops", "tasks"));
            Assert.Same(broadcastAlias.Handler, shortBroadcastAlias.Handler);
            Assert.Same(broadcastAlias.Handler, GetHandler(router, "ops", "bc", "255,255,255", "Hello"));
        }

        [Fact]
        public void RegisterCommandRoutes_UsesHelpFallbackForRootAndUnknownActions()
        {
            var router = new ScCommandRouter();
            OperationCommands.RegisterCommandRoutes(router);

            Assert.True(router.TryResolve(new[] { "ops" }, out var root));
            Assert.True(router.TryResolve(new[] { "ops", "unknown" }, out var unknown));

            Assert.NotNull(root);
            Assert.NotNull(unknown);
            Assert.Equal("ops", root.Path);
            Assert.Equal("ops", unknown.Path);
            Assert.Equal("ecoshop.admin.manage", root.Permission);
            Assert.Same(root.Handler, unknown.Handler);
            Assert.Equal(new[] { "unknown" }, unknown.Arguments);
        }

        [Theory]
        [InlineData("save; who;  motd", "save|who|motd")]
        [InlineData("save;; ;who;", "save|who")]
        [InlineData("/save", "/save")]
        [InlineData("", "")]
        [InlineData(" ; ; ", "")]
        public void ParseCommands_TrimsSegmentsAndSkipsEmptyCommands(
            string input,
            string expected)
        {
            IReadOnlyList<string> commands = OperationCommands.ParseCommands(
                string.IsNullOrEmpty(input) ? Array.Empty<string>() : new[] { input });
            string[] expectedCommands = string.IsNullOrEmpty(expected)
                ? Array.Empty<string>()
                : expected.Split('|');

            Assert.Equal(expectedCommands, commands);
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
