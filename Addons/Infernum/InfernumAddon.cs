using Terraria.ModLoader;

namespace RaidReady.Addons.Infernum;

// Everything for Calamity: Infernum Mode. Only used when Infernum is installed.
[JITWhenModsEnabled("InfernumMode")]
public static class InfernumAddon
{
    public static void Load(Mod mod)
    {
        InfernumFixes.Apply(mod);
        InfernumSharedMechanics.Apply(mod);
        InfernumTargetAlternation.Apply(mod);
        QueenBeeLead.Apply(mod);
    }

    public static void PostSetupContent() => InfernumFixes.PostSetupContent();

    public static void Unload() => InfernumFixes.Unload();
}
