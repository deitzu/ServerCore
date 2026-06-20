# ServerCore TShock Plugin

A consolidated, professional-grade TShock 6 plugin for Terraria 1.4.5.x, targeting .NET 9.

ServerCore streamlines server administration by merging three key modules into one efficient, high-performance plugin:

1.  **Economy**: Full currency system, shopping for ranks, leaderboards, and trading.
2.  **EasyGroup**: Simplified group permission management using command names.
3.  **Permissions**: Advanced permission search and listing utilities.

## Features

### Economy & Shop
*   **Persistent Balances**: SQLite-based balance tracking.
*   **Rank Shop**: Configurable shop for purchasing TShock groups, supporting live detection of group prefixes/suffixes.
*   **Admin Tools**: Currency management (`give`, `take`, `set`) and config reloading.
*   **Leaderboard**: `/lb` command for top balances.

### EasyGroup & Permissions
*   **Simplified Management**: Manage permissions by command name instead of raw nodes (`/egroup addcommand <group> <cmd>`).
*   **Permission Lookup**: Find which commands require specific permissions or list all commands accessible by a group.

## Command Reference

### General
*   `/servercore` (or `/sc`): Display this help menu.

### Economy & Shop
*   `/balance [player]`: Check your balance or another player's.
*   `/pay <player> <amount>`: Transfer currency.
*   `/lb [limit]`: View the top wealth leaderboard.
*   `/shop`: List available ranks.
*   `/shop info <rank>`: View rank details and accessible commands.
*   `/buyrank <rank>`: Purchase a rank.

### Administration (Admin Only)
*   `/eco <give|take|set|reload> <player> <amount>`: Manage economy.
*   `/egroup <addcommand|delcommand|listcommand> <group> [cmd]`: Manage group permissions easily.

### Permissions
*   `/findperm <command>`: Lookup required permission for a command.
*   `/findperm permlist`: Comprehensive list of all command-based permissions.

## Build & Installation
1.  Ensure [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Run `dotnet build -c Release` in the `ServerCore` directory.
3.  Copy `bin/Release/net9.0/ServerCore.dll` to your TShock `ServerPlugins/` folder.
4.  Restart the server.
