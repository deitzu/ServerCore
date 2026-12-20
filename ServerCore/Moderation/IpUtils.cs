using System;
using System.Linq;

namespace ServerCore.Moderation
{
    internal static class IpUtils
    {
        public static string[] ParseKnownIps(string? knownIps)
        {
            if (string.IsNullOrWhiteSpace(knownIps))
            {
                return Array.Empty<string>();
            }

            return knownIps.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        public static bool Contains(string? knownIps, string ip)
        {
            return ParseKnownIps(knownIps).Contains(ip, StringComparer.OrdinalIgnoreCase);
        }
    }
}
