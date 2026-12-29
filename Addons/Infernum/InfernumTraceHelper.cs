using System.Globalization;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace RaidReady.Addons.Infernum;

[JITWhenModsEnabled("InfernumMode")]
internal static class InfernumTraceHelper
{
    // First 12 Infernum ExtraAI slots: attack timers/sub-states live here for most reworked bosses.
    public static string ExtraAI(NPC npc)
    {
        if (!InfernumMode.InfernumMode.CanUseCustomAIs || !InfernumMode.Core.OverridingSystem.NPCBehaviorOverride.Registered(npc.type))
            return "";
        float[] extra = InfernumMode.Utilities.Infernum(npc).ExtraAI;
        return " infernumAI=[" + string.Join(",", extra.Take(12).Select(f => f.ToString("0.##", CultureInfo.InvariantCulture))) + "]";
    }
}
