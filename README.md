# ServerCore

ServerCore is a comprehensive management plugin for TShock 6 (Terraria 1.4.5.x), targeting .NET 9. It provides a modular suite of administrative utilities, including an integrated economy system, rank shop, simplified group management, advanced moderation tools, and a Discord bridge.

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

### 🛡️ Security & Moderation
*   **Alt-Detection**: Automatic real-time alerts and staff notifications when players join with matching UUIDs or IPs.
*   **Ban Management**: Advanced searching of TShock's ban database by name, IP, or UUID.
*   **Manual Matching**: Admin commands to manually scan for alt-accounts (`/uuidmatch`, `/ipmatch`).

### 🤖 Discord Bridge & Logging
*   **Account Linking**: Securely link Discord User IDs to TShock Account IDs via verification codes.
*   **Remote Console**: Execute in-game commands from a designated Discord channel with full permission parity.
*   **Unified Auditing**: Category-based Discord logging system for Moderation, Security, Economy, and System events.

### 🔄 Auto-Update System
*   **GitHub Integration**: Automated detection of new build artifacts from GitHub Actions.
*   **Background Updates**: Optional periodic checks (every 30 minutes) to keep the plugin updated automatically.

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
*   `/bansearch <query>`: Search TShock ban database by Name, IP, or UUID.
*   `/uuidmatch <player>`: Manual check for accounts sharing a UUID.
*   `/ipmatch <player>`: Manual check for accounts sharing an IP.
*   `/sc run <cmd1; cmd2>`: Run multiple commands sequentially.
*   `/sc tasks`: View status and last run time of scheduled tasks.
*   `/send <r,g,b> <msg>`: Raw colored broadcast without prefixes.
*   `/sc autoupdate <on|off>`: Toggle background update checks.
*   `/scupdate <url|--latest|-f>`: Manually download and stage an update.
*   `/settoken <token>`: Securely store and encrypt your GitHub PAT.
*   `/setdiscordtoken <token>`: Securely store and encrypt your Discord Bot token.
*   `/link`: Generate a verification code to link your Discord account.

---

## Setup & Configuration

### Build & Installation
1.  Ensure the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) is installed.
2.  Navigate to the `ServerCore/` directory and run:
    ```bash
    dotnet build -c Release
    ```
3.  Deploy the generated `ServerCore.dll` and all dependencies to your server's `ServerPlugins/` directory.

### Configuration (`tshock/ecoshop.json`)
*   **DiscordChannelId**: The unique ID of the Discord channel for the remote console.
*   **Logging**:
    *   **Enabled**: Toggle multi-channel Discord logging.
    *   **ModerationChannelId**: Channel for ban/kick/mute logs.
    *   **SecurityChannelId**: Channel for alt-detection alerts.
    *   **EconomyChannelId**: Channel for shop and payment logs.
    *   **SystemChannelId**: Channel for config and system alerts.

---

## Authors
*   **Gemini CLI**
*   **darynx**
