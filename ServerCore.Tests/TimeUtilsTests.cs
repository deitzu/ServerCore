using ServerCore.Operations;
using Xunit;

namespace ServerCore.Tests
{
    public class TimeUtilsTests
    {
        [Theory]
        [InlineData("30s", 30)]
        [InlineData("10m", 600)]
        [InlineData("2h", 7200)]
        [InlineData("1d", 86400)]
        [InlineData("0.5h", 1800)]
        public void TryParseInterval_ParsesSupportedUnits(string input, int expectedSeconds)
        {
            bool parsed = TimeUtils.TryParseInterval(input, out TimeSpan interval);

            Assert.True(parsed);
            Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), interval);
        }

        [Theory]
        [InlineData("")]
        [InlineData("1")]
        [InlineData("0s")]
        [InlineData("-1m")]
        [InlineData("NaNh")]
        [InlineData("Infinityd")]
        [InlineData("1w")]
        [InlineData("999999999999999999999d")]
        public void TryParseInterval_RejectsInvalidValues(string input)
        {
            bool parsed = TimeUtils.TryParseInterval(input, out TimeSpan interval);

            Assert.False(parsed);
            Assert.Equal(TimeSpan.Zero, interval);
        }
    }
}
