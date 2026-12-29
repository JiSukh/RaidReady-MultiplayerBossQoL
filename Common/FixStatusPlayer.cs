using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RaidReady.Common;

// Prints which fixes loaded when you join a world, so both players can check they match.
public class FixStatusPlayer : ModPlayer
{
    public override void OnEnterWorld()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            return;

        string fixes = string.Join(", ", RaidReady.FixStatus.Select(kv => $"{kv.Key}: {(kv.Value ? "ON" : "FAILED")}"));
        Main.NewText($"[Raid Ready v{Mod.Version}] WotG v{RaidReady.WotGVersion} | {fixes}", new Color(120, 200, 255));

        if (RaidReady.WotGVersion != RaidReady.TestedWotGVersion)
            Main.NewText($"[Raid Ready] Built for WotG v{RaidReady.TestedWotGVersion}. Some fixes may be off.", Color.Orange);
    }
}
