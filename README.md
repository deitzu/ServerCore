# ServerCore

ServerCore is a comprehensive management plugin for TShock 6 (Terraria 1.4.5.x), targeting .NET 9. It provides a modular suite of administrative utilities, including an integrated economy system, rank shop, simplified group management, and a Discord bridge.

## Core Modules

### 💰 Economy & Shop
*   **Persistent Balances**: Robust SQLite-based currency tracking for all accounts.
*   **In-Game Shop Editor**: Complete administrative control over the rank shop directly from the server console or in-game chat.
*   **Rank Management**: Seamlessly buy TShock groups/ranks with live detection of prefixes and suffixes.
*   **Leaderboards**: Global wealth tracking via the `/lb` command.

### 🛡️ EasyGroup & Permissions
*   **Command-Based Permissions**: Grant or revoke group access using actual command names instead of manually looking up permission nodes.
*   **Compact Permission Display**: Clean, grouped output of permissions and accessible commands in rank info views.
*   **Advanced Lookup**: Comprehensive tools to find required permissions for any registered server command.

### 🤖 Discord Bridge
*   **Account Linking**: Securely link Discord User IDs to TShock Account IDs via verification codes.
*   **Remote Console**: Execute in-game commands from a designated Discord channel with full permission parity.
*   **Secure Authentication**: Industry-standard AES-256 encryption for bot tokens.

### 🔄 Auto-Update System
*   **GitHub Integration**: Automated detection of new build artifacts from GitHub Actions.
*   **Background Updates**: Optional periodic checks (every 30 minutes) to keep the plugin updated automatically.
*   **Safe Swapping**: Atomic file replacement during the server boot sequence to prevent memory corruption.

---

## Command Reference

### General
*   `/servercore` (or `/sc`): Display the main management interface and command list.

### Economy & Shop
*   `/balance [player]`: Check current currency balance.
*   `/pay <player> <amount>`: Transfer currency to another user.
*   `/lb [limit]`: View the highest balance leaderboard.
*   `/shop`: List available ranks for purchase.
*   `/shop info <rank>`: View detailed rank information and command access.
*   `/buyrank <rank>`: Purchase a rank and update group assignment.

### Administration (Permission: `ecoshop.admin.manage`)
*   `/eco <give|take|set|reload> <player> [amount]`: Manage player balances and reload configuration.
*   `/shop <add|del|setprice|setname|setgroup|list|clear>`: Full in-game shop configuration editor.
*   `/egroup <addcommand|delcommand|listcommand> <group> [cmd]`: Simplified group permission management.
*   `/sc autoupdate <on|off>`: Toggle background update checks.
*   `/scupdate <url|--latest|-f>`: Manually download and stage an update (use `-f` to force).
*   `/settoken <token>`: Securely store and encrypt your GitHub PAT.
*   `/setdiscordtoken <token>`: Securely store and encrypt your Discord Bot token.

### Permissions
*   `/findperm <command>`: View required permissions for a specific command.
*   `/findperm permlist`: Generate a comprehensive list of all command-based permissions.

---

## Setup & Configuration

### Build & Installation
1.  Ensure the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed on the build machine.
2.  Navigate to the `ServerCore/` directory and run:
    ```bash
    dotnet build -c Release
    ```
3.  Deploy the generated `ServerCore.dll` and all `Discord.Net*.dll` dependencies from `bin/Release/net9.0/` to your server's `ServerPlugins/` directory.
4.  Restart the server to generate default configurations.

### Configuration (`tshock/ecoshop.json`)
The plugin automatically generates a configuration file. Key fields include:
*   **CurrencyFormat**: Customize currency display (e.g., `"${0:N0}"` or `"{0:N0} Gold"`).
*   **DiscordChannelId**: The unique ID of the Discord channel for the remote console.
*   **AutoUpdate**: Enable or disable periodic background update checks.
*   **GitHubToken**: Encrypted storage for GitHub API authentication (managed via `/settoken`).
*   **DiscordToken**: Encrypted storage for Discord Bot authentication (managed via `/setdiscordtoken`).

---

## Authors
*   **Gemini CLI**
*   **darynx**
