using Xunit;
using ServerCore.Economy;
using System.Collections.Generic;

namespace ServerCore.Tests
{
    public class ConfigTests
    {
        [Fact]
        public void EcoConfig_ShouldHaveScheduledTasksProperty()
        {
            var config = new EcoConfig();
            Assert.NotNull(config.ScheduledTasks);
            Assert.IsType<List<ScheduledTask>>(config.ScheduledTasks);
        }

        [Fact]
        public void ScheduledTask_ShouldHaveRequiredProperties()
        {
            var task = new ScheduledTask
            {
                Command = "test",
                Interval = "1m",
                Enabled = true
            };

            Assert.Equal("test", task.Command);
            Assert.Equal("1m", task.Interval);
            Assert.True(task.Enabled);
        }
    }
}
