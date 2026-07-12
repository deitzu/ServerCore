# Security & Moderation Module Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement automated alt-account detection, advanced ban management, and a multi-channel Discord logging system.

**Architecture:** Add a centralized `LogService` for routing server events to Discord. Implement the `Moderation` module for real-time join checks and administrative commands.

**Tech Stack:** .NET 9, TShock 6.1.0, Discord.Net.

## Global Constraints

- Target Framework: net9.0
- TShock Version: 6.1.0
- Namespace: ServerCore.Moderation
- All new commands require `ecoshop.admin.manage` permission.
- UUIDs and IPs are sanitized and only shown to administrators.

---

### Task 1: Configuration Update

**Files:**
- Modify: `ServerCore/Economy/Config.cs`

**Interfaces:**
- Produces: `LoggingConfig` class, `EcoConfig.Logging` property.

- [ ] **Step 1: Update EcoConfig with Logging configuration**

```csharp
namespace ServerCore.Economy
{
    public class LoggingConfig
    {
        public bool Enabled { get; set; } = false;
        public ulong ModerationChannelId { get; set; } = 0;
        public ulong SecurityChannelId { get; set; } = 0;
        public ulong EconomyChannelId { get; set; } = 0;
        public ulong SystemChannelId { get; set; } = 0;
    }

    public class EcoConfig
    {
        // ... existing properties
        public LoggingConfig Logging { get; set; } = new LoggingConfig();
        // ...
    }
}
```

- [ ] **Step 2: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 3: Commit**

```bash
git add ServerCore/Economy/Config.cs
git commit -m "feat: add Discord logging configuration models"
```

---

### Task 2: Unified Logging Service

**Files:**
- Create: `ServerCore/Logging/LogService.cs`

**Interfaces:**
- Produces: `LogService.Log(LogCategory category, string message)`, `LogCategory` enum.

- [ ] **Step 1: Implement LogService**

```csharp
using Discord;
using TShockAPI;
using ServerCore.Economy;
using ServerCore.Discord;

namespace ServerCore.Logging
{
    public enum LogCategory { Moderation, Security, Economy, System }

    public static class LogService
    {
        public static void Log(LogCategory category, string message)
        {
            if (!EcoShopModule.Config.Logging.Enabled) return;

            ulong channelId = category switch
            {
                LogCategory.Moderation => EcoShopModule.Config.Logging.ModerationChannelId,
                LogCategory.Security => EcoShopModule.Config.Logging.SecurityChannelId,
                LogCategory.Economy => EcoShopModule.Config.Logging.EconomyChannelId,
                LogCategory.System => EcoShopModule.Config.Logging.SystemChannelId,
                _ => 0
            };

            if (channelId == 0) return;

            // Use the bot to send the message
            Task.Run(async () => {
                try {
                    var bot = DiscordModule.GetClient(); // Need to expose client in DiscordModule
                    if (bot != null && bot.ConnectionState == ConnectionState.Connected)
                    {
                        var channel = await bot.GetChannelAsync(channelId) as IMessageChannel;
                        await channel?.SendMessageAsync($"**[{category}]** {message}");
                    }
                } catch { /* Ignore logging failures */ }
            });
        }
    }
}
```

- [ ] **Step 2: Expose Discord Client in DiscordModule.cs**

```csharp
// Inside DiscordModule.cs
public static DiscordSocketClient? GetClient() => _client;
```

- [ ] **Step 3: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 4: Commit**

```bash
git add ServerCore/Logging/LogService.cs ServerCore/Discord/DiscordModule.cs
git commit -m "feat: implement unified Discord logging service"
```

---

### Task 3: Alt-Detection Engine

**Files:**
- Create: `ServerCore/Moderation/AltDetection.cs`
- Modify: `ServerCore/ServerCore.cs`

**Interfaces:**
- Produces: `AltDetection.OnJoin(JoinEventArgs args)`.

- [ ] **Step 1: Implement AltDetection logic**

```csharp
using TShockAPI;
using ServerCore.Logging;

namespace ServerCore.Moderation
{
    public static class AltDetection
    {
        public static void OnJoin(TSPlayer player)
        {
            if (player == null || player.Account == null) return;

            // Check for UUID matches
            var uuidMatches = TShock.UserAccounts.GetUserAccounts().Where(a => 
                a.UUID == player.Account.UUID && a.ID != player.Account.ID).ToList();

            if (uuidMatches.Count > 0)
            {
                string names = string.Join(", ", uuidMatches.Select(a => a.Name));
                string alert = $"Player {player.Name} matches UUID with: {names}";
                TShock.Utils.Broadcast(alert, 255, 100, 0); // Orange alert for staff
                LogService.Log(LogCategory.Security, alert);
            }

            // Check for IP matches
            var ipMatches = TShock.UserAccounts.GetUserAccounts().Where(a => 
                a.LastKnownIP == player.IP && a.ID != player.Account.ID).ToList();

            if (ipMatches.Count > 0)
            {
                string names = string.Join(", ", ipMatches.Select(a => a.Name));
                string alert = $"Player {player.Name} matches IP with: {names}";
                TShock.Log.ConsoleInfo($"ServerCore: {alert}");
                LogService.Log(LogCategory.Security, alert);
            }
        }
    }
}
```

- [ ] **Step 2: Hook into PostLogin in ServerCore.cs**

```csharp
// Inside ServerCore.Initialize
ServerApi.Hooks.NetGreetPlayer.Register(this, (args) => AltDetection.OnJoin(TShock.Players[args.Who]));
```

- [ ] **Step 3: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 4: Commit**

```bash
git add ServerCore/Moderation/AltDetection.cs ServerCore/ServerCore.cs
git commit -m "feat: implement automated alt-detection and join alerts"
```

---

### Task 4: Advanced Ban Commands

**Files:**
- Create: `ServerCore/Moderation/BanCommands.cs`

**Interfaces:**
- Produces: `BanCommands.BanSearch`, `BanCommands.OffBan`, `BanCommands.BanPurge`.

- [ ] **Step 1: Implement BanSearch logic**

```csharp
// Search bans by IP, Name, or UUID and show detailed info
```

- [ ] **Step 2: Implement OffBan logic**

```csharp
// Find offline AccountID and insert into TShock.Bans table
```

- [ ] **Step 3: Implement BanPurge logic**

```csharp
// TShock.Bans.RemoveBans(DateTime.UtcNow.AddDays(-days))
```

- [ ] **Step 4: Run build to verify**

Run: `dotnet build ServerCore/ServerCore.csproj`
Expected: SUCCESS

- [ ] **Step 5: Commit**

```bash
git add ServerCore/Moderation/BanCommands.cs
git commit -m "feat: implement advanced ban management commands"
```

---

### Task 5: Integration & Documentation

**Files:**
- Modify: `ServerCore/ServerCore.cs`
- Modify: `ServerCore/HelpModule.cs`
- Modify: `README.md`

- [ ] **Step 1: Register Moderation Commands**

```csharp
// Register /bansearch, /offban, /banpurge, /uuidmatch, /ipmatch
```

- [ ] **Step 2: Update Help Menus and README**

- [ ] **Step 3: Final Build & Deploy**

- [ ] **Step 4: Commit**

```bash
git add .
git commit -m "feat: finalize security & moderation module integration"
```
