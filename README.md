# ServerCore

a TShock plugin for Terraria 1.4.5.x. it targets .NET 9 and groups a few server-side tools in one place: economy, rank shop, group permissions, moderation, scheduled commands, and Discord integration.

## features

### economy and rank shop

- player balances are stored in TShock's database.
- players can check balances, send credits to online players, and view the leaderboard.
- admins can edit the rank shop in-game.
- players can buy configured TShock groups through the shop.
- `/sc shop info` shows a rank's price, prefix, suffix, and the commands its permissions allow. Legacy: `/shop info`.

### groups and permissions

- `/sc groups` grants or removes the permissions required by a registered command from a TShock group. Legacy: `/egroup`.
- `/sc perms find` shows the permissions required by a command. Legacy: `/findperm`.
- `/sc perms list` groups registered commands by their permission requirements. Legacy: `/findperm permlist`.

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

Commands under `/sc` are the canonical interface. `/sc` with no arguments and `/sc help` show the permission-filtered command list. `/servercore` is an alias for the same entry point. Use `/sc <module> help` to list a module's commands, for example `/sc mod help` or `/sc shop help`. Help is available at the root or module level only; nested command paths do not have separate help subcommands. `/sc shop` remains the shortcut for listing public ranks, so use `/sc shop help` for shop help. Existing standalone commands remain available as compatibility shortcuts.

### player commands

| canonical command | permission | legacy shortcut(s) |
|---|---|---|
| `/sc eco bal [player]` | `ecoshop.user.balance` | `/balance`, `/bal`, `/money` |
| `/sc eco pay <player> <amount>` | `ecoshop.user.pay` | `/pay` |
| `/sc eco lb [limit]` | `ecoshop.user.balance` | `/leaderboard`, `/lb` |
| `/sc shop list` | `ecoshop.user.shop` | `/sc shop`, `/shop`, `/ranks` |
| `/sc shop info <rank>` | `ecoshop.user.shop` | `/shop info <rank>` |
| `/sc shop buy <rank>` | `ecoshop.user.buy` | `/buyrank <rank>` |

Longer canonical spellings `/sc economy balance`, `/sc economy pay`, `/sc economy leaderboard`, and `/sc eco leaderboard` are also accepted.

### economy and shop administration

Economy administration requires `ecoshop.admin.manage`. Use `/sc eco help` to see the economy commands:

| canonical command | legacy shortcut |
|---|---|
| `/sc eco admin give <player> <amount>` | `/eco give <player> <amount>` |
| `/sc eco admin take <player> <amount>` | `/eco take <player> <amount>` |
| `/sc eco admin set <player> <amount>` | `/eco set <player> <amount>` |
| `/sc eco admin reload` | `/eco reload` |

Shop administration uses `/sc shop admin <action> ...`. Use `/sc shop help` to see public and administrative shop commands. It preserves the legacy effective permission pair: `ecoshop.admin.manage` and `ecoshop.user.shop`.

| canonical command | legacy shortcut |
|---|---|
| `/sc shop admin list` | `/shop list` |
| `/sc shop admin add <group> <name> <price>` | `/shop add <group> <name> <price>` |
| `/sc shop admin remove <group>` | `/shop del <group>`; canonical alias `/sc shop admin del` |
| `/sc shop admin price <group> <price>` | `/shop setprice`; canonical aliases `set-price`, `setprice` |
| `/sc shop admin rename <group> <name>` | `/shop setname`; canonical aliases `set-name`, `setname` |
| `/sc shop admin group <old> <new>` | `/shop setgroup`; canonical aliases `set-group`, `setgroup` |
| `/sc shop admin clear` | `/shop clear` |

### groups and permissions

| canonical command | permission | legacy shortcut(s) |
|---|---|---|
| `/sc groups grant <group> <command>` | `easygroup.admin` | `/egroup addcommand <group> <command>` |
| `/sc groups revoke <group> <command>` | `easygroup.admin` | `/egroup delcommand <group> <command>` |
| `/sc groups list <group>` | `easygroup.admin` | `/egroup listcommand <group>` |
| `/sc perms find <command>` | `findperms.use` | `/findperm <command>` |
| `/sc perms list` | `findperms.use` | `/findperm permlist` |

`/sc permissions find|list` are longer aliases for `/sc perms find|list`.

### operations and moderation

`/sc ops ...` and `/sc mod ...` require `ecoshop.admin.manage`.

| canonical command | legacy shortcut(s) |
|---|---|
| `/sc ops run <command1; command2>` | `/run <command1; command2>`; namespace alias `/sc operations run` |
| `/sc ops tasks` | `/tasks`; namespace alias `/sc operations tasks` |
| `/sc ops bc <r,g,b> <message>` | `/send <r,g,b> <message>`; `/sc ops broadcast`; `/sc operations bc|broadcast` |
| `/sc mod ban <query>` | `/bansearch <query>`; `/sc moderation ban-search` |
| `/sc mod uuid <player>` | `/uuidmatch <player>`; `/sc moderation uuid-match` |
| `/sc mod ip <player>` | `/ipmatch <player>`; `/sc moderation ip-match` |

`/sc mod help` and `/sc moderation help` show moderation help. `/sc ops help` and `/sc operations help` show operations help. The same module-level pattern applies to `/sc eco help`, `/sc groups help`, and `/sc perms help`.

### Discord and updater

| canonical command | permission | legacy shortcut(s) |
|---|---|---|
| `/sc discord status` | `servercore.help` plus `servercore.admin` | none |
| `/sc discord link` | `servercore.user` | `/link` |
| `/sc discord token <token>` | `servercore.admin` | `/setdiscordtoken <token>` |
| `/sc update download <url|--latest>` | `servercore.admin` | `/scupdate <url|--latest>`, `/supdate` |
| `/sc update auto <on|off>` | `servercore.help` plus `servercore.admin` | `/sc update autoupdate`, `/sc autoupdate` |
| `/sc update token <github_pat>` | `servercore.admin` | `/settoken <token>` |

`/sc discord help` and `/sc update help` show their module help. Help is provided at the root or module level only, not on individual command routes. The public release path (`download --latest`) does not require a PAT; the background Actions-artifact updater uses the saved GitHub PAT.

**Command logging:** the shared `/sc` entry point has `DoLog = false` so token arguments are not written to TShock command logs. This also means every canonical `/sc` command is omitted from those logs, not only the token commands. The legacy `/setdiscordtoken` and `/settoken` commands also have logging disabled.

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
| `AutoUpdate` | `false` | enables periodic background checks for GitHub Actions artifacts. Requires a GitHub PAT with Actions read access, configured using `/sc update token` (legacy: `/settoken`). |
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

`/sc update token` and `/sc discord token` encrypt the supplied token before saving it to `ecoshop.json`. The legacy `/settoken` and `/setdiscordtoken` commands remain available. The GitHub PAT is used only for background automatic updates; manual URL downloads and `/sc update download --latest` use public resources and do not send or require that PAT. Use a fine-grained token with Actions read permission for `deitzu/ServerCore` if automatic updates are enabled; configure it with `/sc update token <github_pat>`. The encryption key is stored separately in:

~~~text
tshock/servercore.key
~~~

keep the key file with the server data and do not publish it. without that key, saved tokens cannot be decrypted.

## Discord setup

1. create a Discord bot and enable the Message Content intent in the Discord Developer Portal.
2. invite the bot to your server with permission to read and send messages in the relevant channels.
3. in-game, run `/sc discord token <bot-token>`. this saves the token, enables the module, and requires a server restart. the legacy `/setdiscordtoken` command remains available.
4. set `DiscordChannelId` in `ecoshop.json` to the channel used for remote commands.
5. restart the server.
6. log in to a TShock account and run `/sc discord link`. the legacy `/link` command remains available.
7. send the bot a direct message containing `!link <code>`. the code expires after 10 minutes.

after linking, send commands in the configured channel using the prefix from `DiscordCommandPrefix` (default: `/`). commands run as the linked TShock account, so that account's group permissions apply. command output is collected and sent in a formatted diff code block with the Discord username, linked TShock name, command, and execution time. long output is split into multiple messages within Discord's message limit.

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

the task runner checks the configured intervals and queues due commands to run on the server thread. `/sc ops tasks` shows each task's enabled state and last recorded run time. the legacy `/tasks` command remains available.

## updates

`/sc update download <url>` downloads a DLL or ZIP into:

~~~text
ServerPlugins/updates/
~~~

the staged files are copied into `ServerPlugins/` during the next startup, so the server needs to be restarted to apply an update.

`/sc update download --latest` downloads `ServerCore-dll.zip` from the latest public GitHub Release. This manual path does not require a GitHub PAT. `/sc update download <url>` also downloads a DLL or ZIP from a direct URL. The legacy `-f` option remains an alias for `--latest`.

`/sc update auto on` enables background checks every 30 minutes; use `/sc update auto off` to disable them. the legacy `/sc autoupdate` alias remains available. Background updates use the GitHub Actions artifact API and require a PAT with Actions read access. The PAT is attached only to those background requests. The updater targets `deitzu/ServerCore` and only accepts active `ServerCore-dll` artifacts built from the `main` branch. The main-branch CI workflow also publishes a public release asset named `ServerCore-dll.zip` for manual updates. Update the repository constants in `ServerCore/Updater/UpdateModule.cs` if the repository is moved or renamed.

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
