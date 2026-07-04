# Design Specification: Operations & Automation Module

## Overview
Implement an automation and advanced execution system for **ServerCore** to allow sequential command execution, persistent scheduled tasks, and professional raw broadcasting.

## Objectives
1.  Enable sequential execution of multiple commands via a single input.
2.  Provide a persistent scheduling system for periodic administrative tasks with human-readable time formats.
3.  Add a raw broadcast system for clean server-wide announcements without identifying tags.

## Components

### 1. Automation Module (`ServerCore.Operations`)
- **`ScheduledTask` Class**: Model for config entries containing `Command`, `Interval` (string), and `Enabled` status.
- **`TaskRunner`**: Background timer service that parses intervals and executes commands on the main thread.
- **Persistence Layer**: New database table `Scheduled_Tasks` to track `TaskHash` and `LastRunTime`.

### 2. Execution Logic
- **`MultiRun` Command**:
  - Delimiter: `;`
  - Threading: Commands are queued using `ServerCore.NextTick` to ensure safe sequential execution.
- **`Send` Command**:
  - Input: `<r,g,b> <message>`
  - Output: `TShock.Utils.Broadcast` using direct `Color` object and clean message.

### 3. Configuration Update (`EcoConfig`)
- New property `List<ScheduledTask> ScheduledTasks`.
- Default tasks:
  - `/save` every `1h`.
  - Placeholder broadcast every `24h`.

## Technical Details

### Interval Parsing
- Logic will parse strings ending in `s`, `m`, `h`, or `d` into `TimeSpan` objects.
- Example: `"1d"` -> `TimeSpan.FromDays(1)`.

### Database Schema
- Table: `Scheduled_Tasks`
- Columns:
  - `TaskID` (Primary Key, unique hash of command + interval)
  - `LastRunTime` (ISO 8601 string)

## Verification
- Test `/sc run /heal; /bal` for sequential execution.
- Test `/send 255,0,0 Test` for raw red broadcast.
- Verify scheduled tasks persist across server restarts by checking the database `LastRunTime`.
- Ensure `AutoUpdate` and `ScheduledTasks` do not conflict in the background.

## Security
- All new commands require the `ecoshop.admin.manage` permission (or module-specific admin permissions if requested later).
