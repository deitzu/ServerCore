using System.Collections.Concurrent;
using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using ServerCore.Economy;
using ServerCore.Permissions;
using ServerCore.Groups;
using ServerCore.Updater;
using ServerCore.Discord;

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
            // Initialize Modules
            EncryptionHelper.Initialize(); // Must be first for key loading
            UpdateModule.Initialize(); 
            EcoShopModule.Initialize(TShock.DB);
            FindPermsModule.Initialize();
            EasyGroupModule.Initialize();
            HelpModule.Initialize();
            DiscordModule.Initialize();

            ServerApi.Hooks.GameUpdate.Register(this, OnGameUpdate);
        }

        public static void NextTick(Action action)
        {
            _nextTickQueue.Enqueue(action);
        }

        private void OnGameUpdate(EventArgs args)
        {
            while (_nextTickQueue.TryDequeue(out Action? action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore: Error in NextTick action: {ex}");
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ServerApi.Hooks.GameUpdate.Deregister(this, OnGameUpdate);
                DiscordModule.Shutdown().Wait();
            }
            base.Dispose(disposing);
        }
    }
}
