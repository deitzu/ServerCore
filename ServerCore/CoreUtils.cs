using System.Text.RegularExpressions;

namespace ServerCore
{
    public static class CoreUtils
    {
        private static readonly Regex ColorTagRegex = new Regex(@"\[c\/[0-9a-fA-F]{6}:(.*?)\]", RegexOptions.Compiled);

        public static string CleanColorTags(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return ColorTagRegex.Replace(input, "$1");
        }
    }
}
