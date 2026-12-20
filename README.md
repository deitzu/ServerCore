# ServerCore

a TShock plugin for Terraria 1.4.5.x. it targets .NET 9 and groups a few server-side tools in one place: economy, rank shop, group permissions, moderation, scheduled commands, and Discord integration.

## features

### economy and rank shop

- player balances are stored in TShock's database.
- players can check balances, send credits to online players, and view the leaderboard.
- admins can edit the rank shop in-game.
- players can buy configured TShock groups through the shop.
- `/shop info` shows a rank's price, prefix, suffix, and the commands its permissions allow.

### groups and permissions

- `/egroup` adds or removes the permissions required by a registered command from a TShock group.
- `/findperm` shows the permissions required by a command.
- `/findperm permlist` groups registered commands by their permission requirements.

### moderation

- checks logged-in accounts for UUID and IP matches when a player joins.
- alerts online staff who have the moderation permission.
- includes manual UUID/IP matching and a search for TShock ban entries.

a match is only an indicator that accounts share an identifier. it does not prove that the accounts belong to the same person.

### Discord

- links a TShock account to a Discord user with a temporary verification code.
- accepts TShock commands from a configured Discord channel.
- runs those commands as the linked TShock account, using that account's group.
- can send emitted moderation, security, economy, and system logs to separate channels.

### server operations

- runs multiple TShock commands from one command, separated by semicolons.
- runs scheduled commands from the plugin configuration.
- sends colored server broadcasts.

### updater

- downloads a DLL or ZIP into a staging directory.
- applies staged files when the server starts.
- downloads the latest public GitHub Release without a PAT.
- can check GitHub Actions artifacts in the background when automatic updates are enabled.

## commands

### player commands

| command | permission | description |
|---|---|---|
| `/balance [player]` | `ecoshop.user.balance` | checks your balance or another account's balance. aliases: `/bal`, `/money`. |
| `/pay <player> <amount>` | `ecoshop.user.pay` | sends credits to an online player. the target must be logged in. |
| `/lb [limit]` | `ecoshop.user.balance` | shows the balance leaderboard. defaults to 5 entries and accepts up to 20. alias: `/leaderboard`. |
| `/shop` | `ecoshop.user.shop` | lists ranks available for purchase. alias: `/ranks`. |
| `/shop info <rank>` | `ecoshop.user.shop` | shows rank details and its accessible commands. |
| `/buyrank <rank>` | `ecoshop.user.buy` | purchases a rank from the shop. |

### economy and shop administration

these commands require `ecoshop.admin.manage`.

| command | description |
|---|---|
| `/eco give <player> <amount>` | adds credits to an account. |
| `/eco take <player> <amount>` | removes credits from an account. |
| `/eco set <player> <amount>` | sets an account's balance. |
| `/eco reload` | reloads `ecoshop.json`. |
| `/shop add <group> <name> <price>` | adds a rank to the shop. |
| `/shop del <group>` | removes a rank. |
| `/shop setprice <group> <price>` | changes a rank's price. |
| `/shop setname <group> <name>` | changes its display name. |
| `/shop setgroup <old> <new>` | changes the TShock group assigned to the rank. |
| `/shop list` | lists the configured ranks with their group names and prices. |
| `/shop clear` | removes every rank from the shop. |

### groups and permissions

| command | permission | description |
|---|---|---|
| `/egroup addcommand <group> <command>` | `easygroup.admin` | adds the command's required permissions to a group. |
| `/egroup delcommand <group> <command>` | `easygroup.admin` | removes the command's required permissions from a group. |
| `/egroup listcommand <group>` | `easygroup.admin` | lists commands accessible to a group and its other permissions. |
| `/findperm <command>` | `findperms.use` | shows the command's aliases and required permissions. |
| `/findperm permlist` | `findperms.use` | lists registered commands grouped by permission. |

### moderation and operations

these commands require `ecoshop.admin.manage`.

| command | description |
|---|---|
| `/bansearch <query>` | searches TShock ban entries by identifier or reason. |
| `/uuidmatch <player>` | finds other accounts with the same UUID. |
| `/ipmatch <player>` | finds accounts with a matching IP address. |
| `/run <command1; command2>` | queues multiple commands for execution. |
| `/tasks` | shows configured scheduled tasks and their last run time. |
| `/send <r,g,b> <message>` | broadcasts a message using the given RGB color. |

### general and updater commands

| command | permission | description |
|---|---|---|
| `/servercore`, `/sc` | `servercore.help` | shows the ServerCore command list. |
| `/sc autoupdate <on|off>` | `servercore.help` and `servercore.admin` | enables or disables periodic update checks. |
| `/sc discord status` | `servercore.help` and `servercore.admin` | shows Discord connection state, gateway latency, and recent command timing. |
| `/scupdate <url|--latest>` | `servercore.admin` | downloads a DLL/ZIP URL or the latest public GitHub Release to the staging directory. alias: `/supdate`. No PAT is needed for manual updates; `-f` remains a legacy alias for `--latest`. |
| `/settoken <token>` | `servercore.admin` | saves the GitHub PAT, used only by background automatic updates. Requires Actions read access. |
| `/setdiscordtoken <token>` | `servercore.admin` | saves the Discord bot token and enables the Discord module. |
| `/link` | `servercore.user` | generates a code to link your TShock account to Discord. |

## installation

### requirements

- TShock 6.2.1 (Terraria 1.4.5.8)
- .NET 9 runtime on the server
- .NET 9 SDK to build from source

### build

from the repository root, run:

~~~bash
dotnet build ServerCore/ServerCore.csproj -c Release
~~~

the build output is in:

~~~text
ServerCore/bin/Release/net9.0/
~~~

copy `ServerCore.dll` and the dependency DLLs from that directory into the server's `ServerPlugins/` directory. restart the server and check the TShock log for initialization messages.

## configuration

ServerCore reads its configuration from `ecoshop.json` in TShock's save directory, usually:

~~~text
tshock/ecoshop.json
~~~

the file is created on first startup. it contains the economy, shop, scheduled task, updater, Discord, and logging settings.

| setting | default | description |
|---|---:|---|
| `CurrencyName` | `Credits` | currency name used when the configured format cannot be applied. |
| `CurrencyFormat` | `${0:N0}` | .NET format string used to display balances. |
| `DefaultBalance` | `100` | starting balance used when an account has no saved balance yet. |
| `GitHubToken` | empty | encrypted PAT used only by the background Actions-artifact updater. |
| `LastArtifactId` | `0` | last main-branch Actions artifact processed by the background updater. |
| `Ranks` | sample ranks | shop entries. each entry has `GroupName`, `DisplayName`, and `Price`. |
| `ScheduledTasks` | sample tasks | commands to run on an interval. each entry has `Name`, `Command`, `Interval`, and `Enabled`. |
| `AutoUpdate` | `false` | enables periodic background checks for GitHub Actions artifacts. Requires a GitHub PAT with Actions read access, configured using `/settoken`. |
| `DiscordEnabled` | `false` | enables the Discord bot after a token has been set. |
| `DiscordChannelId` | `0` | channel where Discord commands are accepted. |
| `DiscordCommandPrefix` | `/` | prefix required before a command sent in the configured channel. |
| `Logging.Enabled` | `false` | enables Discord logging for events sent to the logging service. |
| `Logging.ModerationChannelId` | `0` | channel for moderation logs. |
| `Logging.SecurityChannelId` | `0` | channel for security logs. |
| `Logging.EconomyChannelId` | `0` | channel for economy logs. |
| `Logging.SystemChannelId` | `0` | channel for system logs. |

scheduled task intervals use a number followed by a unit:

- `30s` for seconds
- `10m` for minutes
- `2h` for hours
- `1d` for days

the sample ranks and tasks are only added when the config file is first created. editing the file later does not automatically merge new defaults into an existing config.

### token storage

`/settoken` and `/setdiscordtoken` encrypt the supplied token before saving it to `ecoshop.json`. The GitHub PAT is used only for background automatic updates; manual URL downloads and `/scupdate --latest` use public resources and do not send or require that PAT. Use a fine-grained token with Actions read permission for `deitzu/ServerCore` if automatic updates are enabled. The encryption key is stored separately in:

~~~text
tshock/servercore.key
~~~

keep the key file with the server data and do not publish it. without that key, saved tokens cannot be decrypted.

## Discord setup

1. create a Discord bot and enable the Message Content intent in the Discord Developer Portal.
2. invite the bot to your server with permission to read and send messages in the relevant channels.
3. in-game, run `/setdiscordtoken <bot-token>`. this saves the token, enables the module, and requires a server restart.
4. set `DiscordChannelId` in `ecoshop.json` to the channel used for remote commands.
5. restart the server.
6. log in to a TShock account and run `/link`.
7. send the bot a direct message containing `!link <code>`. the code expires after 10 minutes.

after linking, send commands in the configured channel using the prefix from `DiscordCommandPrefix` (default: `/`). commands run as the linked TShock account, so that account's group permissions apply.

if TShock hibernates when no players are online, add `-forceupdate` to the server startup arguments. this keeps the game loop running so queued Discord commands can execute while the server is empty. some managed hosts do not expose custom startup arguments; use their equivalent Force Update setting or ask the provider to enable it. the trade-off is additional CPU usage while the server is empty.

logging channels are configured separately under `Logging`. the bot needs permission to view and send messages in each configured channel.

## scheduled tasks

scheduled tasks are configured in the `ScheduledTasks` array in `ecoshop.json`.

example:

~~~json
{
  "Name": "daily-broadcast",
  "Command": "send 255,255,255 Server restart in 5 minutes.",
  "Interval": "24h",
  "Enabled": false
}
~~~

the task runner checks the configured intervals and queues due commands to run on the server thread. `/tasks` shows each task's enabled state and last recorded run time.

## updates

`/scupdate <url>` downloads a DLL or ZIP into:

~~~text
ServerPlugins/updates/
~~~

the staged files are copied into `ServerPlugins/` during the next startup, so the server needs to be restarted to apply an update.

`/scupdate --latest` downloads `ServerCore-dll.zip` from the latest public GitHub Release. This manual path does not require a GitHub PAT. `/scupdate <url>` also downloads a DLL or ZIP from a direct URL. The legacy `-f` option remains an alias for `--latest`.

`/sc autoupdate on` enables background checks every 30 minutes; use `/sc autoupdate off` to disable them. Background updates use the GitHub Actions artifact API and require a PAT with Actions read access. The PAT is attached only to those background requests. The updater targets `deitzu/ServerCore` and only accepts active `ServerCore-dll` artifacts built from the `main` branch. The main-branch CI workflow also publishes a public release asset named `ServerCore-dll.zip` for manual updates. Update the repository constants in `ServerCore/Updater/UpdateModule.cs` if the repository is moved or renamed.

## archived standalone projects

The following directories contain the original standalone versions of modules that are now part of ServerCore. They are retained as historical references and are not maintained, built by CI, or intended for deployment:

- `EasyGroup/` → active implementation: `ServerCore/Groups/`
- `EcoShop/` → active implementation: `ServerCore/Economy/`
- `FindPerms/` → active implementation: `ServerCore/Permissions/`

Use the main ServerCore project for current builds and server deployments. The archived project files may reference older dependencies.

## notes

- alt detection only checks players who join with a logged-in TShock account.
- UUID/IP matches are not proof that two accounts belong to the same person.
- `/pay` only works when the target player is online and logged in.
- `/egroup` works with commands registered in TShock's command list. it adds or removes the permission nodes attached to a command; it does not create new permission nodes.
- the update helper stages files for the next startup rather than replacing a loaded plugin immediately.
