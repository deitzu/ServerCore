using ServerCore.Discord;

namespace ServerCore.Tests
{
    public class DiscordStatusTests
    {
        [Fact]
        public void GetStatusLines_ReportsClientNotInitializedBeforeStartup()
        {
            string[] lines = DiscordModule.GetStatusLines();

            Assert.Contains("Discord gateway: Not initialized.", lines);
            Assert.Contains(lines, line => line.StartsWith("Gateway latency:", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("Last Discord command:", StringComparison.Ordinal));
        }
    }
}
