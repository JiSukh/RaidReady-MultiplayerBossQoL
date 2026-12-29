using System;
using System.Collections.Generic;
using RaidReady.Addons.Infernum;
using RaidReady.Addons.WrathOfTheGods;
using Terraria.ModLoader;

namespace RaidReady;

// The base works with any boss and needs no other mod. Each add-on in Addons/ only runs when its mod is installed.
public class RaidReady : Mod
{
    // Versions the add-ons were written and tested against. Other versions still load, but patches
    // that fail to find their target code switch themselves off instead of crashing.
    public static readonly (string Mod, string Name, Version Tested)[] AddonMods =
    [
        ("InfernumMode", "Infernum", new(2, 0, 1, 35)),
        ("NoxusBoss", "Wrath of the Gods", new(1, 2, 31)),
    ];

    public static RaidReady Instance { get; private set; }

    // Name -> whether it applied. Shown in chat on world entry so both players can confirm.
    public static readonly Dictionary<string, bool> FixStatus = [];

    public override void Load()
    {
        Instance = this;
        FixStatus.Clear();

        foreach ((string mod, string name, Version tested) in AddonMods)
            if (ModLoader.TryGetMod(mod, out Mod other) && other.Version != tested)
                Logger.Warn($"{name} is v{other.Version}, its add-on was written for v{tested}. Patches will verify their targets before applying.");

        if (ModLoader.HasMod("NoxusBoss"))
            WrathOfTheGodsAddon.Load(this);
        if (ModLoader.HasMod("InfernumMode"))
            InfernumAddon.Load(this);
    }

    public override void PostSetupContent()
    {
        if (ModLoader.HasMod("NoxusBoss"))
            WrathOfTheGodsAddon.PostSetupContent();
        if (ModLoader.HasMod("InfernumMode"))
            InfernumAddon.PostSetupContent();
    }

    public override void Unload()
    {
        if (ModLoader.HasMod("InfernumMode"))
            InfernumAddon.Unload();
        Instance = null;
        FixStatus.Clear();
    }

    public static void MarkFix(string name, bool applied)
    {
        FixStatus[name] = applied;
        Instance?.Logger.Info($"[Fix] {name}: {(applied ? "applied" : "NOT applied")}");
    }
}
