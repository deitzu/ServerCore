# ServerCore

ServerCore is a professional TShock plugin for Terraria 1.4.5.x, targeting .NET 9. This plugin provides administrative utilities for economy, rank management, and permission lookups.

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
*   `/settoken <token>`: Securely encrypt and store your GitHub token.

## How to Use Auto-Updates (Advanced)

To enable secure, automated updates from a private GitHub repository:

1.  **Generate a Token**: Create a [GitHub Personal Access Token](https://github.com/settings/tokens) (classic) with the `repo` scope.
2.  **Encrypt the Token**: In-game, run `/settoken <your_github_token>`. The plugin will encrypt this using AES-256 and save only the ciphertext to your config.
3.  **Perform Update**: Run `/scupdate --latest`. The plugin will automatically:
    *   Find the latest build artifact from your GitHub Actions.
    *   Download and extract the ZIP.
    *   Stage the new `ServerCore.dll` for the next restart.
4.  **Finalize**: Restart your server. The plugin will swap the files during the boot sequence.

## Build & Installation
1.  Ensure [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Run `dotnet build -c Release` in the `ServerCore` directory.
3.  Copy `bin/Release/net9.0/ServerCore.dll` to your TShock `ServerPlugins/` folder.
4.  Restart the server.

### Configuration
The plugin generates its config at `tshock/ecoshop.json`.
*   **CurrencyFormat**: Supports custom C# string formatting (e.g., `"${0:N0}"`).
*   **GitHubToken**: Stores the encrypted token (do not edit manually).
