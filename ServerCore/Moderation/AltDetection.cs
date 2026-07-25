using System;
using System.Linq;
using System.Threading.Tasks;
using TShockAPI;
using ServerCore.Logging;

namespace ServerCore.Moderation
{
    public static class AltDetection
    {
        public static void OnJoin(TSPlayer player)
        {
            if (player == null || player.Account == null) return;

            // Capture data locally to ensure it exists if the player disconnects during scan
            string playerUuid = player.Account.UUID;
            string playerIp = player.IP;
            int playerAccountId = player.Account.ID;
            string playerName = player.Name;

            // Move the entire check to a background thread to prevent server lag
            Task.Run(() =>
            {
                try
                {
                    var allAccounts = TShock.UserAccounts.GetUserAccounts();
                    if (allAccounts == null) return;

                    // Check for UUID matches with safety
                    var uuidMatches = allAccounts.Where(a => 
                        a != null && 
                        !string.IsNullOrEmpty(a.UUID) && 
                        a.UUID == playerUuid && 
                        a.ID != playerAccountId).ToList();

                    if (uuidMatches.Count > 0)
                    {
                        string names = string.Join(", ", uuidMatches.Select(a => a.Name));
                        string alert = $"Player {playerName} matches UUID with: {names}";
                        
                        ServerCore.NextTick(() => {
                            foreach (var p in TShock.Players.Where(p => p != null && p.Active && p.HasPermission("ecoshop.admin.manage")))
                            {
                                p.SendInfoMessage($"[c/FF6600:ServerCore Security:] {alert}");
                            }
                        });
                        LogService.Log(LogCategory.Security, alert);
                    }

                    // Check for IP matches with safety
                    var ipMatches = allAccounts.Where(a => 
                        a != null && 
                        a.KnownIps != null && 
                        a.KnownIps.Contains(playerIp) && 
                        a.ID != playerAccountId).ToList();

                    if (ipMatches.Count > 0)
                    {
                        string names = string.Join(", ", ipMatches.Select(a => a.Name));
                        string alert = $"Player {playerName} matches IP with: {names}";
                        TShock.Log.ConsoleInfo($"ServerCore: {alert}");
                        
                        ServerCore.NextTick(() => {
                            foreach (var p in TShock.Players.Where(p => p != null && p.Active && p.HasPermission("ecoshop.admin.manage")))
                            {
                                p.SendInfoMessage($"[c/FF6600:ServerCore Security:] {alert}");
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
