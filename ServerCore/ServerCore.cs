using System.Collections.Concurrent;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;
using ServerCore.Economy;
using ServerCore.Permissions;
using ServerCore.Groups;
using ServerCore.Updater;
using ServerCore.Discord;
using ServerCore.Operations;
using ServerCore.Moderation;

namespace ServerCore
{
    [ApiVersion(2, 1)]
    public class ServerCore : TerrariaPlugin
    {
        public override string Name => "ServerCore";
        public override string Author => "deitzu";
        public override string Description => "Server-side economy, permissions, moderation, operations, and Discord utilities.";
        public override Version Version => new Version(1, 0, 5);

        private static readonly ConcurrentQueue<Action> _nextTickQueue = new ConcurrentQueue<Action>();

        public ServerCore(Main game) : base(game)
        {
        }

        public override void Initialize()
        {
            TShock.Log.ConsoleInfo("ServerCore: Starting module initialization...");
            try
            {
                EncryptionHelper.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: EncryptionHelper initialized.");

                EcoShopModule.Initialize(TShock.DB);
                TShock.Log.ConsoleInfo("ServerCore: EcoShopModule initialized.");

                UpdateModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: UpdateModule initialized.");

                FindPermsModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: FindPermsModule initialized.");

                EasyGroupModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: EasyGroupModule initialized.");

                OperationCommands.RegisterCommandRoutes(HelpModule.Router);
                BanCommands.RegisterCommandRoutes(HelpModule.Router);
                DiscordModule.RegisterCommandRoutes(HelpModule.Router);
                UpdateModule.RegisterCommandRoutes(HelpModule.Router);

                HelpModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: HelpModule initialized.");

                TShock.Log.ConsoleInfo("ServerCore: Starting DiscordModule...");
                DiscordModule.Initialize();

                TShock.Log.ConsoleInfo("ServerCore: Initializing TaskRunner...");
                TaskRunner.Initialize();

                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.MultiRun, "run") { DoLog = false });
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.Send, "send"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.ListTasks, "tasks"));

                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.BanSearch, "bansearch"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.UuidMatch, "uuidmatch"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.IpMatch, "ipmatch"));

                PlayerHooks.PlayerPostLogin += OnPlayerPostLogin;
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Fatal error during initialization: {ex}");
            }

            ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);
        }

        private void OnPlayerPostLogin(PlayerPostLoginEventArgs args)
        {
            AltDetection.OnJoin(args.Player);
        }

        public static void NextTick(Action action)
        {
            _nextTickQueue.Enqueue(action);
        }

        private void OnGameUpdate(EventArgs args)
        {
            // Limit work per tick.
            int processed = 0;
            while (processed < 5 && _nextTickQueue.TryDequeue(out Action? action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore: Error in NextTick action: {ex}");
                }
                processed++;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PlayerHooks.PlayerPostLogin -= OnPlayerPostLogin;
                ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
                UpdateModule.Dispose();
                TaskRunner.Dispose();
                DiscordModule.Shutdown().Wait();
                while (_nextTickQueue.TryDequeue(out _)) { }
            }
            base.Dispose(disposing);
        }
    }
}
