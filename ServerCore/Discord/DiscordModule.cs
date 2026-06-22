using Discord;
using Discord.WebSocket;
using TShockAPI;
using ServerCore.Economy;
using System.Threading.Tasks;

namespace ServerCore.Discord
{
    public static class DiscordModule
    {
        private static DiscordSocketClient? _client;
        private static string _decryptedToken = "";

        public static void Initialize()
        {
            TShock.Log.ConsoleInfo("ServerCore (Discord): Initializing module...");
            // Always Register In-Game Commands first
            TShockAPI.Commands.ChatCommands.Add(new Command("servercore.user", LinkCommand, "link")
            {
                HelpText = "Generates a code to link your Discord account."
            });

            TShockAPI.Commands.ChatCommands.Add(new Command("servercore.admin", SetDiscordTokenCommand, "setdiscordtoken")
            {
                HelpText = "Sets and encrypts the Discord bot token."
            });

            if (!EcoShopModule.Config.DiscordEnabled)
            {
                TShock.Log.ConsoleInfo("ServerCore (Discord): Module disabled in config.");
                return;
            }

            _decryptedToken = EncryptionHelper.Decrypt(EcoShopModule.Config.DiscordToken);
            if (string.IsNullOrEmpty(_decryptedToken))
            {
                TShock.Log.Error("ServerCore (Discord): Decrypted token is empty. Bot will not start.");
                return;
            }

            TShock.Log.ConsoleInfo("ServerCore (Discord): Starting background connection task...");
            // Start the bot in a background task to avoid blocking and capture errors
            Task.Run(async () =>
            {
                try
                {
                    _client = new DiscordSocketClient(new DiscordSocketConfig
                    {
                        GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent | GatewayIntents.DirectMessages
                    });

                    _client.Log += LogAsync;
                    _client.Ready += ReadyAsync;
                    _client.MessageReceived += MessageReceivedAsync;

                    TShock.Log.ConsoleInfo("ServerCore (Discord): Logging in...");
                    await _client.LoginAsync(TokenType.Bot, _decryptedToken);
                    await _client.StartAsync();
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Fatal background task error: {ex}");
                }
            });
        }

        public static async Task Shutdown()
        {
            if (_client != null)
            {
                await _client.StopAsync();
                await _client.LogoutAsync();
            }
        }

        private static Task LogAsync(LogMessage log)
        {
            TShock.Log.Info($"ServerCore (Discord): {log.Message}");
            return Task.CompletedTask;
        }

        private static Task ReadyAsync()
        {
            TShock.Log.Info("ServerCore: Discord bot is ready.");
            return Task.CompletedTask;
        }

        private static async Task MessageReceivedAsync(SocketMessage message)
        {
            if (message.Author.IsBot) return;

            // DEBUG LOG: See every message from every channel
            TShock.Log.Info($"ServerCore (Discord Debug): Bot sees message from {message.Author.Username} in channel {message.Channel.Name} (ID: {message.Channel.Id}) with content: {message.Content}");

            // Handle Direct Messages for Linking
            if (message.Channel is IDMChannel)
            {
                TShock.Log.Info($"ServerCore (Discord DM): Received DM from {message.Author.Username}");
                if (message.Content.StartsWith("!link "))
                {
                    await HandleLinkCode(message);
                }
                return;
            }

            // Handle Channel Commands
            if (message.Channel.Id == EcoShopModule.Config.DiscordChannelId)
            {
                if (message.Content.StartsWith(EcoShopModule.Config.DiscordCommandPrefix))
                {
                    TShock.Log.Info($"ServerCore (Discord): Executing command from {message.Author.Username}: {message.Content}");
                    await HandleDiscordCommand(message);
                }
            }
            else
            {
                // Optional: Log received messages in other channels if prefix is detected to help debug ID issues
                if (message.Content.StartsWith(EcoShopModule.Config.DiscordCommandPrefix))
                {
                    TShock.Log.Info($"ServerCore (Discord): Prefix detected in wrong channel. Channel ID: {message.Channel.Id}, Configured: {EcoShopModule.Config.DiscordChannelId}");
                }
            }
        }

        private static async Task HandleLinkCode(SocketMessage message)
        {
            string code = message.Content.Substring(6).Trim();
            int accountId = EcoShopModule.DB.GetAccountByCode(code);

            if (accountId == -1)
            {
                await message.Channel.SendMessageAsync(":x: Invalid or expired link code.");
                return;
            }

            EcoShopModule.DB.LinkAccount(message.Author.Id, accountId);
            EcoShopModule.DB.RemoveVerificationCode(accountId);
            await message.Channel.SendMessageAsync(":white_check_mark: Your Discord account has been successfully linked to your TShock account!");
        }

        private static async Task HandleDiscordCommand(SocketMessage message)
        {
            int accountId = EcoShopModule.DB.GetLinkedAccount(message.Author.Id);
            if (accountId == -1)
            {
                await message.Channel.SendMessageAsync(":x: Your Discord account is not linked. Use `/link` in-game to start.");
                return;
            }

            var user = TShock.UserAccounts.GetUserAccountByID(accountId);
            if (user == null)
            {
                await message.Channel.SendMessageAsync(":x: Linked TShock account not found.");
                return;
            }

            string commandText = message.Content.Substring(EcoShopModule.Config.DiscordCommandPrefix.Length);
            
            // Execute command using virtual player
            var discordPlayer = new DiscordPlayer(user.Name, user, message.Channel);
            
            // Execute on main thread to be safe with TShock/Terraria
            ServerCore.NextTick(() =>
            {
                try
                {
                    if (!TShockAPI.Commands.HandleCommand(discordPlayer, "/" + commandText))
                    {
                        message.Channel.SendMessageAsync(":question: Command not found or execution failed.").Wait();
                    }
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Command error: {ex}");
                }
            });
        }

        private static void LinkCommand(CommandArgs args)
        {
            if (args.Player.Account == null)
            {
                args.Player.SendErrorMessage("You must be logged in to link your account.");
                return;
            }

            string code = new Random().Next(100000, 999999).ToString();
            EcoShopModule.DB.SetVerificationCode(args.Player.Account.ID, code, DateTime.UtcNow.AddMinutes(10));

            args.Player.SendSuccessMessage($"Your link code is: [c/FFFF00:{code}]");
            args.Player.SendInfoMessage("Send this code to the Discord bot using: `!link <code>` in DMs.");
            args.Player.SendInfoMessage("This code will expire in 10 minutes.");
        }

        private static void SetDiscordTokenCommand(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /setdiscordtoken <token>");
                return;
            }

            string token = args.Parameters[0];
            EcoShopModule.Config.DiscordToken = EncryptionHelper.Encrypt(token);
            EcoShopModule.Config.DiscordEnabled = true;
            EcoShopModule.Config.Write();
            args.Player.SendSuccessMessage("Discord token set and encrypted. Please restart the server to start the bot.");
        }
    }
}
