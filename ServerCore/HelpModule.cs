using TShockAPI;

namespace ServerCore
{
    public static class HelpModule
    {
        internal static ScCommandRouter Router { get; } = new();

        internal static void RegisterCommandRoutes(ScCommandRouter router)
        {
            router.Register(
                "",
                "servercore.help",
                "/sc help",
                ShowHelp,
                helpText: "Show the ServerCore command list.",
                isHelpGroup: true);

            router.Register(
                "update auto",
                "servercore.help",
                "/sc update auto <on|off>",
                HandleAutoUpdateRoute,
                helpText: "Enable or disable automatic background update checks. Requires servercore.admin.",
                additionalPermission: "servercore.admin",
                aliases: new[] { "update autoupdate", "autoupdate" });
        }

        public static void Initialize()
        {
            RegisterCommandRoutes(Router);

            // The shared entry point is not logged because token-setting routes accept secrets.
            // Legacy token commands also keep their own DoLog=false registrations.
            Commands.ChatCommands.Add(new Command(Router.Dispatch, "servercore", "sc")
            {
                HelpText = "ServerCore help. Use /sc help or /sc <module> help.",
                DoLog = false
            });
        }

        private static void ShowHelp(TSPlayer player, IReadOnlyList<string> arguments) =>
            ShowContextHelp(player, Array.Empty<string>());

        internal static void ShowContextHelp(TSPlayer player, IReadOnlyList<string> prefix)
        {
            IReadOnlyList<ScCommandRouter.RouteHelp> entries =
                Router.GetHelpEntries(prefix, player.HasPermission);

            string title = prefix.Count == 0
                ? "Command Help"
                : $"{GetContextTitle(prefix)} Help";

            ScChat.SendHeader(player, title);

            if (entries.Count == 0)
            {
                ScChat.SendWarning(player, "No commands are available in this section.");
                return;
            }

            if (prefix.Count == 0)
            {
                foreach (var section in entries
                    .GroupBy(entry => GetSectionTitle(entry.Path))
                    .OrderBy(group => GetSectionOrder(group.Key)))
                {
                    player.SendInfoMessage(ScChat.Section(section.Key));

                    foreach (var entry in section)
                        player.SendInfoMessage(ScChat.Command(entry.Usage, entry.Description));
                }

                player.SendInfoMessage(ScChat.Field("More", "Use /sc <module> help for module-specific commands."));
                return;
            }

            foreach (var entry in entries)
                player.SendInfoMessage(ScChat.Command(entry.Usage, entry.Description));

            player.SendInfoMessage(ScChat.Field("All commands", "/sc help"));
        }

        internal static void ShowUnknownAction(
            TSPlayer player,
            IReadOnlyList<string> prefix,
            IReadOnlyList<string> arguments,
            string label)
        {
            if (prefix.Count > 1)
            {
                string moduleHelp = $"/sc {prefix[0]} help";
                if (arguments.Count == 0)
                    ScChat.SendError(player, $"Use {moduleHelp} to view the available commands.");
                else
                    ScChat.SendError(player, $"Unknown {label} action '{arguments[0]}'. Use {moduleHelp}.");
                return;
            }

            ShowContextHelp(player, prefix);

            if (arguments.Count > 0)
                ScChat.SendError(player, $"Unknown {label} action '{arguments[0]}'.");
        }

        private static string GetContextTitle(IReadOnlyList<string> prefix)
        {
            string module = prefix[0].ToLowerInvariant();

            return module switch
            {
                "eco" or "economy" => "Economy",
                "shop" => "Rank Shop",
                "groups" => "Group Permissions",
                "perms" or "permissions" => "Permission Lookup",
                "ops" or "operations" => "Server Operations",
                "mod" or "moderation" => "Moderation Tools",
                "discord" => "Discord",
                "update" or "autoupdate" => "Updater",
                _ => module
            };
        }

        private static string GetSectionTitle(string path)
        {
            string module = path.Split(' ', 2)[0].ToLowerInvariant();

            return module switch
            {
                "eco" => "Economy",
                "shop" => "Rank Shop",
                "groups" => "Group Permissions",
                "perms" or "permissions" => "Permissions",
                "ops" or "operations" => "Operations",
                "mod" or "moderation" => "Moderation",
                "discord" => "Discord",
                "update" => "Updater",
                _ => "General"
            };
        }

        private static int GetSectionOrder(string title) =>
            title switch
            {
                "Economy" => 0,
                "Rank Shop" => 1,
                "Group Permissions" => 2,
                "Permissions" => 3,
                "Operations" => 4,
                "Moderation" => 5,
                "Discord" => 6,
                "Updater" => 7,
                _ => 8
            };

        private static void HandleAutoUpdateRoute(TSPlayer player, IReadOnlyList<string> arguments)
        {
            if (arguments.Count != 1)
            {
                ScChat.SendError(player, "Syntax: /sc update auto <on|off>");
                return;
            }

            string toggle = arguments[0].ToLowerInvariant();
            if (toggle == "on" || toggle == "true")
            {
                Economy.EcoShopModule.Config.AutoUpdate = true;
                Economy.EcoShopModule.Config.Write();
                ScChat.SendSuccess(player, "Automatic updates enabled.");
            }
            else if (toggle == "off" || toggle == "false")
            {
                Economy.EcoShopModule.Config.AutoUpdate = false;
                Economy.EcoShopModule.Config.Write();
                ScChat.SendWarning(player, "Automatic updates disabled.");
            }
            else
            {
                ScChat.SendError(player, "Syntax: /sc update auto <on|off>");
            }
        }
    }
}
