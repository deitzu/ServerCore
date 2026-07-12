# Design Specification: Security & Moderation Module

## Overview
Implement an advanced moderation and security suite for **ServerCore** that includes automated alt-account detection, enhanced ban management utilities, and a category-based Discord auditing system.

## Objectives
1.  Automatically detect and alert staff about players sharing IPs or UUIDs.
2.  Provide advanced ban searching and management (purge, offline ban).
3.  Implement a multi-channel Discord logging system for focused server auditing.

## Components

### 1. Moderation Module (`ServerCore.Moderation`)
- **Alt-Detection Engine**: Hooks into `ServerApi.Hooks.NetGreetPlayer` to scan for IP/UUID matches in the TShock user database.
- **Commands**:
    - `/uuidmatch <player>`: Searches for other accounts sharing the target's UUID.
    - `/ipmatch <player>`: Searches for other accounts sharing the target's IP.
    - `/bansearch <query>`: Comprehensive search of TShock's ban database by name, IP, or UUID.
    - `/offban <account> <reason> [time]`: Apply a ban to an offline TShock account.
    - `/banpurge <days>`: Bulk delete bans older than X days.

### 2. Unified Logging Service (`ServerCore.LogService`)
- **Logic**: Centralized service that routes events to specified Discord channels based on categories.
- **Categories**:
    - `Moderation`: Bans, kicks, mutes.
    - `Security`: Alt-account detections, login alerts.
    - `Economy`: Rank purchases, high-value `/pay` transactions.
    - `System`: Configuration changes, plugin updates, bot status.

### 3. Configuration Update (`EcoConfig`)
- New section `DiscordLogging`:
    - `Enabled`: bool
    - `ModerationChannelId`: ulong
    - `SecurityChannelId`: ulong
    - `EconomyChannelId`: ulong
    - `SystemChannelId`: ulong

## Technical Details

### Alt-Detection
- On player join:
    - Query `Users` table for `UUID` matches excluding current ID.
    - Query `Users` table for `IP` matches.
    - Alert online staff with `ecoshop.admin.manage` permission.

### Ban Management
- Uses `TShock.Bans` API for searching and deleting.
- Uses `TShock.UserAccounts` to locate account IDs for offline banning.

## Verification
- Test joining with an account that shares a UUID/IP and verify alerts trigger.
- Test `/bansearch` with partial names and full IPs.
- Verify Discord logs are routed to the correct channels based on the category.
- Ensure `/offban` correctly updates the TShock ban database.

## Security
- All new commands require the `ecoshop.admin.manage` permission.
- UUIDs and IPs are sanitized and only shown to administrators.
