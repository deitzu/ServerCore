# ServerCore Command Audit

> Status: command infrastructure and all command modules are implemented locally on `refactor/command-system`. Root and module-level help are generated from route metadata with permission-aware command visibility; nested help subcommands are intentionally unsupported. README and developer documentation are aligned with the canonical routes. Static route-path review found 79 unique canonical/alias paths with no duplicate registration. Build/test and live-server validation remain pending because this Cloud Shell has no .NET SDK.

## Scope

This audit covers the active plugin implementation under `ServerCore/`. The archived standalone projects at `EasyGroup/`, `EcoShop/`, and `FindPerms/` are historical copies and are not the source of truth.

The goals are to:

1. Give ServerCore one predictable canonical command namespace.
2. Keep short commands for common actions.
3. Preserve existing commands as compatibility aliases where they do not collide with other plugins.
4. Make command output readable and visually consistent using Terraria chat tags.
5. Keep styling local to ServerCore-owned handlers. Do not globally intercept or restyle TShock, other plugins, or arbitrary commands executed by `/run`.
6. Preserve each command's effective permission requirements and sensitive-command logging behavior.

## Naming conventions

- Canonical command format: `/sc <module> <action> [arguments]`.
- Keep canonical paths compact. Use familiar abbreviations for long module/action names where the meaning stays obvious: `eco`, `bal`, `lb`, `perms`, `ops`, `mod`, `uuid`, `ip`.
- Prefer short, recognizable action names such as `bal`, `pay`, `lb`, `list`, `info`, `grant`, `revoke`, `status`, and `get`.
- Remove redundant wording: use `update auto` rather than `update autoupdate`, and `token` rather than `token set`.
- For compound shop actions, prefer concise context-specific verbs such as `price`, `rename`, and `group` over repetitive `set-*` forms.
- Do not shorten everything into cryptic letter soup; retain full names when already short or more understandable.
- Longer spellings remain aliases where they were previously documented or implemented.
- Keep nesting to at most three command tokens after `/sc`.
- `/sc` and `/servercore` remain the general entry points. `/sc` with no arguments should behave like `/sc help`.
- Common actions retain concise shortcuts. Existing aliases are compatibility paths, not separate implementations.
- A shortcut must dispatch to the same underlying handler and permission check as its canonical route.
- Registering a shortcut must not silently take over a command name already owned by TShock or another plugin. Check for collisions before adding registrations.

## Proposed canonical command map

| Module | Canonical route | Existing command(s) / alias(es) | Current permission |
|---|---|---|---|
| General | `/sc help` | `/sc`, `/servercore` | `servercore.help` |
| Economy | `/sc eco bal [player]` | `/sc economy balance`, `/balance`, `/bal`, `/money` | `ecoshop.user.balance` |
| Economy | `/sc eco pay <player> <amount>` | `/sc economy pay`, `/pay` | `ecoshop.user.pay` |
| Economy | `/sc eco lb [limit]` | `/sc economy leaderboard`, `/sc eco leaderboard`, `/leaderboard`, `/lb` | `ecoshop.user.balance` |
| Economy admin | `/sc eco admin give <player> <amount>` | `/sc economy admin give`, `/eco give` | `ecoshop.admin.manage` |
| Economy admin | `/sc eco admin take <player> <amount>` | `/sc economy admin take`, `/eco take` | `ecoshop.admin.manage` |
| Economy admin | `/sc eco admin set <player> <amount>` | `/sc economy admin set`, `/eco set` | `ecoshop.admin.manage` |
| Economy admin | `/sc eco admin reload` | `/sc economy admin reload`, `/eco reload` | `ecoshop.admin.manage` |
| Shop | `/sc shop list` | `/sc shop`, `/shop`, `/ranks` | `ecoshop.user.shop` |
| Shop | `/sc shop info <rank>` | `/shop info <rank>` | `ecoshop.user.shop` |
| Shop | `/sc shop buy <rank>` | `/buyrank <rank>` | `ecoshop.user.buy` |
| Shop admin | `/sc shop admin <action> ...` | `/sc shop admin` (admin usage) | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin list` | `/shop list` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin add <group> <name> <price>` | `/shop add` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin remove <group>` | `/sc shop admin del`, `/shop del` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin price <group> <price>` | `/sc shop admin set-price`, `/sc shop admin setprice`, `/shop setprice` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin rename <group> <name>` | `/sc shop admin set-name`, `/sc shop admin setname`, `/shop setname` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin group <old> <new>` | `/sc shop admin set-group`, `/sc shop admin setgroup`, `/shop setgroup` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Shop admin | `/sc shop admin clear` | `/shop clear` | `ecoshop.admin.manage` + `ecoshop.user.shop` |
| Groups | `/sc groups grant <group> <command>` | `/sc groups addcommand`, `/egroup addcommand` | `easygroup.admin` |
| Groups | `/sc groups revoke <group> <command>` | `/sc groups delcommand`, `/egroup delcommand` | `easygroup.admin` |
| Groups | `/sc groups list <group>` | `/sc groups listcommand`, `/egroup listcommand` | `easygroup.admin` |
| Permissions | `/sc perms find <command>` | `/sc permissions find`, `/findperm <command>` | `findperms.use` |
| Permissions | `/sc perms list` | `/sc permissions list`, `/findperm permlist` | `findperms.use` |
| Operations | `/sc ops run <command1; command2>` | `/sc operations run`, `/run` | `ecoshop.admin.manage` |
| Operations | `/sc ops tasks` | `/sc operations tasks`, `/tasks` | `ecoshop.admin.manage` |
| Operations | `/sc ops bc <r,g,b> <message>` | `/sc ops broadcast`, `/sc operations bc`, `/sc operations broadcast`, `/send` | `ecoshop.admin.manage` |
| Moderation | `/sc mod ban <query>` | `/sc moderation ban-search`, `/bansearch` | `ecoshop.admin.manage` |
| Moderation | `/sc mod uuid <player>` | `/sc moderation uuid-match`, `/uuidmatch` | `ecoshop.admin.manage` |
| Moderation | `/sc mod ip <player>` | `/sc moderation ip-match`, `/ipmatch` | `ecoshop.admin.manage` |
| Discord | `/sc discord status` | No current short alias | `servercore.help` + additional `servercore.admin` check |
| Discord | `/sc discord link` | `/link` | `servercore.user` |
| Discord admin | `/sc discord token <token>` | `/setdiscordtoken` | `servercore.admin` |
| Updates | `/sc update download <url|--latest>` | `/scupdate`, `/supdate` | `servercore.admin` |
| Updates | `/sc update auto <on|off>` | `/sc update autoupdate`, `/sc autoupdate` | `servercore.help` + additional `servercore.admin` check |
| Updates admin | `/sc update token <github_pat>` | `/settoken` | `servercore.admin` |

### Alias notes

- Preserve every existing command name as a compatibility alias unless a real collision is found.
- Potential new shortcuts such as `/dcstatus` and `/autoupdate` are optional; do not add them without checking the server's registered commands first.
- The legacy `/shop` name is overloaded: no arguments lists public ranks, `info` shows a rank, and the remaining subcommands are administrative. Canonical routes separate those intents; the legacy command and its `/ranks` alias remain registered.
- Legacy `/run`, `/tasks`, and `/send` remain separate TShock commands. Their canonical equivalents are namespaced under `/sc ops`.
- `/sc` dispatches through the generic router. All listed command families are migrated locally. The shared `/sc` command has `DoLog = false` because Discord and GitHub token routes accept secrets; this deliberately disables command logging for every `/sc` route, not just token-setting routes. No new standalone TShock command names were added by the module migrations; pre-existing legacy command registrations remain in place. The shared entry point uses the `/sc` and `/servercore` names.

## Permission and security invariants

The canonical route and its shortcut must enforce the same permission requirement. Do not weaken the current permission model while consolidating command names.

| Command family | Existing permission behavior |
|---|---|
| General help | `servercore.help` |
| Discord link | `servercore.user` |
| Discord token | `servercore.admin`; command logging is disabled |
| Discord status | `servercore.help` plus `servercore.admin` as an additional route permission; the handler retains a defensive admin check |
| Updater download / GitHub token | `servercore.admin`; token command logging is disabled |
| Auto-update toggle | `servercore.help` plus `servercore.admin` as an additional route permission |
| Economy player commands | `ecoshop.user.balance` or `ecoshop.user.pay` |
| Shop player commands | `ecoshop.user.shop` or `ecoshop.user.buy` |
| Shop administration | `ecoshop.admin.manage` and `ecoshop.user.shop` (the legacy `/shop` entry point requires both) |
| Economy administration | `ecoshop.admin.manage` |
| Group permission management | `easygroup.admin` |
| Permission lookup | `findperms.use` |
| Operations and manual moderation tools | `ecoshop.admin.manage` |

Sensitive token parameters must remain excluded from TShock command logs. The legacy token commands and the shared `/sc` entry point both disable logging; as a result, all canonical `/sc` commands are unlogged. User-supplied broadcast text must remain exactly the supplied message; do not wrap or reformat it with the ServerCore chat theme.

## Output style guide

Use Terraria chat tags in ServerCore-owned responses only. Do not override `TSPlayer.SendMessage` globally, patch TShock output, or restyle results emitted by third-party commands invoked through `/run`.

| Purpose | Color tag |
|---|---|
| ServerCore identity | `[c/55CCFF:ServerCore]` |
| Section / heading | `[c/86D9FF:Heading]` |
| Secondary label | `[c/AAAAAA:Label]` |
| Main value | `[c/FFFFFF:Value]` |
| Success / enabled | `[c/55DD88:Success]` |
| Error / unavailable | `[c/FF5555:Error]` |
| Warning / pending / disabled | `[c/FFD166:Warning]` |

Rules:

- Keep one consistent ServerCore prefix for custom output. Avoid repeating the prefix on every row of a multi-line table.
- Give headings, labels, values, and statuses different visual roles.
- Use item and player tags only where they add meaning (for example, item rewards or player references); do not use them decoratively.
- Do not nest Terraria chat tags. Build each colored segment as a separate tag.
- Preserve TShock's native success/error delivery methods where practical; the helper should produce valid tagged text rather than intercepting the player object.
- Keep output compact. Avoid verbose prose when a clear status/value pair is enough.
- Error messages should say what failed and, when useful, how to correct it. Do not expose raw exception details to players when they are intended for server logs.

## Output audit findings

### General help and Discord status

- Implemented: `/sc help` now builds a permission-filtered list from route metadata, groups canonical leaf commands by module, and separates command syntax from descriptions.
- Implemented: contextual help is available with `/sc <module> help` (for example `/sc mod help` or `/sc shop help`). Help entries reuse route usage/descriptions, hide aliases and parent fallbacks, and respect both primary and additional route permissions.
- Help is intentionally limited to the root and one module level. Nested paths such as `/sc shop admin help` and `/sc eco admin give help` are not treated as help commands. Root module groups may show their module list without arguments; nested admin groups return usage guidance.
- Overloaded shortcuts such as `/sc shop` continue to list public ranks; use `/sc shop help` for the module help page.
- Implemented: `/sc discord status` now groups gateway and recent-activity diagnostics, with semantic colors for connection, readiness, and unavailable latency.
- Implemented: auto-update uses the shorter canonical route `/sc update auto <on|off>`; the previous `/sc update autoupdate` spelling and `/sc autoupdate` remain compatibility aliases.
- Permission is now checked after route resolution rather than on the shared `/sc` entry point. Help and the fallback route require `servercore.help`; Discord status and auto-update preserve their additional `servercore.admin` requirement through route metadata; Discord status also retains a defensive check in its handler. This allows future routes to use their own module permissions without inheriting the help permission.

### Economy

- Implemented: compact canonical routes `/sc eco bal`, `/sc eco pay`, `/sc eco lb`, and `/sc eco admin` dispatch to the existing economy handlers.
- Longer route spellings such as `/sc economy balance` and `/sc economy admin give` remain aliases, alongside original shortcuts `/balance`, `/bal`, `/money`, `/pay`, `/leaderboard`, `/lb`, and `/eco`. All aliases share the same handlers and permission requirements.
- Balance and leaderboard output distinguish labels, rank positions, and currency values.
- Pay retains login/online checks, self-payment prevention, insufficient-funds validation, target overflow protection, and notifications to both players.
- Admin give/take/set retains positive-amount and integer-bound checks. Reload now reports `Economy configuration reloaded.` instead of the legacy class name.

### Shop

- Implemented: canonical public routes `/sc shop list`, `/sc shop info <rank>`, and `/sc shop buy <rank>`; `/sc shop` is a list shortcut.
- Implemented: admin routes split into `list`, `add`, `remove`, `price`, `rename`, `group`, and `clear`. Former compound spellings such as `set-price`, `set-name`, and `set-group` remain aliases.
- Legacy `/shop`, `/ranks`, `/shop info`, admin subcommands, and `/buyrank` remain available through their existing TShock registrations.
- Admin routes preserve the legacy effective permission pair: `ecoshop.admin.manage` plus `ecoshop.user.shop`.
- Shop listing, rank details, admin listing, mutation results, and purchase results now use the ServerCore chat theme. Purchase validation and economy updates remain in place.

### Groups and permissions

- Implemented: group routes `/sc groups grant|revoke|list` use the existing `easygroup.admin` permission. The old `/egroup` command and nested `addcommand|delcommand|listcommand` names remain available.
- Implemented: permission lookup routes `/sc perms find|list` use `findperms.use`; longer `/sc permissions ...` routes and legacy `/findperm` remain available.
- Group grant/revoke results identify the group, command, and permission nodes. The command lookup is case-insensitive.
- Group and command permission listings distinguish headings, labels, permission sets, commands, aliases, and entries without attached commands.
- Permission lookup output distinguishes canonical command name, aliases, permission requirement, and description. The grouped permission list retains the API limitation note about permissions not attached to commands.

### Operations

- Implemented: canonical routes `/sc ops run`, `/sc ops tasks`, and `/sc ops bc` use the existing `ecoshop.admin.manage` permission. Longer `/sc operations ...` forms and legacy `/run`, `/tasks`, and `/send` remain available.
- `/run` now reports the number of non-empty commands queued, not commands already executed. Empty segments from repeated or trailing semicolons are ignored.
- `/tasks` shows task name, enabled state, command, interval, and last run as separate fields.
- `/send` remains a server-wide broadcast. Its message body and chosen RGB color are passed through unchanged; only local validation errors use the ServerCore theme.

### Moderation

- Implemented: `/sc mod ban`, `/sc mod uuid`, and `/sc mod ip` use the existing `ecoshop.admin.manage` permission. Longer `/sc moderation ...` routes and legacy `/bansearch`, `/uuidmatch`, and `/ipmatch` commands remain available.
- Ban search accepts a multi-word query, shows at most five results, and reports displayed and total counts. Identifier and reason are presented as separate fields, with a generic continuation message when more results exist.
- UUID/IP match output identifies the target, reports the match count, lists matching account names, and explicitly reports when no other account matches.
- Raw UUID and IP values are not exposed in player-facing output.

### Discord

- Implemented: `/sc discord status`, `/sc discord link`, and `/sc discord token` use the existing permissions. Legacy `/link` and `/setdiscordtoken` registrations remain available.
- Link instructions are split into themed steps; the verification code remains prominent and private, with a ten-minute expiry warning.
- Token input is not logged, is encrypted before saving, and is never printed in the success response. Restart is required before the bot starts with the new token. Remote command output is captured and formatted as a `diff` code block with Discord and linked-account identity, command text, execution time, semantic output prefixes, and safe chunking for long responses.

### Updater

- Implemented: `/sc update download` and `/sc update token` use `servercore.admin`; legacy `/scupdate`, `/supdate`, and `/settoken` remain available. The existing `/sc update auto` route remains unchanged.
- Manual downloads retain the asynchronous start/completion lifecycle. Feedback identifies the public release or source host and confirms when a package is staged for the next restart. Failures are logged in detail while player-facing errors stay generic.
- Public release downloads remain unauthenticated and distinct from background GitHub Actions artifact updates, which still require the configured PAT.

## Implementation sequence

Work in small, independently testable steps. Do not mass-rename every command or rewrite all output strings in a single pass.

1. **Command infrastructure — implemented locally:** `ScChat` provides Terraria chat-tag helpers, and the `/sc` dispatcher supports longest-prefix route matching, aliases, and route-level permission checks.
2. **General module — implemented locally:** help, Discord status, and auto-update use the router and themed output. The shared command registration uses TShock's no-permission constructor overload; each route owns its permission requirement. Build/test validation is still pending.
3. **Economy — implemented locally:** compact `eco` routes (`bal`, `pay`, `lb`, `admin`) use shared handlers, themed output, and the existing permission nodes. Longer route spellings remain aliases. Build/test validation is still pending.
4. **Shop — implemented locally:** public list/info/buy and admin actions use separate canonical routes; legacy `/shop` syntax remains registered. Build/test validation is pending.
5. **Groups and permissions — implemented locally:** group grant/revoke/list and permission find/list use canonical routes, preserve legacy commands and permission nodes, and use themed output. Build/test validation is pending.
6. **Operations — implemented locally:** run/tasks/broadcast use canonical routes, preserve legacy commands and permission nodes, and report queued command counts accurately. Build/test validation is pending.
7. **Moderation — implemented locally:** ban search and UUID/IP matching use canonical routes, preserve legacy commands and permissions, and use themed output.
8. **Discord and updater — implemented locally:** link/token/status and update/download/token use canonical routes, preserve legacy commands and permissions, theme player output, and keep credential arguments out of command logs.
9. **Final audit — documentation and static route review implemented locally:** README and developer docs are updated; a combined-module route-registration test was added; static review found no duplicate canonical/alias paths. Automated test/build execution, live TShock command-collision checks, and CI remain pending.

### Final audit

- README now documents the canonical `/sc` routes, permissions, legacy shortcuts, Discord output format, and updater flows. `DEVELOPER.md` documents router registration, route permission checks, credential logging behavior, Discord output capture/formatting, threading, and validation commands.
- Added an integration-level route registration test that registers every module into one router and checks representative routes. Added router tests for root/module help generation, rejection of nested help contexts, canonical alias mapping, and secondary permission filtering. These tests are intended to catch route collisions and help-registry regressions when the test suite runs.
- Static source scan found 79 normalized route paths (canonical paths plus aliases), all unique. `git diff --check` is run on the final documentation/code changes.
- No new standalone TShock command names were introduced beyond the shared `/sc` entry point and its `/servercore` alias; existing legacy registrations remain. Static scan found 25 standalone TShock command names/aliases in ServerCore with no internal duplicates. A live collision check against commands supplied by other installed plugins still requires the actual TShock server registry.
- Automated tests/build and the GitHub Actions workflow have not been run for this local branch: the Cloud Shell environment has no .NET SDK, and the branch has not been pushed or opened as a pull request. Permission behavior has source/test coverage but has not been re-verified on a running server.

## Validation checklist

For every module:

- Canonical route invokes the same handler as its shortcut.
- Existing aliases continue to work unless explicitly documented as deprecated.
- Unauthorized players cannot access the canonical route or any alias.
- No token or other sensitive argument is written to command logs.
- Output uses only the ServerCore style helper where intended.
- TShock and third-party output remains untouched.
- Invalid syntax displays the canonical usage string and relevant shortcut where helpful.
- Tests cover argument routing, alias equivalence, permission gates, and output formatting.
