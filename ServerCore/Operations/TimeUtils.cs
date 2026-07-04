using System;

namespace ServerCore.Operations
{
    public static class TimeUtils
    {
        public static TimeSpan ParseInterval(string input)
        {
            if (string.IsNullOrEmpty(input)) return TimeSpan.Zero;
            char unit = input[input.Length - 1];
            if (!double.TryParse(input.Substring(0, input.Length - 1), out double value)) return TimeSpan.Zero;

            return unit switch
            {
                's' => TimeSpan.FromSeconds(value),
                'm' => TimeSpan.FromMinutes(value),
                'h' => TimeSpan.FromHours(value),
                'd' => TimeSpan.FromDays(value),
                _ => TimeSpan.Zero
            };
        }
    }
}
