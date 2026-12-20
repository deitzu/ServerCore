using Discord;
using Discord.WebSocket;
using TShockAPI;
using ServerCore.Economy;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace ServerCore.Discord
{
    public static class DiscordModule
    {
        private static DiscordSocketClient? _client;
        private static string _decryptedToken = "";
        private static readonly ConcurrentDictionary<ulong, SemaphoreSlim> _channelSendLocks = new();
        private static readonly object _statusLock = new();
        private static DateTimeOffset? _lastConnectedAt;
        private static DateTimeOffset? _lastDisconnectedAt;
        private static DateTimeOffset? _lastReadyAt;
        private static int? _lastLatencyMs;
        private static string _lastDisconnectDetails = "none";
        private static ulong _lastCommandMessageId;
        private static DateTimeOffset? _lastCommandReceivedAt;
        private static DateTimeOffset? _lastCommandStartedAt;
        private static DateTimeOffset? _lastCommandCompletedAt;
        private static string _lastCommandName = "none";
        private static TimeSpan? _lastCommandQueueDelay;
        private static TimeSpan? _lastCommandExecutionTime;
        private static bool _shutdownRequested;

        public static DiscordSocketClient? GetClient() => _client;

        public static string[] GetStatusLines()
        {
            var client = _client;
            DateTimeOffset? connectedAt;
            DateTimeOffset? disconnectedAt;
            DateTimeOffset? readyAt;
            int? latencyMs;
            string disconnectDetails;
            DateTimeOffset? commandReceivedAt;
            DateTimeOffset? commandStartedAt;
            DateTimeOffset? commandCompletedAt;
            string commandName;
            TimeSpan? queueDelay;
            TimeSpan? executionTime;

            lock (_statusLock)
            {
                connectedAt = _lastConnectedAt;
                disconnectedAt = _lastDisconnectedAt;
                readyAt = _lastReadyAt;
                latencyMs = _lastLatencyMs;
                disconnectDetails = _lastDisconnectDetails;
                commandReceivedAt = _lastCommandReceivedAt;
                commandStartedAt = _lastCommandStartedAt;
                commandCompletedAt = _lastCommandCompletedAt;
                commandName = _lastCommandName;
                queueDelay = _lastCommandQueueDelay;
                executionTime = _lastCommandExecutionTime;
            }

            static string FormatTime(DateTimeOffset? value) =>
                value?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "never";

            var connectionState = client?.ConnectionState.ToString() ?? "Not initialized";
            var isReady = client?.ConnectionState == global::Discord.ConnectionState.Connected &&
                          readyAt.HasValue && (!connectedAt.HasValue || readyAt.Value >= connectedAt.Value);
            var readyState = isReady ? $"yes (since {FormatTime(readyAt)})" : $"no (last Ready: {FormatTime(readyAt)})";
            var latency = latencyMs.HasValue ? $"{latencyMs.Value} ms" : "not available yet";
            var commandState = commandReceivedAt.HasValue
                ? $"{commandName}; received {FormatTime(commandReceivedAt)}, " +
                  (commandStartedAt.HasValue ? $"game queue {(queueDelay?.TotalMilliseconds ?? 0):F0} ms" : "still waiting for game thread") +
                  (commandCompletedAt.HasValue ? $", execution {(executionTime?.TotalMilliseconds ?? 0):F0} ms" : ", not completed")
                : "none";

            return new[]
            {
                $"Discord gateway: {connectionState}.",
                $"Discord ready: {readyState}.",
                $"Gateway latency: {latency}.",
                $"Last connected: {FormatTime(connectedAt)}; last disconnected: {FormatTime(disconnectedAt)}.",
                $"Last disconnect: {disconnectDetails}",
                $"Last Discord command: {commandState}."
            };
        }

        public static void Initialize()
        {
            lock (_statusLock)
                _shutdownRequested = false;

            TShock.Log.ConsoleInfo("ServerCore (Discord): Initializing module...");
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
            Task.Run(async () =>
            {
                try
                {
                    _client = new DiscordSocketClient(new DiscordSocketConfig
                    {
                        GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildMessages |
                                         GatewayIntents.DirectMessages | GatewayIntents.MessageContent
                    });

                    _client.Log += LogAsync;
                    _client.Connected += ConnectedAsync;
                    _client.Disconnected += DisconnectedAsync;
                    _client.LatencyUpdated += LatencyUpdatedAsync;
                    _client.Ready += ReadyAsync;
                    _client.MessageReceived += MessageReceivedAsync;

                    TShock.Log.ConsoleInfo("ServerCore (Discord): Logging in...");
                    await _client.LoginAsync(TokenType.Bot, _decryptedToken);
                    await _client.StartAsync();
                }
                catch (Exception ex)
                {
                    lock (_statusLock)
                        _lastDisconnectDetails = $"Startup error: {ex.GetBaseException().Message}";

                    TShock.Log.Error($"ServerCore (Discord): Fatal background task error: {ex}");
                }
            });
        }

        public static async Task Shutdown()
        {
            lock (_statusLock)
                _shutdownRequested = true;

            if (_client != null)
            {
                await _client.StopAsync();
                await _client.LogoutAsync();
            }
        }

        private static Task LogAsync(LogMessage log)
        {
            var details = $"ServerCore (Discord): [{log.Severity}] {log.Source}: {log.Message}";
            if (log.Exception != null)
                details += Environment.NewLine + log.Exception;

            if (log.Severity <= LogSeverity.Warning)
                TShock.Log.Error(details);
            else
                TShock.Log.Info(details);

            return Task.CompletedTask;
        }

        private static Task ConnectedAsync()
        {
            lock (_statusLock)
                _lastConnectedAt = DateTimeOffset.UtcNow;

            TShock.Log.Info("ServerCore (Discord): Gateway connected.");
            return Task.CompletedTask;
        }

        private static Task DisconnectedAsync(Exception? exception)
        {
            bool shutdownRequested;
            string details = exception?.GetBaseException().Message ?? "No exception details were provided.";

            lock (_statusLock)
            {
                _lastDisconnectedAt = DateTimeOffset.UtcNow;
                shutdownRequested = _shutdownRequested;
                _lastDisconnectDetails = shutdownRequested ? "Shutdown requested." : details;
            }

            if (shutdownRequested)
                TShock.Log.Info("ServerCore (Discord): Gateway disconnected during shutdown.");
            else
                TShock.Log.Error($"ServerCore (Discord): Gateway disconnected. {details}" +
                                 (exception == null ? "" : Environment.NewLine + exception));

            return Task.CompletedTask;
        }

        private static Task LatencyUpdatedAsync(int oldLatency, int newLatency)
        {
            lock (_statusLock)
                _lastLatencyMs = newLatency;

            return Task.CompletedTask;
        }

        private static Task ReadyAsync()
        {
            lock (_statusLock)
                _lastReadyAt = DateTimeOffset.UtcNow;

            TShock.Log.Info("ServerCore: Discord bot is ready.");
            return Task.CompletedTask;
        }

        private static async Task MessageReceivedAsync(SocketMessage message)
        {
            if (message.Author.IsBot) return;

            if (message.Channel is IDMChannel)
            {
                if (message.Content.StartsWith("!link "))
                {
                    await HandleLinkCode(message);
                }
                return;
            }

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
            var receivedAt = Stopwatch.GetTimestamp();
            var receivedAtUtc = DateTimeOffset.UtcNow;
            var gatewayAge = receivedAtUtc - message.Timestamp;

            lock (_statusLock)
            {
                _lastCommandMessageId = message.Id;
                _lastCommandReceivedAt = receivedAtUtc;
                _lastCommandStartedAt = null;
                _lastCommandCompletedAt = null;
                _lastCommandName = "pending";
                _lastCommandQueueDelay = null;
                _lastCommandExecutionTime = null;
            }

            TShock.Log.Info(
                $"ServerCore (Discord): Command message received from {message.Author.Username}; " +
                $"gateway age={gatewayAge.TotalMilliseconds:F0}ms. Queuing on the game thread.");

            ServerCore.NextTick(() =>
            {
                var queueDelay = Stopwatch.GetElapsedTime(receivedAt);
                var executionStarted = Stopwatch.GetTimestamp();
                var prefix = EcoShopModule.Config.DiscordCommandPrefix;
                var commandText = message.Content.Substring(prefix.Length).Trim();
                var command = "/" + commandText;
                var commandName = commandText.Split(' ', 2)[0];
                DiscordPlayer? discordPlayer = null;
                var fallbackOutput = new List<DiscordOutputEntry>();

                lock (_statusLock)
                {
                    if (_lastCommandMessageId == message.Id)
                    {
                        _lastCommandStartedAt = DateTimeOffset.UtcNow;
                        _lastCommandQueueDelay = queueDelay;
                    }
                }

                try
                {
                    int accountId = EcoShopModule.DB.GetLinkedAccount(message.Author.Id);
                    if (accountId == -1)
                    {
                        fallbackOutput.Add(new DiscordOutputEntry(
                            DiscordOutputKind.Error,
                            "Your Discord account is not linked. Use /link in-game to start."));
                        return;
                    }

                    var user = TShock.UserAccounts.GetUserAccountByID(accountId);
                    if (user == null)
                    {
                        fallbackOutput.Add(new DiscordOutputEntry(
                            DiscordOutputKind.Error,
                            "Linked TShock account not found."));
                        return;
                    }

                    discordPlayer = new DiscordPlayer(user.Name, user, message.Channel);

                    if (!TShockAPI.Commands.HandleCommand(discordPlayer, command))
                        discordPlayer.SendErrorMessage("Command not found or execution failed.");
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Command error: {ex}");
                    if (discordPlayer != null)
                        discordPlayer.SendErrorMessage("Command execution failed.");
                    else
                        fallbackOutput.Add(new DiscordOutputEntry(
                            DiscordOutputKind.Error,
                            "Command execution failed."));
                }
                finally
                {
                    var executionTime = Stopwatch.GetElapsedTime(executionStarted);
                    if (discordPlayer != null)
                    {
                        _ = discordPlayer.SendOutputAsync(message.Author.Username, command, executionTime);
                    }
                    else
                    {
                        var messages = DiscordOutputFormatter.FormatCommandOutput(
                            message.Author.Username,
                            command,
                            executionTime,
                            fallbackOutput);

                        _ = SendDiscordMessagesAsync(message.Channel, messages);
                    }

                    lock (_statusLock)
                    {
                        if (_lastCommandMessageId == message.Id)
                        {
                            _lastCommandName = commandName;
                            _lastCommandCompletedAt = DateTimeOffset.UtcNow;
                            _lastCommandQueueDelay = queueDelay;
                            _lastCommandExecutionTime = executionTime;
                        }
                    }

                    TShock.Log.Info(
                        $"ServerCore (Discord): Command '{commandName}' from {message.Author.Username} " +
                        $"gateway age={gatewayAge.TotalMilliseconds:F0}ms, game queue={queueDelay.TotalMilliseconds:F0}ms, " +
                        $"execution={executionTime.TotalMilliseconds:F0}ms.");
                }
            });

            return Task.CompletedTask;
        }

        private static void Reply(SocketMessage message, string content)
        {
            _ = SendDiscordMessageAsync(message.Channel, content);
        }

        internal static async Task SendDiscordMessageAsync(IMessageChannel channel, string content)
        {
            var sendLock = _channelSendLocks.GetOrAdd(channel.Id, static _ => new SemaphoreSlim(1, 1));
            var queuedAt = Stopwatch.GetTimestamp();

            try
            {
                await sendLock.WaitAsync().ConfigureAwait(false);
                var queueWait = Stopwatch.GetElapsedTime(queuedAt);
                var sendStarted = Stopwatch.GetTimestamp();

                try
                {
                    await channel.SendMessageAsync(content).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore (Discord): Failed to send response: {ex}");
                }
                finally
                {
                    var sendTime = Stopwatch.GetElapsedTime(sendStarted);
                    sendLock.Release();

                    if (queueWait > TimeSpan.FromSeconds(1) || sendTime > TimeSpan.FromSeconds(3))
                    {
                        TShock.Log.Info(
                            $"ServerCore (Discord): Outbound message timing for channel {channel.Id}: " +
                            $"queue wait={queueWait.TotalMilliseconds:F0}ms, REST send={sendTime.TotalMilliseconds:F0}ms.");
                    }
                }
            }
            catch (Exception ex)
            {
                TShock.Log.Error($"ServerCore (Discord): Failed before sending response: {ex}");
            }
        }

        internal static async Task SendDiscordMessagesAsync(IMessageChannel channel, IReadOnlyList<string> messages)
        {
            foreach (string message in messages)
                await SendDiscordMessageAsync(channel, message).ConfigureAwait(false);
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
