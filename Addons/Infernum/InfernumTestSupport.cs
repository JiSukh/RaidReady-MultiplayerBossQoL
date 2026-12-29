using System.Reflection;
using Microsoft.Xna.Framework;
using RaidReady.TestKit;
using Terraria;
using Terraria.ModLoader;

namespace RaidReady.Addons.Infernum;

// Infernum's Providence and Guardians place themselves by the Profaned Garden, which this world doesn't have.
// This marks out the same space around the surface arena, with Providence's spot right above the player.
[JITWhenModsEnabled("InfernumMode")]
public static class InfernumWorld
{
    public static void SetGarden(bool on)
    {
        Point feet = TestArena.Spot(ArenaPlace.Surface).ToTileCoordinates();
        InfernumMode.Core.GlobalInstances.Systems.WorldSaveSystem.ProvidenceArena =
            on ? new Rectangle(feet.X - 895, feet.Y - 110, 1000, 150) : Rectangle.Empty;
    }
}

// Infernum keeps the health marks for each boss's phases; its list isn't public, so read it by reflection.
[JITWhenModsEnabled("InfernumMode")]
public static class InfernumPhases
{
    public static float[] MarksFor(int[] types)
    {
        FieldInfo field = typeof(InfernumMode.Core.OverridingSystem.NPCBehaviorOverride)
            .GetField("BehaviorOverrideSet", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (field?.GetValue(null) is not InfernumMode.Core.OverridingSystem.NPCBehaviorOverrideContainer[] set)
            return [];
        foreach (int type in types)
            if (type < set.Length && set[type]?.BehaviorOverride.PhaseLifeRatioThresholds is { Length: > 0 } marks)
                return marks;
        return [];
    }
}
