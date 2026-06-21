# ServerCore

ServerCore is a TShock plugin for Terraria 1.4.5.x, targeting .NET 9. This plugin provides administrative utilities for economy, rank management, and permission lookups.

## Modules

### Economy
*   **Persistent Balances**: SQLite-based balance tracking.
*   **Rank Shop**: System for purchasing TShock groups with live prefix/suffix detection.
*   **Management**: Admin tools for balance modification and in-game shop editing.
*   **Leaderboard**: `/lb` command for displaying top balances.

### EasyGroup & Permissions
*   **Group Management**: Manage group permissions using command names instead of raw nodes.
*   **Permission Lookup**: Find required permissions for commands or list all permissions accessible by a group.

## Command Reference

### General
*   `/servercore` (or `/sc`): Display the main help menu.

### Economy & Shop
*   `/balance [player]`: View your balance or another player's.
*   `/pay <player> <amount>`: Transfer currency.
*   `/lb [limit]`: Display the top wealth leaderboard.
*   `/shop`: List available ranks.
*   `/shop info <rank>`: View detailed rank info and accessible commands.
*   `/buyrank <rank>`: Purchase a rank.

### Administration
*   `/eco <give|take|set|reload> <player> <amount>`: Manage server economy.
*   `/egroup <addcommand|delcommand|listcommand> <group> [cmd]`: Manage group permissions.
*   `/shop <add|del|setprice|setname|setgroup|list|clear>`: In-game shop editor.
*   `/scupdate <url|--latest>`: Download and stage an update.
*   `/sc autoupdate <on|off>`: Toggle background automatic updates.
*   `/settoken <token>`: Securely encrypt and store your GitHub token.

## Update System

### Automated Background Updates
ServerCore can periodically check for new build artifacts on GitHub. If a new version is detected and `autoupdate` is enabled, the plugin will stage the update for the next server restart.

1.  **Configure Token**: Run `/settoken <your_github_token>` to allow access to your repository artifacts.
2.  **Enable Feature**: Run `/sc autoupdate on`.
3.  **Operation**: The plugin checks for updates every 30 minutes. When a new version is found, it is downloaded to the staging area.
4.  **Application**: Staged updates are applied automatically during the next server startup.

### Manual Updates
Run `/scupdate --latest` to manually trigger an update check and download the most recent GitHub build artifact.

## Build & Installation
1.  Ensure [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Run `dotnet build -c Release` in the `ServerCore` directory.
3.  Copy `bin/Release/net9.0/ServerCore.dll` to your TShock `ServerPlugins/` folder.
4.  Restart the server.

### Configuration
The plugin generates its config at `tshock/ecoshop.json`.
*   **CurrencyFormat**: Supports custom C# string formatting (e.g., `"${0:N0}"`).
*   **GitHubToken**: Stores the encrypted token.
*   **AutoUpdate**: Boolean flag to enable or disable background update checks.
