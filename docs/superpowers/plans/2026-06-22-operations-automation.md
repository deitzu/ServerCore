# Operations & Automation Module Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement a multi-command runner, scheduled persistent tasks, and a raw broadcast command for ServerCore.

**Architecture:** A modular approach with a new `Operations` namespace. It uses a background timer for automation, SQLite for persistence, and `ServerCore.NextTick` for safe sequential command execution.

**Tech Stack:** .NET 9, TShock 6.1.0, SQLite.

## Global Constraints

- Target Framework: net9.0
- TShock Version: 6.1.0
- Namespace: ServerCore.Operations
- All admin commands require `ecoshop.admin.manage` permission.
- No blocking calls on the main game thread.

---

### Task 1: Configuration Update

**Files:**
- Modify: `ServerCore/Economy/Config.cs`

**Interfaces:**
- Produces: `ScheduledTask` class, `EcoConfig.ScheduledTasks` property.

- [ ] **Step 1: Update EcoConfig with ScheduledTask support**

```csharp
namespace ServerCore.Economy
{
    public class ScheduledTask
    {
        public string Command { get; set; } = "";
        public string Interval { get; set; } = "1h";
        public bool Enabled { get; set; } = true;
    }

    public class EcoConfig
    {
        // ... existing properties
        public List<ScheduledTask> ScheduledTasks { get; set; } = new List<ScheduledTask>();
        // ...
    }
}
```

- [ ] **Step 2: Add default tasks to EcoConfig.Read()**

```csharp
// Inside EcoConfig.Read() - when file doesn't exist
config.ScheduledTasks.Add(new ScheduledTask { Command = "save", Interval = "1h", Enabled = true });
config.ScheduledTasks.Add(new ScheduledTask { Command = "send 255,255,255 This is a scheduled broadcast.", Interval = "24h", Enabled = false });
```

- [ ] **Step 3: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 4: Commit**

```bash
git add ServerCore/Economy/Config.cs
git commit -m "feat: add ScheduledTask configuration models"
```

---

### Task 2: Database Persistence for Tasks

**Files:**
- Modify: `ServerCore/Economy/Database.cs`

**Interfaces:**
- Produces: `Scheduled_Tasks` table, `GetLastRunTime(string taskId)`, `UpdateLastRunTime(string taskId)`.

- [ ] **Step 1: Add table creation logic**

```csharp
// Inside Database constructor
sqlCreator.EnsureTableStructure(new SqlTable("Scheduled_Tasks",
    new SqlColumn("TaskID", MySqlDbType.Text) { Primary = true },
    new SqlColumn("LastRunTime", MySqlDbType.Text)));
```

- [ ] **Step 2: Implement persistence methods**

```csharp
public DateTime GetLastRunTime(string taskId)
{
    using (var reader = _db.QueryReader("SELECT LastRunTime FROM Scheduled_Tasks WHERE TaskID = @0", taskId))
    {
        if (reader.Read())
        {
            return DateTime.Parse(reader.Get<string>("LastRunTime"));
        }
    }
    return DateTime.MinValue;
}

public void UpdateLastRunTime(string taskId, DateTime time)
{
    _db.Query("INSERT OR REPLACE INTO Scheduled_Tasks (TaskID, LastRunTime) VALUES (@0, @1)", taskId, time.ToString("o"));
}
```

- [ ] **Step 3: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 4: Commit**

```bash
git add ServerCore/Economy/Database.cs
git commit -m "feat: add persistence for scheduled tasks"
```

---

### Task 3: Interval Parsing Utility

**Files:**
- Create: `ServerCore/Operations/TimeUtils.cs`

**Interfaces:**
- Produces: `TimeUtils.ParseInterval(string interval)` -> `TimeSpan`.

- [ ] **Step 1: Implement TimeUtils**

```csharp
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
```

- [ ] **Step 2: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 3: Commit**

```bash
git add ServerCore/Operations/TimeUtils.cs
git commit -m "feat: add time interval parsing utility"
```

---

### Task 4: Task Runner Service

**Files:**
- Create: `ServerCore/Operations/TaskRunner.cs`

**Interfaces:**
- Consumes: `EcoConfig.ScheduledTasks`, `Database`, `TimeUtils.ParseInterval`.
- Produces: `TaskRunner.Initialize()`, `TaskRunner.Stop()`.

- [ ] **Step 1: Implement TaskRunner logic**

```csharp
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
            _timer = new System.Timers.Timer(60000); // Check every minute
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
            _timer.Enabled = true;
        }

        private static void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            var now = DateTime.UtcNow;
            foreach (var task in EcoShopModule.Config.ScheduledTasks)
            {
                if (!task.Enabled) continue;

                string taskId = task.Command + task.Interval;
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
```

- [ ] **Step 2: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 3: Commit**

```bash
git add ServerCore/Operations/TaskRunner.cs
git commit -m "feat: implement background task runner service"
```

---

### Task 5: MultiRun Command Implementation

**Files:**
- Create: `ServerCore/Operations/OperationCommands.cs`

**Interfaces:**
- Produces: `OperationCommands.MultiRun`, `OperationCommands.Send`.

- [ ] **Step 1: Implement MultiRun logic**

```csharp
using TShockAPI;
using Terraria;

namespace ServerCore.Operations
{
    public static class OperationCommands
    {
        public static void MultiRun(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /sc run <cmd1; cmd2; ...>");
                return;
            }

            string input = string.Join(" ", args.Parameters);
            string[] commands = input.Split(';', StringSplitOptions.RemoveEmptyEntries);

            foreach (string cmd in commands)
            {
                string cleanCmd = cmd.Trim();
                if (!cleanCmd.StartsWith("/")) cleanCmd = "/" + cleanCmd;
                
                ServerCore.NextTick(() => {
                    TShockAPI.Commands.HandleCommand(args.Player, cleanCmd);
                });
            }
            args.Player.SendSuccessMessage($"Executed {commands.Length} commands.");
        }
        
        public static void Send(CommandArgs args)
        {
            if (args.Parameters.Count < 2)
            {
                args.Player.SendErrorMessage("Syntax: /send <r,g,b> <message>");
                return;
            }

            string[] colors = args.Parameters[0].Split(',');
            if (colors.Length != 3 || 
                !byte.TryParse(colors[0], out byte r) || 
                !byte.TryParse(colors[1], out byte g) || 
                !byte.TryParse(colors[2], out byte b))
            {
                args.Player.SendErrorMessage("Invalid color format. Use: 255,255,255");
                return;
            }

            string message = string.Join(" ", args.Parameters.Skip(1));
            TShock.Utils.Broadcast(message, r, g, b);
        }
    }
}
```

- [ ] **Step 2: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 3: Commit**

```bash
git add ServerCore/Operations/OperationCommands.cs
git commit -m "feat: implement multi-run and raw send commands"
```

---

### Task 6: Final Integration

**Files:**
- Modify: `ServerCore/HelpModule.cs`
- Modify: `ServerCore/ServerCore.cs`

- [ ] **Step 1: Register commands in HelpModule**

```csharp
// Inside ServerCoreHelp
args.Player.SendInfoMessage("Operations:");
args.Player.SendInfoMessage("  /sc run <cmd1; cmd2> - Run multiple commands.");
args.Player.SendInfoMessage("  /send <r,g,b> <msg> - Raw colored broadcast.");
```

- [ ] **Step 2: Initialize TaskRunner and register commands in ServerCore**

```csharp
// Inside ServerCore.Initialize
TaskRunner.Initialize();
TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.MultiRun, "run") { DoLog = false });
TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.Send, "send"));
```

- [ ] **Step 3: Final Build & Deploy**

Run: `dotnet build ServerCore/ServerCore.csproj -c Release`
Run: `cp ServerCore/bin/Release/net9.0/ServerCore.dll /home/daj31600/tshock_server/ServerPlugins/`

- [ ] **Step 4: Commit**

```bash
git add ServerCore/HelpModule.cs ServerCore/ServerCore.cs
git commit -m "feat: integrate operations module and finalize implementation"
```
