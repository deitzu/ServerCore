warning: this is ai slop

# ServerCore

ServerCore is a TShock plugin for Terraria 1.4.5.x, targeting .NET 9. This plugin provides administrative utilities for economy, rank management, permission lookups, and Discord integration.

## Modules

### Economy
*   **Persistent Balances**: SQLite-based balance tracking.
*   **Rank Shop**: System for purchasing TShock groups with live prefix/suffix detection.
*   **Management**: Admin tools for balance modification and in-game shop editing.
*   **Leaderboard**: `/lb` command for displaying top balances.

### EasyGroup & Permissions
*   **Group Management**: Manage group permissions using command names instead of raw nodes.
*   **Permission Lookup**: Find required permissions for commands or list all permissions accessible by a group.

### Discord Bridge
*   **Account Linking**: Link Discord User IDs to TShock Account IDs.
*   **Remote Console**: Run in-game commands from Discord with full permission synchronization.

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
*   `/link`: Generate a verification code to link your Discord account.
*   `/settoken <token>`: Securely store GitHub token.
*   `/setdiscordtoken <token>`: Securely store Discord bot token.

## Discord Integration Setup

1.  **Bot Setup**: Create a Discord Bot on the [Discord Developer Portal](https://discord.com/developers/applications). Ensure **"Message Content Intent"** is enabled in the Bot settings.
2.  **Configuration**:
    *   In-game, run `/setdiscordtoken <your_bot_token>`.
    *   Find your designated Discord Channel ID and update `DiscordChannelId` in `tshock/ecoshop.json`.
    *   Restart the server.
3.  **Linking**:
    *   In Terraria, run `/link` to get a 6-digit code.
    *   On Discord, send a Direct Message to the bot: `!link <code>`.
4.  **Usage**: You can now run TShock commands in the designated Discord channel using your server's prefix (default `/`).

## Update System

### Automated Background Updates
ServerCore can periodically check for new build artifacts on GitHub. If a new version is detected and `autoupdate` is enabled, the plugin will stage the update for the next server restart.

1.  **Configure Token**: Run `/settoken <your_github_token>` to allow access to your repository artifacts.
2.  **Enable Feature**: Run `/sc autoupdate on`.

## Build & Installation
1.  Ensure [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Run `dotnet build -c Release` in the `ServerCore` directory.
3.  Copy `bin/Release/net9.0/ServerCore.dll` to your TShock `ServerPlugins/` folder.
4.  Restart the server.

### Configuration
The plugin generates its config at `tshock/ecoshop.json`.
*   **CurrencyFormat**: Supports custom C# string formatting (e.g., `"${0:N0}"`).
*   **GitHubToken**: Stores the encrypted GitHub token.
*   **DiscordToken**: Stores the encrypted Discord Bot token.
*   **AutoUpdate**: Boolean flag for background update checks.
