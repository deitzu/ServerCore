using System;
using System.Timers;
using System.Threading.Tasks;
using TShockAPI;
using ServerCore.Economy;

namespace ServerCore.Operations
{
    public static class TaskRunner
    {
        private static System.Timers.Timer? _timer;

        public static void Initialize()
        {
            _timer = new System.Timers.Timer(5000); // Check every 5 seconds instead of 1 to reduce DB load
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
            _timer.Enabled = true;
        }

        private static void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            // Execute in background to never block the timer thread
            Task.Run(() =>
            {
                try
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
                            });
                            // Update last run time in DB
                            EcoShopModule.DB.UpdateLastRunTime(taskId, DateTime.UtcNow);
                        }
                    }
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (TaskRunner): {ex.Message}");
                }
            });
        }
    }
}
