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

            // Move the entire check to a background thread to prevent server lag
            Task.Run(() =>
            {
                try
                {
                    // Check for UUID matches
                    var uuidMatches = TShock.UserAccounts.GetUserAccounts().Where(a => 
                        a.UUID == player.Account.UUID && a.ID != player.Account.ID).ToList();

                    if (uuidMatches.Count > 0)
                    {
                        string names = string.Join(", ", uuidMatches.Select(a => a.Name));
                        string alert = $"Player {player.Name} matches UUID with: {names}";
                        
                        // Send to staff on main thread
                        ServerCore.NextTick(() => {
                            foreach (var p in TShock.Players.Where(p => p != null && p.Active && p.HasPermission("ecoshop.admin.manage")))
                            {
                                p.SendInfoMessage($"[c/FF6600:ServerCore Security:] {alert}");
                            }
                        });
                        LogService.Log(LogCategory.Security, alert);
                    }

                    // Check for IP matches
                    var ipMatches = TShock.UserAccounts.GetUserAccounts().Where(a => 
                        a.KnownIps != null && a.KnownIps.Contains(player.IP) && a.ID != player.Account.ID).ToList();

                    if (ipMatches.Count > 0)
                    {
                        string names = string.Join(", ", ipMatches.Select(a => a.Name));
                        string alert = $"Player {player.Name} matches IP with: {names}";
                        TShock.Log.ConsoleInfo($"ServerCore: {alert}");
                        
                        // Send to staff on main thread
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
