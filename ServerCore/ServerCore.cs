using System.Collections.Concurrent;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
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
        public override string Author => "Gemini CLI, darynx";
        public override string Description => "Core server management utilities for Economy, Groups, and Permissions.";
        public override Version Version => new Version(1, 0, 4);

        private static readonly ConcurrentQueue<Action> _nextTickQueue = new ConcurrentQueue<Action>();

        public ServerCore(Main game) : base(game)
        {
        }

        public override void Initialize()
        {
            Console.WriteLine("======================================");
            Console.WriteLine("SERVERCORE IS LOADING NOW");
            Console.WriteLine("======================================");
            TShock.Log.ConsoleInfo("ServerCore: Starting module initialization...");
            try
            {
                // Initialize Modules
                EncryptionHelper.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: EncryptionHelper initialized.");
                
                UpdateModule.Initialize(); 
                TShock.Log.ConsoleInfo("ServerCore: UpdateModule initialized.");
                
                EcoShopModule.Initialize(TShock.DB);
                TShock.Log.ConsoleInfo("ServerCore: EcoShopModule initialized.");
                
                FindPermsModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: FindPermsModule initialized.");
                
                EasyGroupModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: EasyGroupModule initialized.");
                
                HelpModule.Initialize();
                TShock.Log.ConsoleInfo("ServerCore: HelpModule initialized.");
                
                // TShock.Log.ConsoleInfo("ServerCore: Starting DiscordModule...");
                // DiscordModule.Initialize();

                TShock.Log.ConsoleInfo("ServerCore: Initializing TaskRunner...");
                TaskRunner.Initialize();

                // Register Operations Commands
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.MultiRun, "run") { DoLog = false });
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.Send, "send"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", OperationCommands.ListTasks, "tasks"));

                // Register Moderation Commands
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.BanSearch, "bansearch"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.UuidMatch, "uuidmatch"));
                TShockAPI.Commands.ChatCommands.Add(new Command("ecoshop.admin.manage", BanCommands.IpMatch, "ipmatch"));

                // ServerApi.Hooks.NetGreetPlayer.Register(this, (args) => AltDetection.OnJoin(TShock.Players[args.Who]));
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore: Fatal error during initialization: {ex}");
            }

            ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);
        }

        public static void NextTick(Action action)
        {
            _nextTickQueue.Enqueue(action);
        }

        private void OnGameUpdate(EventArgs args)
        {
            // Process up to 5 commands per tick to avoid lag spikes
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
                ServerApi.Hooks.NetGreetPlayer.Deregister(this, (args) => AltDetection.OnJoin(TShock.Players[args.Who]));
                ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
                DiscordModule.Shutdown().Wait();
            }
            base.Dispose(disposing);
        }
    }
}
