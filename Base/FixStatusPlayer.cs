using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RaidReady.Base;

// Prints which fixes loaded when you join a world, so both players can check they match.
public class FixStatusPlayer : ModPlayer
{
    public override void OnEnterWorld()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            return;

        string addons = "";
        foreach ((string mod, string name, Version tested) in RaidReady.AddonMods)
        {
            if (!ModLoader.TryGetMod(mod, out Mod other))
                continue;
            addons += $" | {name} v{other.Version}";
            if (other.Version != tested)
                Main.NewText($"[Raid Ready] Built for {name} v{tested}. Some fixes may be off.", Color.Orange);
        }

        string fixes = string.Join(", ", RaidReady.FixStatus.Select(kv => $"{kv.Key}: {(kv.Value ? "ON" : "FAILED")}"));
        Main.NewText($"[Raid Ready v{Mod.Version}]{addons}{(fixes == "" ? "" : " | " + fixes)}", new Color(120, 200, 255));
    }
}
