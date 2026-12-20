# ServerCore Developer Documentation

## Architecture

ServerCore is a modular TShock plugin targeting .NET 9. `ServerCore.Initialize` loads the configuration and database, registers module command routes, initializes Discord and the scheduled-task runner, and hooks the game update loop. `ServerCore.Dispose` releases timers, event subscriptions, Discord resources, and queued main-thread work.

Active modules live under `ServerCore/`:

- `ServerCore.Economy`: balances, rank shop, SQLite persistence, and configuration.
- `ServerCore.Groups`: command-to-permission mapping for TShock groups.
- `ServerCore.Permissions`: command permission lookup and listing.
- `ServerCore.Operations`: queued multi-command execution, scheduled-task status, and broadcasts.
- `ServerCore.Moderation`: ban search and manual UUID/IP matching; `AltDetection` handles join-time account matching.
- `ServerCore.Discord`: Discord gateway, account linking, remote command execution, output formatting, and event logging.
- `ServerCore.Updater`: public release downloads, URL staging, and background GitHub Actions artifact updates.
- `ServerCore`: plugin lifecycle, command routing, chat formatting, and main-thread dispatch.

`EasyGroup/`, `EcoShop/`, and `FindPerms/` are archived standalone snapshots. Their active implementations are under `ServerCore/` and the archived project files are not part of the current build.

## Command routing

`ScCommandRouter` backs the `/sc` and `/servercore` entry points. Each module registers its routes on the shared `HelpModule.Router` before `HelpModule.Initialize` adds the TShock command handler.

Router behavior:

- Route matching is case-insensitive and prefers the longest matching token path.
- A route stores its permission, usage string, handler, help description, optional additional permission requirement, and any aliases. Parent routes can be marked as help groups.
- Aliases resolve to the same handler and permission as their canonical path. Contextual help resolves aliases back to canonical paths so alias names do not duplicate the displayed command list.
- The empty route is the `/sc` and `/sc help` entry point. Root help lists canonical leaf routes and groups them by module.
- Contextual help is available at one module level only: `/sc <module> help` (for example, `/sc mod help` or `/sc shop help`). Nested paths such as `/sc shop admin help` and `/sc eco admin give help` are not help commands. Top-level help-group routes can also show the module list when invoked without arguments; nested admin groups return usage guidance instead. The overloaded `/sc shop` alias remains a rank-list shortcut.
- Help entries are generated from route metadata rather than a separate command list. Alias routes are omitted, group fallbacks are suppressed when child commands exist, and entries and command execution are filtered by both the primary and additional permission requirements.
- Route permissions are checked after resolution. The shared TShock command registration uses the no-permission constructor overload so each route can own its permission requirement.
- Existing standalone TShock commands remain registered for compatibility; they call the same underlying handlers where the module has been migrated.

`ScChat` provides local Terraria chat-tag formatting for ServerCore-owned output. It must not intercept `TSPlayer.SendMessage` globally or restyle TShock, third-party plugin, or arbitrary command output.

### Command logging and credentials

The shared `/sc` TShock command has `DoLog = false` because `/sc discord token` and `/sc update token` accept credentials. Consequently, every command invoked through `/sc` is omitted from TShock command logs, including non-sensitive commands. The legacy `/setdiscordtoken` and `/settoken` commands also disable logging individually. Keep credentials out of player-facing output and exception messages; log operational failures without including the supplied token.

## Discord remote command pipeline

1. `DiscordModule` receives a message from the configured command channel and queues command execution with `ServerCore.NextTick`.
2. The game-thread callback resolves the Discord user's linked TShock account and constructs a `DiscordPlayer` using that account's name, account object, and group.
3. TShock executes the command as that virtual player, so the linked account's permission set applies.
4. `DiscordPlayer` captures info, success, error, and server messages instead of sending each message independently. Terraria color tags are cleaned before capture.
5. `DiscordOutputFormatter` adds the Discord username, linked TShock name, executed command, and elapsed time. It renders output in a `diff` code block with semantic line prefixes and splits long output into messages within Discord's 2,000-character limit.
6. `DiscordModule.SendDiscordMessagesAsync` sends the formatted chunks sequentially. Per-channel send locks preserve message ordering.

Keep database and TShock player-state access on the game thread unless the relevant provider explicitly supports concurrent access. Discord REST operations remain asynchronous and must not block the server thread with `.Wait()` or `.Result`.

## Threading and scheduled work

`ServerCore.NextTick(Action)` is a thread-safe queue drained from `ServerApi.Hooks.GameUpdate`. The game loop processes a bounded number of queued actions per tick. Use it when work originating from Discord callbacks or background timers needs to touch Terraria world state, TShock players, or TShock database objects.

`AltDetection.OnJoin` snapshots account identifiers on the login thread before performing matching work in the background. Do not move TShock database calls into its worker task.

## Security and credential storage

`EncryptionHelper` encrypts the Discord bot token and GitHub PAT before saving them to `ecoshop.json`. The encryption key is stored separately in `tshock/servercore.key`; preserve that file with the server data. The GitHub PAT is used only for the background GitHub Actions-artifact updater. Manual URL downloads and public-release downloads do not require or attach the PAT.

Use a fine-grained GitHub token with Actions read access to `deitzu/ServerCore` when background artifact updates are enabled. Never print raw tokens or place them in command logs.

## Tests and validation

`ServerCore.Tests` covers:

- `ScCommandRouter` path matching, longest-prefix resolution, aliases, duplicate registration, fallbacks, and contextual help generation.
- Canonical module routes, permissions, argument forwarding, alias normalization, additional route permissions, permission-filtered root/module help, and rejection of nested help contexts.
- Combined registration of every module into one router to detect route collisions across module boundaries.
- Chat tag formatting, IP parsing, configuration, and Discord status reporting.
- Discord command output metadata, semantic prefixes, multiline handling, message-size splitting, and code-fence safety.

Run the full local validation from the repository root:

```bash
dotnet restore ServerCore.Tests/ServerCore.Tests.csproj
dotnet test ServerCore.Tests/ServerCore.Tests.csproj --configuration Release --no-restore
dotnet build ServerCore/ServerCore.csproj --configuration Release --no-restore
```

The GitHub Actions workflow at `.github/workflows/dotnet-build.yml` runs restore, tests, and a Release build on pushes to `main` and pull requests targeting `main`. It packages the public release ZIP and uploads the background updater artifact.

## Development conventions

- Target .NET 9 and the TShock version declared in `ServerCore.csproj`.
- Keep changes scoped to the active implementation under `ServerCore/` and its tests.
- Preserve existing permission nodes and compatibility commands unless a collision is confirmed.
- Add route tests when adding or changing canonical commands, aliases, help descriptions, contextual help groups, or permission visibility.
- Use `ScChat` for ServerCore player-facing messages; keep third-party command output unchanged.
- Avoid blocking asynchronous work on the main server thread.
- Keep secrets out of logs, output, test fixtures, and committed configuration.
