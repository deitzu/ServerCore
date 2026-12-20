using System;
using System.Globalization;

namespace ServerCore.Operations
{
    public static class TimeUtils
    {
        public static TimeSpan ParseInterval(string input)
        {
            return TryParseInterval(input, out TimeSpan interval)
                ? interval
                : TimeSpan.Zero;
        }

        public static bool TryParseInterval(string? input, out TimeSpan interval)
        {
            interval = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(input) || input.Length < 2)
            {
                return false;
            }

            char unit = char.ToLowerInvariant(input[^1]);
            string number = input[..^1].Trim();

            if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                || !double.IsFinite(value)
                || value <= 0)
            {
                return false;
            }

            try
            {
                interval = unit switch
                {
                    's' => TimeSpan.FromSeconds(value),
                    'm' => TimeSpan.FromMinutes(value),
                    'h' => TimeSpan.FromHours(value),
                    'd' => TimeSpan.FromDays(value),
                    _ => TimeSpan.Zero
                };

                return interval > TimeSpan.Zero;
            }
            catch (OverflowException)
            {
                interval = TimeSpan.Zero;
                return false;
            }
            catch (ArgumentException)
            {
                interval = TimeSpan.Zero;
                return false;
            }
        }
    }
}
