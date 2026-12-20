using System.Globalization;
using System.Text;

namespace ServerCore.Discord
{
    internal enum DiscordOutputKind
    {
        Server,
        Info,
        Success,
        Error
    }

    internal sealed record DiscordOutputEntry(DiscordOutputKind Kind, string Text);

    internal static class DiscordOutputFormatter
    {
        private const int DiscordMessageLimit = 2000;
        private const string OpeningFence = "```diff\n";
        private const string ClosingFence = "\n```";
        private const string ContinuedMarker = "\n> -# continued";

        internal static IReadOnlyList<string> FormatCommandOutput(
            string username,
            string command,
            TimeSpan executionTime,
            IEnumerable<DiscordOutputEntry> output,
            string? inGameName = null)
        {
            string header = FormatHeader(username, inGameName, command, executionTime);
            int maxContentLength = DiscordMessageLimit - header.Length - ContinuedMarker.Length -
                                   2 - OpeningFence.Length - ClosingFence.Length;

            var lines = new List<string>();
            foreach (var entry in output)
            {
                string text = (entry.Text ?? string.Empty)
                    .Replace("```", "``\u200B`")
                    .Replace("\r\n", "\n")
                    .Replace('\r', '\n');

                string linePrefix = entry.Kind switch
                {
                    DiscordOutputKind.Success => "+ [OK] ",
                    DiscordOutputKind.Error => "- [ERROR] ",
                    DiscordOutputKind.Info => "[INFO] ",
                    DiscordOutputKind.Server => "[SERVER] ",
                    _ => string.Empty
                };

                foreach (string line in text.Split('\n'))
                {
                    if (line.Length == 0)
                    {
                        lines.Add(string.Empty);
                        continue;
                    }

                    lines.AddRange(SplitLine(linePrefix, line, maxContentLength));
                }
            }

            if (lines.Count == 0)
                lines.Add("[INFO] Command completed without output.");

            var chunks = new List<List<string>>();
            var currentChunk = new List<string>();
            int currentLength = 0;

            foreach (string line in lines)
            {
                int addedLength = line.Length + (currentChunk.Count > 0 ? 1 : 0);
                if (currentChunk.Count > 0 && currentLength + addedLength > maxContentLength)
                {
                    chunks.Add(currentChunk);
                    currentChunk = new List<string>();
                    currentLength = 0;
                    addedLength = line.Length;
                }

                currentChunk.Add(line);
                currentLength += addedLength;
            }

            if (currentChunk.Count > 0)
                chunks.Add(currentChunk);

            return chunks.Select((chunk, index) =>
            {
                string continuation = index == 0 ? string.Empty : ContinuedMarker;
                return header + continuation + "\n\n" + OpeningFence +
                       string.Join("\n", chunk) + ClosingFence;
            }).ToArray();
        }

        private static string FormatHeader(
            string username,
            string? inGameName,
            string command,
            TimeSpan executionTime)
        {
            string safeUsername = EscapeMarkdown(Truncate(NormalizeSingleLine(username), 64));
            string identity = string.IsNullOrWhiteSpace(inGameName)
                ? string.Empty
                : $" (in-game: `{Truncate(NormalizeSingleLine(inGameName).Replace("`", "ˋ"), 64)}`)";
            string safeCommand = Truncate(
                NormalizeSingleLine(command).Replace("`", "ˋ"),
                256);
            string elapsed = executionTime.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture);

            return $"> *{safeUsername}*{identity} executed: `{safeCommand}` · **{elapsed} ms**";
        }

        private static string NormalizeSingleLine(string value) =>
            (value ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();

        private static string EscapeMarkdown(string value)
        {
            var builder = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                if (character is '\\' or '*' or '_' or '~' or '|' or '>' or '[' or ']')
                    builder.Append('\\');

                builder.Append(character);
            }

            return builder.ToString();
        }

        private static string Truncate(string value, int maxLength)
        {
            if (value.Length <= maxLength)
                return value;

            return value[..(maxLength - 1)] + "…";
        }

        private static IEnumerable<string> SplitLine(string prefix, string line, int maxLength)
        {
            int contentLength = maxLength - prefix.Length;
            for (int offset = 0; offset < line.Length; offset += contentLength)
                yield return prefix + line.Substring(offset, Math.Min(contentLength, line.Length - offset));
        }
    }
}
