# ServerCore

ServerCore is a TShock plugin for Terraria 1.4.5.x, targeting .NET 9. This plugin provides administrative utilities for economy, rank management, and permission lookups.

## Modules

### Economy
*   **Persistent Balances**: SQLite-based balance tracking.
*   **Rank Shop**: System for purchasing TShock groups, featuring live detection of group prefixes and suffixes.
*   **Management**: Admin tools for currency balance modification (`give`, `take`, `set`) and configuration reloading.
*   **Leaderboard**: `/lb` command for displaying top balances.

### EasyGroup & Permissions
*   **Group Management**: Manage group permissions using command names instead of permission nodes.
*   **Permission Lookup**: Find required permissions for commands or list all permissions accessible by a group.

## Command Reference

### General
*   `/servercore` (or `/sc`): Display this help menu.

### Economy & Shop
*   `/balance [player]`: View your balance or another player's.
*   `/pay <player> <amount>`: Transfer currency to another player.
*   `/lb [limit]`: Display the top wealth leaderboard.
*   `/shop`: List available ranks.
*   `/shop info <rank>`: View detailed rank information.
*   `/buyrank <rank>`: Purchase a rank and update your group assignment.

### Administration
*   `/eco <give|take|set|reload> <player> <amount>`: Manage server economy.
*   `/egroup <addcommand|delcommand|listcommand> <group> [cmd]`: Manage group permissions.
*   `/scupdate <url|--latest>`: Download and stage an update (use `--latest` for GitHub).

### Permissions
*   `/findperm <command>`: View required permissions for a specific command.
*   `/findperm permlist`: List all command-based permissions.

## Build & Installation
1.  Ensure [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Run `dotnet build -c Release` in the `ServerCore` directory.
3.  Copy `bin/Release/net9.0/ServerCore.dll` to your TShock `ServerPlugins/` folder.
4.  Restart the server.
