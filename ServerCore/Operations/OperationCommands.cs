using TShockAPI;
using Terraria;
using System.Linq;

namespace ServerCore.Operations
{
    public static class OperationCommands
    {
        public static void MultiRun(CommandArgs args)
        {
            if (args.Parameters.Count < 1)
            {
                args.Player.SendErrorMessage("Syntax: /sc run <cmd1; cmd2; ...>");
                return;
            }

            string input = string.Join(" ", args.Parameters);
            string[] commands = input.Split(';', StringSplitOptions.RemoveEmptyEntries);

            foreach (string cmd in commands)
            {
                string cleanCmd = cmd.Trim();
                if (string.IsNullOrEmpty(cleanCmd)) continue;
                if (!cleanCmd.StartsWith("/")) cleanCmd = "/" + cleanCmd;
                
                ServerCore.NextTick(() => {
                    TShockAPI.Commands.HandleCommand(args.Player, cleanCmd);
                });
            }
            args.Player.SendSuccessMessage($"Executed {commands.Length} commands.");
        }
        
        public static void Send(CommandArgs args)
        {
            if (args.Parameters.Count < 2)
            {
                args.Player.SendErrorMessage("Syntax: /send <r,g,b> <message>");
                return;
            }

            string[] colors = args.Parameters[0].Split(',');
            if (colors.Length != 3 || 
                !byte.TryParse(colors[0].Trim(), out byte r) || 
                !byte.TryParse(colors[1].Trim(), out byte g) || 
                !byte.TryParse(colors[2].Trim(), out byte b))
            {
                args.Player.SendErrorMessage("Invalid color format. Use: 255,255,255");
                return;
            }

            string message = string.Join(" ", args.Parameters.Skip(1));
            TShock.Utils.Broadcast(message, r, g, b);
        }
    }
}
