using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RaidReady.TestKit;

// Movement for practising dodges in the test world without needing any gear, and a count of the hits
// god mode swallowed, so you can tell whether you really dodged.
public class TestPilot : ModPlayer
{
    public static bool Fly = true;
    public static int Hits { get; private set; }
    public static string LastHit { get; private set; }

    private static readonly int[] Gear = [ItemID.LongRainbowTrailWings, ItemID.TerrasparkBoots, ItemID.MasterNinjaGear, ItemID.EmpressFlightBooster];
    private static uint lastHitAt;

    private bool Active => TestArena.InTestWorld && Player.whoAmI == Main.myPlayer;

    public static void ResetHits()
    {
        Hits = 0;
        LastHit = null;
    }

    public override void UpdateEquips()
    {
        if (!Active || !Fly)
            return;
        foreach (int type in Gear)
            Player.ApplyEquipFunctional(ContentSamples.ItemsByType[type], false);
    }

    public override void PostUpdateEquips()
    {
        if (!Active || !Fly)
            return;
        Player.noFallDmg = true;
        Player.wingTime = Player.wingTimeMax;
        Player.rocketTime = Player.rocketTimeMax;
    }

    // Called by god mode for every hit it blocks.
    public static void CountHit(Player.HurtInfo info)
    {
        // God mode gives no invincibility frames, so one attack touches you every frame. Count it once.
        if (Main.GameUpdateCount - lastHitAt > 40)
        {
            Hits++;
            info.DamageSource.TryGetCausingEntity(out Entity source);
            LastHit = source switch { NPC npc => npc.FullName, Projectile projectile => projectile.Name, _ => "something else" };
        }
        lastHitAt = (uint)Main.GameUpdateCount;
    }
}
