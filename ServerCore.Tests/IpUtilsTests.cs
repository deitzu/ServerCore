using ServerCore.Moderation;
using Xunit;

namespace ServerCore.Tests
{
    public class IpUtilsTests
    {
        [Fact]
        public void ParseKnownIps_ParsesTShockJsonArray()
        {
            const string knownIps = "[\"192.0.2.1\", \"2001:db8::1\"]";

            string[] result = IpUtils.ParseKnownIps(knownIps);

            Assert.Equal(new[] { "192.0.2.1", "2001:db8::1" }, result);
        }

        [Fact]
        public void Contains_UsesExactAddressMatching()
        {
            const string knownIps = "[\"192.0.2.10\"]";

            Assert.True(IpUtils.Contains(knownIps, "192.0.2.10"));
            Assert.False(IpUtils.Contains(knownIps, "192.0.2.1"));
        }

        [Fact]
        public void ParseKnownIps_SupportsLegacyCommaSeparatedValues()
        {
            string[] result = IpUtils.ParseKnownIps("192.0.2.1, 192.0.2.2");

            Assert.Equal(new[] { "192.0.2.1", "192.0.2.2" }, result);
        }

        [Fact]
        public void ParseKnownIps_ReturnsEmptyForInvalidJson()
        {
            Assert.Empty(IpUtils.ParseKnownIps("[not-json"));
        }
    }
}
