using ServerCore;

namespace ServerCore.Tests
{
    public class ScChatTests
    {
        [Fact]
        public void Color_FormatsTerrariaRgbTag()
        {
            Assert.Equal("[c/55CCFF:ServerCore]", ScChat.Color("55ccff", "ServerCore"));
        }

        [Fact]
        public void Header_UsesBrandAndHeadingColors()
        {
            Assert.Equal(
                "[c/55CCFF:ServerCore] [c/AAAAAA:»] [c/86D9FF:Discord Status]",
                ScChat.Header("Discord Status"));
        }

        [Fact]
        public void Field_SeparatesLabelAndValue()
        {
            Assert.Equal(
                "[c/AAAAAA:Latency:] [c/FFFFFF:258 ms]",
                ScChat.Field("Latency", "258 ms"));
        }

        [Fact]
        public void Command_SeparatesSyntaxFromDescription()
        {
            Assert.Equal(
                "  [c/86D9FF:/sc help] [c/AAAAAA:—] [c/FFFFFF:Show command list.]",
                ScChat.Command("/sc help", "Show command list."));
        }

        [Fact]
        public void StatusField_UsesRequestedSemanticColor()
        {
            Assert.Equal(
                "[c/AAAAAA:Ready:] [c/55DD88:yes]",
                ScChat.StatusField("Ready", "yes", ScChat.SuccessColor));
        }

        [Theory]
        [InlineData("")]
        [InlineData("FFF")]
        [InlineData("GGGGGG")]
        [InlineData("1234567")]
        public void Color_RejectsInvalidRgbValues(string color)
        {
            Assert.Throws<ArgumentException>(() => ScChat.Color(color, "text"));
        }
    }
}
