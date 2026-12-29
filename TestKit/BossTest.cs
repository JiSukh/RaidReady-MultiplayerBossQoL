using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RaidReady.Features;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RaidReady.TestKit;

public enum EnrageBy { Nothing, Biome, Daytime, Night, Place }

public record TestBoss(string Name, int[] Types, ArenaPlace Place, bool? Day, string[] Zones, EnrageBy Enrage, Vector2? SpawnAt = null);

// Runs the fight picked in the test menu: right arena, biome, time and difficulty, then the boss.
// Enrage uses each boss's own rule: "off" keeps the conditions it wants, "on" breaks them.
public class BossTest : ModSystem
{
    public static readonly List<TestBoss> Bosses = [];
    public static TestBoss Current { get; private set; }
    public static bool Enraged { get; private set; }

    private static int spawnIn, phaseWanted, phaseIn;
    private static double frozenTime;

    public override void PostSetupContent()
    {
        Bosses.Clear();
        const string Cal = "CalamityMod";
        string[] none = [], evil = ["ZoneCorrupt", "ZoneCrimson"];
        const ArenaPlace Surface = ArenaPlace.Surface, Ocean = ArenaPlace.Ocean, Under = ArenaPlace.Underground, Hell = ArenaPlace.Underworld;

        Add("King Slime", [NPCID.KingSlime], Surface, true, none);
        Add("Desert Scourge", Find(Cal, "DesertScourgeHead"), Surface, true, ["ZoneDesert"], EnrageBy.Biome);
        Add("Eye of Cthulhu", [NPCID.EyeofCthulhu], Surface, false, none, EnrageBy.Daytime);
        Add("Crabulon", Find(Cal, "Crabulon"), Surface, null, ["ZoneGlowshroom"], EnrageBy.Biome);
        Add("Eater of Worlds", [NPCID.EaterofWorldsHead], Surface, null, evil, EnrageBy.Biome);
        Add("Brain of Cthulhu", [NPCID.BrainofCthulhu], Surface, null, evil, EnrageBy.Biome);
        Add("Hive Mind", Find(Cal, "HiveMind"), Surface, null, evil, EnrageBy.Biome);
        Add("Perforators", Find(Cal, "PerforatorHive"), Surface, null, evil);
        Add("Queen Bee", [NPCID.QueenBee], Under, true, ["ZoneJungle"], EnrageBy.Biome);
        Add("Deerclops", [NPCID.Deerclops], Surface, false, ["ZoneSnow"]);
        Add("Skeletron", [NPCID.SkeletronHead], Surface, false, none);
        Add("Slime God", Find(Cal, "SlimeGodCore"), Surface, null, none);
        Add("Wall of Flesh", [NPCID.WallofFlesh], Hell, null, none);
        Add("Queen Slime", [NPCID.QueenSlimeBoss], Surface, true, ["ZoneHallow"]);
        Add("Cryogen", Find(Cal, "Cryogen"), Surface, null, ["ZoneSnow"], EnrageBy.Biome);
        Add("The Twins", [NPCID.Retinazer, NPCID.Spazmatism], Surface, false, none);
        Add("Aquatic Scourge", Find(Cal, "AquaticScourgeHead"), ArenaPlace.Water, null, none, EnrageBy.Place);
        Add("The Destroyer", [NPCID.TheDestroyer], Surface, false, none);
        Add("Brimstone Elemental", Find(Cal, "BrimstoneElemental"), Hell, null, none, EnrageBy.Place);
        Add("Skeletron Prime", [NPCID.SkeletronPrime], Surface, false, none);
        Add("Calamitas Clone", Find(Cal, "CalamitasClone"), Hell, false, none);
        Add("Plantera", [NPCID.Plantera], Under, null, ["ZoneJungle"], EnrageBy.Place);
        Add("Leviathan & Anahita", Find(Cal, "Anahita"), Ocean, null, none, EnrageBy.Place);
        Add("Astrum Aureus", Find(Cal, "AstrumAureus"), Surface, false, none);
        Add("Golem", [NPCID.Golem], Under, null, none);
        Add("Plaguebringer Goliath", Find(Cal, "PlaguebringerGoliath"), Under, null, ["ZoneJungle"], EnrageBy.Place);
        Add("Empress of Light", [NPCID.HallowBoss], Surface, false, ["ZoneHallow"], EnrageBy.Daytime);
        Add("Duke Fishron", [NPCID.DukeFishron], Ocean, null, none, EnrageBy.Place);
        Add("Ravager", Find(Cal, "RavagerBody"), Surface, null, none);
        Add("Lunatic Cultist", [NPCID.CultistBoss], Surface, null, none);
        Add("Astrum Deus", Find(Cal, "AstrumDeusHead"), Surface, false, none);
        Add("Moon Lord", [NPCID.MoonLordCore], Surface, null, none);
        Add("Profaned Guardians", Find(Cal, "ProfanedGuardianCommander"), Surface, true, ["ZoneHallow"]);
        Add("Dragonfolly", Find(Cal, "Dragonfolly"), Surface, null, ["ZoneJungle"]);
        Add("Providence", Find(Cal, "Providence"), Surface, true, ["ZoneHallow"], EnrageBy.Night);
        Add("Ceaseless Void", Find(Cal, "CeaselessVoid"), Under, null, ["ZoneDungeon"], EnrageBy.Place);
        Add("Storm Weaver", Find(Cal, "StormWeaverHead"), Surface, null, ["ZoneSkyHeight"]);
        Add("Signus", Find(Cal, "Signus"), Surface, null, none);
        Add("Polterghast", Find(Cal, "Polterghast"), Under, null, ["ZoneDungeon"], EnrageBy.Place);
        Add("Old Duke", Find(Cal, "OldDuke"), Ocean, null, none);
        Add("Devourer of Gods", Find(Cal, "DevourerofGodsHead"), Surface, null, none);
        Add("Yharon", Find(Cal, "Yharon"), Surface, null, ["ZoneJungle"]);
        // Her arena is centred on where she appears, and she enrages at anyone outside it, so keep her close.
        Add("Supreme Calamitas", Find(Cal, "SupremeCalamitas"), Surface, null, none, spawnAt: new Vector2(0f, -300f));

        // Wrath of the Gods starts these itself rather than through the usual boss spawn, so use its own offsets.
        // The Nameless Deity normally fights in the Eternal Garden, so its sky looks different here.
        const string WotG = "NoxusBoss";
        Add("Mars", Find(WotG, "MarsBody"), Surface, false, none, spawnAt: new Vector2(0f, -900f));
        Add("Avatar (rift)", Find(WotG, "AvatarRift"), Surface, false, none, spawnAt: new Vector2(-400f, 0f));
        Add("Avatar of Emptiness", Find(WotG, "AvatarOfEmptiness"), Surface, false, none, spawnAt: new Vector2(0f, -400f));
        Add("Nameless Deity", Find(WotG, "NamelessDeityBoss"), Surface, false, none, spawnAt: new Vector2(-400f, 0f));
    }

    private static int[] Find(string mod, string name) => ModContent.TryFind(mod, name, out ModNPC npc) ? [npc.Type] : [];

    private static void Add(string name, int[] types, ArenaPlace place, bool? day, string[] zones, EnrageBy enrage = EnrageBy.Nothing, Vector2? spawnAt = null)
    {
        if (types.Length > 0)
            Bosses.Add(new TestBoss(name, types, place, day, zones, enrage, spawnAt));
    }

    public override void ClearWorld()
    {
        Current = null;
        Enraged = false;
        spawnIn = phaseIn = 0;
    }

    public static List<NPC> Alive() =>
        Current is null ? [] : Main.npc.Where(n => n.active && Current.Types.Contains(n.type)).ToList();

    // Clears any fight and starts this one. Phase 1 is the normal start.
    public static void Start(TestBoss boss, int phase = 1)
    {
        Stop();
        Current = boss;
        phaseWanted = phase;
        if (ModLoader.TryGetMod("InfernumMode", out Mod infernum))
        {
            Main.GameMode = GameModeID.Expert;
            infernum.Call("SetInfernumActive", true);
            InfernumWorld.SetGarden(boss.Name is "Providence" or "Profaned Guardians");
        }

        SetTime();
        TestBots.MoveAllTo(TestArena.Spot(boss.Place));
        foreach (Player player in Main.ActivePlayers)
        {
            player.statLife = player.statLifeMax2;
            player.statMana = player.statManaMax2;
        }
        TestPilot.ResetHits();
        spawnIn = 45;
    }

    public static void Stop()
    {
        spawnIn = phaseIn = 0;
        Enraged = false;
        Current = null;
        foreach (NPC npc in Main.ActiveNPCs)
            if (!npc.townNPC)
                npc.active = false;
        foreach (Projectile projectile in Main.ActiveProjectiles)
            if (projectile.hostile || projectile.npcProj || projectile.damage == 0)
                projectile.active = false;
    }

    public static float[] PhaseMarks(TestBoss boss)
    {
        // Wrath of the Gods bosses each list theirs as Phase2LifeRatio, Phase3LifeRatio...
        if (ModContent.GetModNPC(boss.Types[0]) is { Mod.Name: "NoxusBoss" } npc)
            return Enumerable.Range(2, 7)
                .Select(i => npc.GetType().GetProperty($"Phase{i}LifeRatio", BindingFlags.Static | BindingFlags.Public)?.GetValue(null))
                .OfType<float>().ToArray();
        return ModLoader.HasMod("InfernumMode") ? InfernumPhases.MarksFor(boss.Types) : [];
    }

    public static int PhaseNow()
    {
        NPC npc = Alive().FirstOrDefault();
        return npc is null ? 0 : 1 + PhaseMarks(Current).Count(mark => npc.life <= npc.lifeMax * mark);
    }

    // Forward: drops the boss's health to just under that phase's mark. Backward: restarts the fight there,
    // since bosses can't go back a phase.
    public static void SetPhase(int phase)
    {
        if (Current is null)
            return;
        if (!Alive().Any() || phase <= PhaseNow())
        {
            Start(Current, phase);
            return;
        }
        ApplyPhase(phase);
    }

    private static void ApplyPhase(int phase)
    {
        float[] marks = PhaseMarks(Current);
        if (phase < 2 || phase - 2 >= marks.Length)
            return;
        // Infernum's Golem copies its health from its head, so the head needs it too.
        List<NPC> parts = Alive();
        if (Current.Types.Contains(NPCID.Golem))
            parts.AddRange(Main.npc.Where(n => n.active && n.type is NPCID.GolemHead or NPCID.GolemHeadFree));
        foreach (NPC npc in parts)
        {
            int life = Math.Max(1, (int)(npc.lifeMax * marks[phase - 2]) - npc.lifeMax / 500 - 1);
            if (npc.life > life)
                npc.life = life;
            npc.netUpdate = true;
        }
    }

    public static void SetEnraged(bool on)
    {
        if (Current is null || Current.Enrage == EnrageBy.Nothing || on == Enraged)
            return;
        Enraged = on;
        SetTime();
        if (Current.Enrage == EnrageBy.Night && Alive().Any())
            Restart(on); // decides when it spawns
        if (Current.Enrage == EnrageBy.Place)
        {
            // Move the whole fight, boss included, so nothing despawns for being far away.
            Vector2 from = Main.LocalPlayer.Bottom;
            Vector2 to = TestArena.Spot(on ? ArenaPlace.Surface : Current.Place);
            foreach (NPC npc in Main.ActiveNPCs)
                npc.position += to - from;
            TestBots.MoveAllTo(to);
        }
    }

    private static void Restart(bool enraged)
    {
        TestBoss boss = Current;
        Start(boss);
        Enraged = enraged;
        SetTime();
    }

    private static void SetTime()
    {
        bool day = Current.Day ?? Main.dayTime;
        if (Enraged && Current.Enrage == EnrageBy.Daytime)
            day = true;
        if (Enraged && Current.Enrage == EnrageBy.Night)
            day = false;
        Main.dayTime = day;
        frozenTime = day ? 27000 : 16200;
        Main.time = frozenTime;
    }

    // After players work out their real biome and before bosses read it.
    public override void PreUpdateNPCs()
    {
        if (!TestArena.InTestWorld || Current is null)
            return;

        Main.time = frozenTime;
        NPC.downedBoss3 = true; // or a Dungeon Guardian joins every dungeon fight
        bool zones = !(Enraged && Current.Enrage == EnrageBy.Biome);
        foreach (Player player in Main.ActivePlayers)
        {
            foreach (string zone in Current.Zones)
                typeof(Player).GetProperty(zone).SetValue(player, zones);
            player.breath = player.breathMax;
        }

        if (spawnIn > 0 && --spawnIn == 0)
        {
            foreach (int type in Current.Types)
            {
                if (type == NPCID.WallofFlesh)
                    NPC.SpawnWOF(Main.LocalPlayer.Center);
                else if (Current.SpawnAt is null)
                    NPC.SpawnOnPlayer(Main.myPlayer, type);

                // Some (Golem, Duke Fishron) refuse without their altar or fishing line, so place them directly.
                if (!NPC.AnyNPCs(type))
                {
                    Vector2 at = Main.LocalPlayer.Center + (Current.SpawnAt ?? new Vector2(300f, -300f));
                    NPC.NewNPC(NPC.GetBossSpawnSource(Main.myPlayer), (int)at.X, (int)at.Y, type, 1, Target: Main.myPlayer);
                }
            }
            // Infernum's Storm Weaver first hunts sky creatures and leaves if there are none. Skip to its first attack.
            if (Current.Name == "Storm Weaver" && ModLoader.HasMod("InfernumMode"))
                foreach (NPC npc in Alive())
                    npc.ai[1] = 1f;
            phaseIn = phaseWanted > 1 ? 60 : 0;
        }
        if (phaseIn > 0 && --phaseIn == 0)
            ApplyPhase(phaseWanted);
    }

    public static void ToggleGod() => MPGodPlayer.Enabled = !MPGodPlayer.Enabled;
}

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
