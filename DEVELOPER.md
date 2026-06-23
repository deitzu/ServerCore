# ServerCore Developer Documentation

This document provides a technical overview of the ServerCore internal architecture, module system, and development workflows.

## Architecture Overview

ServerCore is designed as a modular TShock plugin. The core `ServerCore` class acts as a master loader, initializing specialized modules and handling the plugin's global lifecycle.

### Module Structure
The project is organized into the following namespaces:

- **`ServerCore`**: Core plugin logic, lifecycle management (`Initialize`/`Dispose`), and thread-safe task scheduling (`NextTick`).
- **`ServerCore.Economy`**: Handles the economy system, SQLite database persistence, and configuration management.
- **`ServerCore.Groups`**: Implements simplified group management logic and command-to-permission mapping.
- **`ServerCore.Permissions`**: Provides advanced permission lookup and listing utilities.
- **`ServerCore.Discord`**: Manages the Discord bridge, bot lifecycle, account linking, and remote command execution.
- **`ServerCore.Updater`**: Handles automated version detection, ZIP extraction, and safe file swapping.

## Key Technical Systems

### 1. Database Persistence (`Database.cs`)
The plugin utilizes TShock's integrated database abstraction to manage player balances and Discord account links.
- **Tables**: `EcoShop_Balances`, `Discord_Links`, `Discord_Verify`.
- **Threading**: Database queries are performed synchronously but should be called from asynchronous contexts where possible to avoid blocking the main game thread.

### 2. Security & Encryption (`EncryptionHelper.cs`)
Sensitive credentials (GitHub PAT and Discord Bot Token) are protected using AES-256 (CBC mode) symmetric encryption.
- **Key Management**: A unique 256-bit key is generated per server instance and stored in `tshock/servercore.key`.
- **Policy**: Raw tokens are never stored on the file system. They are encrypted before being saved to `ecoshop.json`.

### 3. Thread Safety (`NextTick`)
Because Discord events and background timers run on separate threads, any logic that interacts with the Terraria world or TShock player state must be scheduled on the main game thread.
- **Implementation**: `ServerCore.NextTick(Action action)` queues actions which are executed during the `ServerApi.Hooks.GameUpdate` hook.

### 4. Remote Command Execution (`DiscordPlayer.cs`)
Remote commands from Discord are executed by a "virtual" player that inherits from `TSPlayer`.
- **Output Redirection**: Overrides the `SendMessage` methods to redirect output back to the specific Discord channel asynchronously, avoiding deadlocks or server hangs.

## Development Workflow

### Build Environment
- **SDK**: .NET 9.0
- **Dependencies**: TShock 6.1.0, Discord.Net 3.17.1, Newtonsoft.Json.

### Continuous Integration
The project uses GitHub Actions (`.github/workflows/dotnet-build.yml`) to automatically compile the plugin and its dependencies upon every push to the `main` branch. Artifacts are uploaded as ZIP files containing:
- `ServerCore.dll`
- `Discord.Net.*.dll`
- Required Microsoft Extension libraries.

### Coding Standards
- **No Blocking Calls**: Avoid `.Wait()` or `.Result` on asynchronous tasks within the main thread.
- **Surgical Edits**: Maintain a clean, professional code structure without conversational or AI-like branding.
- **Encryption First**: Always encrypt sensitive configuration fields.
