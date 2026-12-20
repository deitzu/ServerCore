> **Archived:** This standalone project is a historical snapshot and is no longer maintained. The active implementation is [ServerCore/Permissions/FindPerms.cs](../ServerCore/Permissions/FindPerms.cs), shipped through the main ServerCore plugin. Build and deploy ServerCore from the repository root; keep this project for reference only. Its standalone dependencies may be outdated.

# FindPerms TShock Plugin

A TShock 6 plugin for Terraria 1.4.5.x, targeting .NET 9.

## Features
- Adds the `/findperm <command>` command to find permissions required for any registered command.
- Displays primary name, aliases, permissions, and help text.
- Supports TShock 6 / .NET 9.

## Command
- `/findperm <command name>`: Searches for the specified command and displays its permissions.
  - **Permission Required**: `findperms.use`

## How to Build
1. Ensure you have the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) installed.
2. Navigate to the `FindPerms` directory.
3. Run the following command:
   ```bash
   dotnet build -c Release
   ```
4. The compiled DLL will be located in `bin/Release/net9.0/FindPerms.dll`.
5. Copy `FindPerms.dll` to your TShock server's `ServerPlugins` folder.

## Requirements
- TShock 6.1.0 or higher.
- .NET 9.0 Runtime.
