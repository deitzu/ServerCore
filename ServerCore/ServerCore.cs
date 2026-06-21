using Terraria;
using TerrariaApi.Server;
using TShockAPI;
using ServerCore.Economy;
using ServerCore.Permissions;
using ServerCore.Groups;
using ServerCore.Updater;

namespace ServerCore
{
    [ApiVersion(2, 1)]
    public class ServerCore : TerrariaPlugin
    {
        public override string Name => "ServerCore";
        public override string Author => "Gemini CLI, darynx";
        public override string Description => "Core server management utilities for Economy, Groups, and Permissions.";
        public override Version Version => new Version(1, 0, 2);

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
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // Cleanup if necessary
            }
            base.Dispose(disposing);
        }
    }
}
