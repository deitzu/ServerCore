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

        public static DiscordSocketClient? GetClient() => _client;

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
                HelpText = "Sets and encrypts the Discord bot token.",
                DoLog = false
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

            // Handle Direct Messages for Linking
            if (message.Channel is IDMChannel)
            {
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
                    await HandleDiscordCommand(message);
                }
            }
        }

        private static Task HandleLinkCode(SocketMessage message)
        {
            ServerCore.NextTick(() =>
            {
                try
                {
                    string code = message.Content.Substring(6).Trim();
                    int accountId = EcoShopModule.DB.GetAccountByCode(code);

                    if (accountId == -1)
                    {
                        Reply(message, ":x: Invalid or expired link code.");
                        return;
                    }

                    EcoShopModule.DB.LinkAccount(message.Author.Id, accountId);
                    EcoShopModule.DB.RemoveVerificationCode(accountId);
                    Reply(message, ":white_check_mark: Your Discord account has been successfully linked to your TShock account!");
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Account linking failed: {ex}");
                    Reply(message, ":x: Account linking failed. Please try again later.");
                }
            });

            return Task.CompletedTask;
        }

        private static Task HandleDiscordCommand(SocketMessage message)
        {
            ServerCore.NextTick(() =>
            {
                try
                {
                    int accountId = EcoShopModule.DB.GetLinkedAccount(message.Author.Id);
                    if (accountId == -1)
                    {
                        Reply(message, ":x: Your Discord account is not linked. Use `/link` in-game to start.");
                        return;
                    }

                    var user = TShock.UserAccounts.GetUserAccountByID(accountId);
                    if (user == null)
                    {
                        Reply(message, ":x: Linked TShock account not found.");
                        return;
                    }

                    string commandText = message.Content.Substring(EcoShopModule.Config.DiscordCommandPrefix.Length);
                    var discordPlayer = new DiscordPlayer(user.Name, user, message.Channel);

                    if (!TShockAPI.Commands.HandleCommand(discordPlayer, "/" + commandText))
                    {
                        Reply(message, ":question: Command not found or execution failed.");
                    }
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Command error: {ex}");
                    Reply(message, ":x: Command execution failed.");
                }
            });

            return Task.CompletedTask;
        }

        private static void Reply(SocketMessage message, string content)
        {
            _ = SendDiscordMessageAsync(message.Channel, content);
        }

        private static async Task SendDiscordMessageAsync(IMessageChannel channel, string content)
        {
            try
            {
                await channel.SendMessageAsync(content).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore (Discord): Failed to send response: {ex.Message}");
            }
        }

        private static void LinkCommand(CommandArgs args)
        {
            if (args.Player.Account == null)
            {
                args.Player.SendErrorMessage("You must be logged in to link your account.");
                return;
            }

            string code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            EcoShopModule.DB.SetVerificationCode(args.Player.Account.ID, code, DateTime.UtcNow.AddMinutes(10));

            args.Player.SendInfoMessage("--- Discord Account Linking ---");
            args.Player.SendSuccessMessage($"Your unique verification code: [c/FFFF00:{code}]");
            args.Player.SendInfoMessage("Step 1: Join our Discord server.");
            args.Player.SendInfoMessage("Step 2: Find our Server Bot in the member list.");
            args.Player.SendInfoMessage($"Step 3: Send a Direct Message to the bot: [c/00FF00:!link {code}]");
            args.Player.SendInfoMessage("Note: This code is private and will expire in 10 minutes.");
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
