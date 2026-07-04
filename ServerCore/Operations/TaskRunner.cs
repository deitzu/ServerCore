using System;
using System.Timers;
using TShockAPI;
using ServerCore.Economy;

namespace ServerCore.Operations
{
    public static class TaskRunner
    {
        private static System.Timers.Timer? _timer;

        public static void Initialize()
        {
            _timer = new System.Timers.Timer(1000); // Check every second for better precision
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
            _timer.Enabled = true;
        }

        private static void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            var now = DateTime.UtcNow;
            foreach (var task in EcoShopModule.Config.ScheduledTasks)
            {
                if (!task.Enabled || string.IsNullOrEmpty(task.Name)) continue;

                string taskId = task.Name;
                DateTime lastRun = EcoShopModule.DB.GetLastRunTime(taskId);
                TimeSpan interval = TimeUtils.ParseInterval(task.Interval);

                if (now >= lastRun.Add(interval))
                {
                    ServerCore.NextTick(() => {
                        TShockAPI.Commands.HandleCommand(TSPlayer.Server, "/" + task.Command);
                        EcoShopModule.DB.UpdateLastRunTime(taskId, DateTime.UtcNow);
                    });
                }
            }
        }
    }
}
