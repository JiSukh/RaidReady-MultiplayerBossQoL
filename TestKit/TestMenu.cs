using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using RaidReady.Features;

namespace RaidReady.TestKit;

// The boss test menu (F6, only in the "Boss Test" world).
public class TestMenuSystem : ModSystem
{
    public static ModKeybind Toggle;
    public static bool Open;

    private UserInterface ui;
    private TestMenu menu;

    // Presses whatever is drawn at this spot in the menu, through the real UI, for the self test.
    internal string Press(float x, float y)
    {
        Vector2 at = new(x, y);
        UIElement hit = menu.GetElementAt(at);
        string label = (hit as UITextPanel<string>)?.Text ?? hit?.GetType().Name ?? "nothing";
        hit?.LeftClick(new UIMouseEvent(hit, at));
        return label;
    }

    public override void Load()
    {
        Toggle = KeybindLoader.RegisterKeybind(Mod, "TestMenu", "F6");
        if (Main.dedServ)
            return;
        ui = new UserInterface();
        menu = new TestMenu();
        ui.SetState(menu);
    }

    public override void Unload() => Toggle = null;

    public override void OnWorldLoad() => Open = Main.worldName == TestArena.WorldName && Main.netMode == NetmodeID.SinglePlayer;

    private static bool Usable => TestArena.InTestWorld && Main.netMode == NetmodeID.SinglePlayer;

    public override void PostUpdateInput()
    {
        if (Usable && !Main.drawingPlayerChat && Toggle.JustPressed)
            Open = !Open;
    }

    public override void UpdateUI(GameTime gameTime)
    {
        if (Usable && Open)
            ui.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
        if (index < 0 || !Usable || !Open)
            return;
        layers.Insert(index, new LegacyGameInterfaceLayer("RaidReady: Test menu", () =>
        {
            ui.Draw(Main.spriteBatch, Main.gameTimeCache);
            return true;
        }, InterfaceScaleType.UI));
    }
}

public class TestMenu : UIState
{
    private static readonly Color Idle = new(50, 58, 100), Lit = new(70, 140, 95), Dim = new(40, 40, 50);

    private UIPanel panel;
    private UIText status;
    private TestBoss picked;
    private readonly List<(UITextPanel<string> button, Func<string> label, Func<Color> colour)> live = [];
    private readonly List<UITextPanel<string>> phaseButtons = [];

    public override void OnInitialize()
    {
        panel = new UIPanel { Left = { Pixels = 20 }, Top = { Pixels = 250 }, Width = { Pixels = 470 }, Height = { Pixels = 480 }, BackgroundColor = new Color(20, 22, 40, 235) };
        Append(panel);
        panel.Append(new UIText("Boss test   (F6 to hide)"));

        UIList list = new() { Top = { Pixels = 30 }, Width = { Pixels = 205 }, Height = { Pixels = 425 }, ListPadding = 3f };
        UIScrollbar bar = new() { Left = { Pixels = 212 }, Top = { Pixels = 36 }, Height = { Pixels = 413 } };
        list.SetScrollbar(bar);
        // Keep the order they are added in; UIList otherwise sorts.
        list.ManualSortMethod = _ => { };
        panel.Append(list);
        panel.Append(bar);
        bossList = list;

        const float X = 245, W = 200;
        Button(X, 30, W, () => BossTest.Current is not null && BossTest.Current == picked ? "Restart fight" : "Spawn boss",
            () => picked is null ? Dim : Lit, () => { if (picked is not null) BossTest.Start(picked); });
        Button(X, 66, W, () => "Clear fight", () => Idle, BossTest.Stop);

        panel.Append(new UIText("Phase") { Left = { Pixels = X }, Top = { Pixels = 108 } });
        for (int i = 1; i <= 8; i++)
        {
            int phase = i;
            phaseButtons.Add(Button(X + (i - 1) % 4 * 50, 130 + (i - 1) / 4 * 34, 46, () => phase <= PhaseCount ? phase.ToString() : "-",
                () => phase > PhaseCount ? Dim : BossTest.PhaseNow() == phase ? Lit : Idle,
                () => { if (phase <= PhaseCount) PickPhase(phase); }));
        }

        Button(X, 208, W, () => BossTest.Current is null ? "Enrage: -" : BossTest.Current.Enrage == EnrageBy.Nothing ? "Can't enrage here" : BossTest.Enraged ? "Enrage: ON" : "Enrage: OFF",
            () => BossTest.Current is null || BossTest.Current.Enrage == EnrageBy.Nothing ? Dim : BossTest.Enraged ? new Color(170, 60, 50) : Idle,
            () => BossTest.SetEnraged(!BossTest.Enraged));

        Button(X, 244, 46, () => "-", () => Idle, () => TestBots.SetCount(TestBots.Count - 1));
        Button(X + 50, 244, 100, () => $"Bots: {TestBots.Count}", () => TestBots.Count > 0 ? Lit : Idle, null);
        Button(X + 154, 244, 46, () => "+", () => Idle, () => TestBots.SetCount(TestBots.Count + 1));
        Button(X, 280, W, () => "Bots: " + TestBots.Mode switch { BotMode.Follow => "follow me", BotMode.Circle => "circle boss", BotMode.Stand => "stand still", _ => "stay far away" },
            () => Idle, () => TestBots.Mode = (BotMode)(((int)TestBots.Mode + 1) % 4));
        Button(X, 316, W, () => MPGodPlayer.Enabled ? "God mode: ON" : "God mode: OFF", () => MPGodPlayer.Enabled ? Lit : Idle, BossTest.ToggleGod);
        Button(X, 352, W, () => TestPilot.Fly ? "Fly + dash: ON" : "Fly + dash: OFF", () => TestPilot.Fly ? Lit : Idle, () => TestPilot.Fly = !TestPilot.Fly);

        status = new UIText("", 0.8f) { Left = { Pixels = X }, Top = { Pixels = 390 } };
        panel.Append(status);
    }

    private UIList bossList;
    private int PhaseCount => (BossTest.Current ?? picked) is { } boss ? 1 + BossTest.PhaseMarks(boss).Length : 0;

    private void PickPhase(int phase)
    {
        if (BossTest.Current is null)
            BossTest.Start(picked, phase);
        else
            BossTest.SetPhase(phase);
    }

    private UITextPanel<string> Button(float x, float y, float width, Func<string> label, Func<Color> colour, Action click)
    {
        UITextPanel<string> button = new(label(), 0.85f) { Left = { Pixels = x }, Top = { Pixels = y }, Width = { Pixels = width }, Height = { Pixels = 32 } };
        button.SetPadding(7);
        if (click is not null)
            button.OnLeftClick += (_, _) => click();
        panel.Append(button);
        live.Add((button, label, colour));
        return button;
    }

    public override void Update(GameTime gameTime)
    {
        if (bossList.Count == 0)
        {
            foreach (TestBoss boss in BossTest.Bosses)
            {
                UITextPanel<string> row = new(boss.Name, 0.8f) { Width = { Percent = 1f }, Height = { Pixels = 28 } };
                row.SetPadding(6);
                row.OnLeftClick += (_, _) => picked = boss;
                row.OnUpdate += _ => row.BackgroundColor = picked == boss ? Lit : Idle;
                bossList.Add(row);
            }
        }

        foreach ((UITextPanel<string> button, Func<string> label, Func<Color> colour) in live)
        {
            string text = label();
            if (button.Text != text)
                button.SetText(text);
            button.BackgroundColor = button.IsMouseHovering ? colour() * 1.35f : colour();
        }

        NPC npc = BossTest.Alive().FirstOrDefault();
        string hits = !MPGodPlayer.Enabled ? "" : $"\nHits: {TestPilot.Hits}{(TestPilot.LastHit is null ? "" : $" ({TestPilot.LastHit})")}";
        status.SetText((npc is null ? "No boss" : $"Health: {100f * npc.life / npc.lifeMax:0}%\nHunting: {(npc.HasValidTarget ? Main.player[npc.target].name : "nobody")}") + hits);

        base.Update(gameTime);
        if (panel.ContainsPoint(Main.MouseScreen))
            Main.LocalPlayer.mouseInterface = true;
    }
}
