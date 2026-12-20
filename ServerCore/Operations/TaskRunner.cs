using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Timers;
using TShockAPI;
using ServerCore.Economy;

namespace ServerCore.Operations
{
    public static class TaskRunner
    {
        private static System.Timers.Timer? _timer;
        private static int _runQueued;
        private static volatile bool _disposed;
        private static readonly HashSet<string> _warnedInvalidIntervals = new(StringComparer.OrdinalIgnoreCase);

        public static void Initialize()
        {
            Dispose();
            _disposed = false;
            Interlocked.Exchange(ref _runQueued, 0);
            _warnedInvalidIntervals.Clear();

            _timer = new System.Timers.Timer(5000);
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
            _timer.Enabled = true;
        }

        public static void Dispose()
        {
            _disposed = true;
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
        }

        private static void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            if (_disposed || Interlocked.Exchange(ref _runQueued, 1) != 0)
            {
                return;
            }

            ServerCore.NextTick(() =>
            {
                try
                {
                    if (!_disposed)
                    {
                        RunDueTasks();
                    }
                }
                finally
                {
                    Interlocked.Exchange(ref _runQueued, 0);
                }
            });
        }

        private static void RunDueTasks()
        {
            var tasks = EcoShopModule.Config.ScheduledTasks;
            if (tasks == null || tasks.Count == 0)
            {
                return;
            }

            DateTime now = DateTime.UtcNow;
            foreach (var task in tasks.Where(task => task != null && task.Enabled && !string.IsNullOrWhiteSpace(task.Name)))
            {
                if (!TimeUtils.TryParseInterval(task.Interval, out TimeSpan interval))
                {
                    string warningKey = $"{task.Name}:{task.Interval}";
                    if (_warnedInvalidIntervals.Add(warningKey))
                    {
                        TShock.Log.Warn($"ServerCore (TaskRunner): Skipping task '{task.Name}' because its interval '{task.Interval}' is invalid.");
                    }
                    continue;
                }

                try
                {
                    DateTime lastRun = EcoShopModule.DB.GetLastRunTime(task.Name);
                    if (now - lastRun < interval)
                    {
                        continue;
                    }

                    string command = task.Command?.Trim() ?? string.Empty;
                    if (command.StartsWith("/", StringComparison.Ordinal))
                    {
                        command = command[1..];
                    }

                    if (string.IsNullOrWhiteSpace(command))
                    {
                        TShock.Log.Warn($"ServerCore (TaskRunner): Skipping task '{task.Name}' because its command is empty.");
                        continue;
                    }

                    TShockAPI.Commands.HandleCommand(TSPlayer.Server, "/" + command);
                    EcoShopModule.DB.UpdateLastRunTime(task.Name, now);
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (TaskRunner): Task '{task.Name}' failed: {ex}");
                }
            }
        }
    }
}
