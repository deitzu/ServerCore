using ServerCore.Discord;

namespace ServerCore.Tests
{
    public class DiscordOutputFormatterTests
    {
        [Fact]
        public void FormatCommandOutput_UsesMetadataAndDiffPrefixes()
        {
            var output = new[]
            {
                new DiscordOutputEntry(DiscordOutputKind.Info, "Online players: 2"),
                new DiscordOutputEntry(DiscordOutputKind.Success, "Account linked."),
                new DiscordOutputEntry(DiscordOutputKind.Error, "Permission denied."),
                new DiscordOutputEntry(DiscordOutputKind.Server, "Server announcement.")
            };

            string result = Assert.Single(DiscordOutputFormatter.FormatCommandOutput(
                "Davidf",
                "/who",
                TimeSpan.FromMilliseconds(12),
                output,
                "deitzu"));

            Assert.StartsWith("> *Davidf* (in-game: `deitzu`) executed: `/who` · **12 ms**\n\n```diff\n", result);
            Assert.Contains("[INFO] Online players: 2", result);
            Assert.Contains("+ [OK] Account linked.", result);
            Assert.Contains("- [ERROR] Permission denied.", result);
            Assert.Contains("[SERVER] Server announcement.", result);
            Assert.EndsWith("\n```", result);
        }

        [Fact]
        public void FormatCommandOutput_PrefixesEachLineOfMultilineOutput()
        {
            var output = new[]
            {
                new DiscordOutputEntry(DiscordOutputKind.Success, "first\nsecond")
            };

            string result = Assert.Single(DiscordOutputFormatter.FormatCommandOutput(
                "Davidf", "/example", TimeSpan.Zero, output));

            Assert.Contains("+ [OK] first\n+ [OK] second", result);
        }

        [Fact]
        public void FormatCommandOutput_ReportsWhenCommandProducesNoOutput()
        {
            string result = Assert.Single(DiscordOutputFormatter.FormatCommandOutput(
                "Davidf", "/quiet", TimeSpan.Zero, Array.Empty<DiscordOutputEntry>()));

            Assert.Contains("[INFO] Command completed without output.", result);
        }

        [Fact]
        public void FormatCommandOutput_SplitsLongOutputWithinDiscordLimit()
        {
            var output = new[]
            {
                new DiscordOutputEntry(DiscordOutputKind.Info, new string('x', 5000))
            };

            IReadOnlyList<string> messages = DiscordOutputFormatter.FormatCommandOutput(
                "Davidf", "/long", TimeSpan.FromMilliseconds(1), output);

            Assert.True(messages.Count > 1);
            Assert.All(messages, message =>
            {
                Assert.True(message.Length <= 2000);
                Assert.Contains("```diff\n", message);
                Assert.EndsWith("\n```", message);
            });
            Assert.Contains("> -# continued", messages[1]);
        }

        [Fact]
        public void FormatCommandOutput_PreventsOutputFromClosingTheCodeFence()
        {
            var output = new[]
            {
                new DiscordOutputEntry(DiscordOutputKind.Info, "before\n```\nafter")
            };

            string result = Assert.Single(DiscordOutputFormatter.FormatCommandOutput(
                "Davidf", "/example", TimeSpan.Zero, output));

            Assert.Contains("``\u200B`", result);
            Assert.Equal(2, result.Split("```").Length - 1);
        }

        [Fact]
        public void FormatCommandOutput_EscapesMarkdownInUsernameAndCommand()
        {
            string result = Assert.Single(DiscordOutputFormatter.FormatCommandOutput(
                "A*B", "/say `hello`", TimeSpan.Zero, Array.Empty<DiscordOutputEntry>(), "de`itzu"));

            Assert.Contains("*A\\*B*", result);
            Assert.Contains("(in-game: `deˋitzu`)", result);
            Assert.Contains("`/say ˋhelloˋ`", result);
        }
    }
}
