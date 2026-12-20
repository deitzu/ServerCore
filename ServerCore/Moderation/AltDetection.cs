using System;
using System.Linq;
using System.Threading.Tasks;
using TShockAPI;
using TShockAPI.DB;
using ServerCore.Logging;

namespace ServerCore.Moderation
{
    public static class AltDetection
    {
        private sealed record AccountSnapshot(int Id, string Name, string Uuid, string KnownIps);

        public static void OnJoin(TSPlayer player)
        {
            if (player?.Account == null) return;

            // TShock's account manager uses its shared database connection.
            // Read it on the login hook thread, then perform CPU-only matching in the background.
            var accounts = TShock.UserAccounts.GetUserAccounts();
            if (accounts == null) return;

            AccountSnapshot[] accountSnapshot = accounts
                .Select(account => new AccountSnapshot(
                    account.ID,
                    account.Name ?? string.Empty,
                    account.UUID ?? string.Empty,
                    account.KnownIps ?? string.Empty))
                .ToArray();

            string playerUuid = player.Account.UUID;
            string playerIp = player.IP;
            int playerAccountId = player.Account.ID;
            string playerName = player.Name;

            Task.Run(() =>
            {
                try
                {
                    var uuidMatches = accountSnapshot.Where(account =>
                        !string.IsNullOrEmpty(account.Uuid) &&
                        account.Uuid == playerUuid &&
                        account.Id != playerAccountId).ToList();

                    if (uuidMatches.Count > 0)
                    {
                        string names = string.Join(", ", uuidMatches.Select(account => account.Name));
                        string alert = $"Player {playerName} matches UUID with: {names}";

                        ServerCore.NextTick(() =>
                        {
                            foreach (var staff in TShock.Players.Where(p =>
                                p != null && p.Active && p.HasPermission("ecoshop.admin.manage")))
                            {
                                staff.SendInfoMessage($"[c/FF6600:ServerCore Security:] {alert}");
                            }
                        });
                        LogService.Log(LogCategory.Security, alert);
                    }

                    var ipMatches = accountSnapshot.Where(account =>
                        IpUtils.Contains(account.KnownIps, playerIp) &&
                        account.Id != playerAccountId).ToList();

                    if (ipMatches.Count > 0)
                    {
                        string names = string.Join(", ", ipMatches.Select(account => account.Name));
                        string alert = $"Player {playerName} matches IP with: {names}";
                        TShock.Log.ConsoleInfo($"ServerCore: {alert}");

                        ServerCore.NextTick(() =>
                        {
                            foreach (var staff in TShock.Players.Where(p =>
                                p != null && p.Active && p.HasPermission("ecoshop.admin.manage")))
                            {
                                staff.SendInfoMessage($"[c/FF6600:ServerCore Security:] {alert}");
                            }
                        });
                        LogService.Log(LogCategory.Security, alert);
                    }
                }
                catch (Exception ex)
                {
                    TShock.Log.Error($"ServerCore: Alt-Detection error: {ex}");
                }
            });
        }
    }
}
