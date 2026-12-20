using TShockAPI;

namespace ServerCore
{
    internal static class ScChat
    {
        internal const string BrandColor = "55CCFF";
        internal const string HeadingColor = "86D9FF";
        internal const string SecondaryColor = "AAAAAA";
        internal const string ValueColor = "FFFFFF";
        internal const string SuccessColor = "55DD88";
        internal const string ErrorColor = "FF5555";
        internal const string WarningColor = "FFD166";

        internal static string Color(string color, string text)
        {
            if (string.IsNullOrWhiteSpace(color) ||
                color.Length != 6 ||
                !color.All(Uri.IsHexDigit))
            {
                throw new ArgumentException("Color must be a six-character hexadecimal RGB value.", nameof(color));
            }

            return $"[c/{color.ToUpperInvariant()}:{text}]";
        }

        internal static string Header(string title) =>
            $"{Color(BrandColor, "ServerCore")} {Color(SecondaryColor, "»")} {Color(HeadingColor, title)}";

        internal static string Section(string title) =>
            Color(HeadingColor, title);

        internal static string Field(string label, string value) =>
            $"{Color(SecondaryColor, $"{label}:")} {Color(ValueColor, value)}";

        internal static string Command(string syntax, string description) =>
            $"  {Color(HeadingColor, syntax)} {Color(SecondaryColor, "—")} {Color(ValueColor, description)}";

        internal static string StatusField(string label, string value, string statusColor) =>
            $"{Color(SecondaryColor, $"{label}:")} {Color(statusColor, value)}";

        internal static string Success(string message) =>
            $"{Color(BrandColor, "ServerCore")} {Color(SuccessColor, message)}";

        internal static string Error(string message) =>
            $"{Color(BrandColor, "ServerCore")} {Color(ErrorColor, message)}";

        internal static string Warning(string message) =>
            $"{Color(BrandColor, "ServerCore")} {Color(WarningColor, message)}";

        internal static void SendHeader(TSPlayer player, string title) =>
            player.SendInfoMessage(Header(title));

        internal static void SendSuccess(TSPlayer player, string message) =>
            player.SendSuccessMessage(Success(message));

        internal static void SendError(TSPlayer player, string message) =>
            player.SendErrorMessage(Error(message));

        internal static void SendWarning(TSPlayer player, string message) =>
            player.SendInfoMessage(Warning(message));
    }
}
