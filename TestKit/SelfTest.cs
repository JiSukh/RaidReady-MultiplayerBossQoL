using System;
using RaidReady.Base;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace RaidReady.TestKit;

// Developer check: with the environment variable BOSSTEST_OUT set to a folder, the game opens the test world by itself and runs every
// boss with two bots, writes results.txt and screenshots there, and closes the game. Does nothing otherwise.
// BOSSTEST_PART=1/3 runs only every third boss, so three copies of the game can share the work.
public class SelfTest : ModSystem
{
    private static readonly string Out = Environment.GetEnvironmentVariable("BOSSTEST_OUT");
    private static readonly int[] Part = (Environment.GetEnvironmentVariable("BOSSTEST_PART") ?? "0/1").Split('/').Select(int.Parse).ToArray();
    // BOSSTEST_ONLY=Golem,Providence runs just those.
    private static readonly string[] Only = Environment.GetEnvironmentVariable("BOSSTEST_ONLY")?.Split(',');
    private readonly HashSet<string> targets = [];
    private int boss = -1, tick;
    private string line, shot;

    public override void Load()
    {
        if (Out is null || Main.dedServ)
            return;
        Main.OnPostDraw += Capture;
        // Singleplayer pauses when its window isn't in front, which would stall copies running side by side.
        MonoModHooks.Add(typeof(Game).GetProperty("IsActive").GetMethod, (Func<Game, bool> _, Game _) => true);
        // Never outlive the run, even if something hangs.
        watchdog = new System.Threading.Timer(_ => Quit(), null, 240_000, System.Threading.Timeout.Infinite);
    }

    public override void Unload()
    {
        if (Out is not null && !Main.dedServ)
            Main.OnPostDraw -= Capture;
    }

    private static System.Threading.Timer watchdog;
    private bool entered;

    // A normal exit from inside the game loop hangs. There is nothing to save, so just end the process.
    private static void Quit() => System.Diagnostics.Process.GetCurrentProcess().Kill();

    // Opens the local test character and world by path. The player list (and so -skipselect) can include Steam Cloud
    // characters, which a separate save folder doesn't hide.
    private void Enter()
    {
        entered = true;
        Terraria.IO.PlayerFileData player = Player.LoadPlayer(Path.Combine(Main.PlayerPath, Tester + ".plr"), false);
        Terraria.IO.WorldFileData world = Terraria.IO.WorldFile.GetAllMetadata(Path.Combine(Main.WorldPath, "Boss_Test.wld"), false);
        if (player.Player.name != Tester || world is not { IsValid: true, Name: TestArena.WorldName })
        {
            Write("STOPPED: test character or world missing");
            Quit();
        }
        Main.SelectPlayer(player);
        world.SetAsActive();
        WorldGen.playWorld();
    }

    private void Capture(GameTime _)
    {
        if (!entered && Main.gameMenu && Main.menuMode == 0)
            Enter();
        if (shot is null)
            return;
        GraphicsDevice device = Main.instance.GraphicsDevice;
        int w = device.PresentationParameters.BackBufferWidth, h = device.PresentationParameters.BackBufferHeight;
        Color[] pixels = new Color[w * h];
        device.GetBackBufferData(pixels);
        for (int i = 0; i < pixels.Length; i++)
            pixels[i].A = 255;
        using Texture2D texture = new(device, w, h);
        texture.SetData(pixels);
        using FileStream file = File.Create(Path.Combine(Out, shot + ".png"));
        texture.SaveAsPng(file, w, h);
        shot = null;
    }

    // Its own local character, so a run can never load (and save over) a real one.
    private const string Tester = "BossTester";

    public override void PostSetupContent()
    {
        if (Out is not null && !Main.dedServ && !File.Exists(Path.Combine(Main.PlayerPath, Tester + ".plr")))
            Terraria.IO.PlayerFileData.CreateAndSave(new Player { name = Tester, statLifeMax = 500, statLife = 500 });
    }

    private static void Write(string text) => File.AppendAllText(Path.Combine(Out, "results.txt"), text + "\n");

    public override void PostUpdateEverything()
    {
        if (Out is null || !TestArena.InTestWorld)
            return;
        if (Main.LocalPlayer.name != Tester || Main.ActivePlayerFileData.IsCloudSave)
        {
            Write("STOPPED: not the test character");
            Quit();
        }

        if (pressing)
        {
            PressMenu();
            return;
        }

        if (boss < 0)
        {
            if (++tick < 120)
                return;
            MPGodPlayer.Enabled = true;
            TestBots.SetCount(2);
            Next();
            return;
        }

        tick++;
        if (Only is not null && tick % 60 == 0)
            Write($"  t{tick} " + string.Join(" | ", BossTest.Alive().Take(1).Select(n => $"pos {(n.Center - Main.LocalPlayer.Center) / 16f:0} life {n.life} ai {n.ai[0]:0},{n.ai[1]:0} timeLeft {n.timeLeft}")));
        TestBoss current = BossTest.Bosses[boss];
        List<NPC> alive = BossTest.Alive();
        foreach (NPC npc in alive.Where(n => n.HasValidTarget))
            targets.Add(Main.player[npc.target].name);

        // Wrath of the Gods bosses have long entrances, so give them longer.
        bool slow = ModContent.GetModNPC(current.Types[0])?.Mod.Name == "NoxusBoss";
        if (tick == (slow ? 900 : 150))
        {
            line = $"{current.Name}: spawned={alive.Count > 0} life={alive.FirstOrDefault()?.lifeMax} enragedOff={IsEnraged(alive)}";
            if (Only is not null || (boss > 2 && boss % 5 == 0))
                shot = "boss-" + boss;
            int last = 1 + BossTest.PhaseMarks(current).Length;
            if (last > 1 && alive.Count > 0 && current.Name != "Aquatic Scourge")
                BossTest.SetPhase(last);
            line += $" phase={BossTest.PhaseNow()}/{last}";
        }
        if (tick == 1200 && slow)
            shot = "late-" + boss;
        if (tick == 200 && current.Enrage != EnrageBy.Nothing)
            BossTest.SetEnraged(true);
        if (tick == (slow ? 1300 : 420))
        {
            line += $" enragedOn={(current.Enrage == EnrageBy.Nothing ? "n/a" : IsEnraged(alive))} phaseEnd={BossTest.PhaseNow()} stillAlive={alive.Count > 0} targets=[{string.Join(", ", targets)}] bots={TestBots.Count} hits={TestPilot.Hits} ({TestPilot.LastHit}) guardian={NPC.AnyNPCs(Terraria.ID.NPCID.DungeonGuardian)}";
            Write(line);
            Next();
        }
    }

    private bool pressing;
    private float height;

    // Uses the menu the way a person would. Positions are the panel's corner (20, 250) plus its 12px padding.
    private void PressMenu()
    {
        TestMenuSystem menu = ModContent.GetInstance<TestMenuSystem>();
        string State() => $"boss={BossTest.Current?.Name ?? "none"} alive={BossTest.Alive().Count > 0} phase={BossTest.PhaseNow()} enraged={BossTest.Enraged} bots={TestBots.Count} mode={TestBots.Mode} god={MPGodPlayer.Enabled}";
        void Press(string what, float x, float y) => Write($"  press {what}: hit \"{menu.Press(32 + x, 262 + y)}\"");
        switch (tick++)
        {
            case 0: Press("2nd boss in list", 80, 72); break;
            case 5: Press("spawn", 340, 46); break;
            case 150: Write("  now " + State()); shot = "menu"; break;
            case 155: Press("phase 2", 318, 146); break;
            case 175: Write("  now " + State()); Press("enrage", 340, 224); break;
            case 180: Press("bots +", 420, 260); Press("bot mode", 340, 296); Press("god", 340, 332); break;
            case 200: Write("  now " + State()); Press("clear", 340, 82); break;
            case 210: Write("  now " + State()); height = Main.LocalPlayer.Bottom.Y; TestPilotCheck.Holding = true; break;
            // Ten seconds of holding jump: normal wings run out in about three.
            case 810: Write($"  flew {(height - Main.LocalPlayer.Bottom.Y) / 16f:0} tiles, still rising={Main.LocalPlayer.velocity.Y < 0}, wings={Main.LocalPlayer.wingsLogic} dash={Main.LocalPlayer.dashType}"); Press("fly", 340, 368); break;
            case 1000: Write($"  fly off: wings={Main.LocalPlayer.wingsLogic} dash={Main.LocalPlayer.dashType} falling={Main.LocalPlayer.velocity.Y > 0}"); Write("DONE"); Quit(); break;
        }
    }

    private static bool IsEnraged(List<NPC> alive) => ModLoader.HasMod("CalamityMod") && alive.Any(CalamityEnrage.IsEnraged);

    private void Next()
    {
        tick = 0;
        targets.Clear();
        do
            boss = boss < 0 ? Part[0] : boss + Part[1];
        while (Only is not null && boss < BossTest.Bosses.Count && !Only.Contains(BossTest.Bosses[boss].Name));
        if (boss >= BossTest.Bosses.Count)
        {
            BossTest.Stop();
            pressing = true;
            return;
        }
        BossTest.Start(BossTest.Bosses[boss]);
    }
}

public class TestPilotCheck : ModPlayer
{
    public static bool Holding;

    public override void SetControls()
    {
        if (Holding && Player.whoAmI == Main.myPlayer)
            Player.controlJump = true;
    }
}

[JITWhenModsEnabled("CalamityMod")]
public static class CalamityEnrage
{
    public static bool IsEnraged(NPC npc) => npc.TryGetGlobalNPC(out CalamityMod.NPCs.CalamityGlobalNPC c) && c.CurrentlyEnraged;
}
