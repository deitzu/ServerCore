using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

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

            string[] ips;
            string value = knownIps.Trim();

            if (value.StartsWith("[", StringComparison.Ordinal))
            {
                try
                {
                    ips = JsonConvert.DeserializeObject<List<string>>(value)?.ToArray()
                        ?? Array.Empty<string>();
                }
                catch (JsonException)
                {
                    return Array.Empty<string>();
                }
            }
            else
            {
                // Keep compatibility with older comma-separated config/database values.
                ips = value.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            return ips
                .Where(ip => !string.IsNullOrWhiteSpace(ip))
                .Select(ip => ip.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public static bool Contains(string? knownIps, string ip)
        {
            return ParseKnownIps(knownIps).Contains(ip, StringComparer.OrdinalIgnoreCase);
        }
    }
}
