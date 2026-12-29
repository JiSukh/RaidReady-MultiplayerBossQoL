using Terraria.ModLoader;

namespace RaidReady.Addons.WrathOfTheGods;

// Everything for Calamity: Wrath of the Gods. Only used when it is installed.
[JITWhenModsEnabled("NoxusBoss")]
public static class WrathOfTheGodsAddon
{
    public static void Load(Mod mod)
    {
        AvatarFrostSmashFix.Apply(mod);
        RaidReady.MarkFix("Mars shockwave push (MP)", true); // GlobalProjectile, no patching needed
        WotGDuplicateFix.Apply();
        WotGClientFixes.Apply(mod);
    }

    public static void PostSetupContent() => WotGDuplicateFix.PostSetupContent();
}
