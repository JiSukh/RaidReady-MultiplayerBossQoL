using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RaidReady.TestKit;

public enum BotMode { Follow, Circle, Stand, FarAway }

// Pretend teammates for singleplayer testing. They fill real player slots, so bosses, target picking and health
// scaling treat them as players. There is no network involved, so they can't show sync bugs.
public class TestBots : ModSystem
{
    public const int Max = 3;
    public static BotMode Mode = BotMode.Follow;
    public static int Count { get; private set; }

    private static readonly (string name, int weapon)[] Kinds =
        [("Bot 1 (ranged)", ItemID.WoodenBow), ("Bot 2 (magic)", ItemID.WandofSparking), ("Bot 3 (melee)", ItemID.CopperBroadsword)];

    public static bool IsBot(Player player) => player.whoAmI >= 1 && player.whoAmI <= Count && player.GetModPlayer<TestBotPlayer>().Bot;

    public static void SetCount(int count)
    {
        if (Main.netMode != NetmodeID.SinglePlayer)
            return;
        count = Math.Clamp(count, 0, Max);
        for (int i = 1; i <= Max; i++)
        {
            if (i <= count && i > Count)
                Main.player[i] = Create(i);
            else if (i > count && i <= Count)
                Main.player[i] = new Player { whoAmI = i, active = false };
        }
        Count = count;
    }

    private static Player Create(int slot)
    {
        Player leader = Main.LocalPlayer;
        (string name, int weapon) = Kinds[slot - 1];
        Player bot = new()
        {
            whoAmI = slot,
            name = name,
            active = true,
            statLifeMax = 500,
            statLife = 500,
            shirtColor = Main.hslToRgb(slot * 0.27f, 0.8f, 0.5f),
            hairColor = Main.hslToRgb(slot * 0.27f, 0.8f, 0.4f),
            team = leader.team,
        };
        bot.inventory[0].SetDefaults(weapon);
        bot.Center = leader.Center;
        bot.GetModPlayer<TestBotPlayer>().Bot = true;
        return bot;
    }

    public static void MoveAllTo(Vector2 feet)
    {
        foreach (Player player in Main.ActivePlayers)
        {
            player.Bottom = feet + Vector2.UnitX * player.whoAmI * 64f;
            player.velocity = Vector2.Zero;
            player.fallStart = (int)(player.position.Y / 16f);
        }
    }

    public override void OnWorldUnload() => SetCount(0);
    public override void ClearWorld() => SetCount(0);
}

public class TestBotPlayer : ModPlayer
{
    public bool Bot;

    public override void PreUpdate()
    {
        if (!Bot)
            return;
        Player.statLife = Player.statLifeMax2;
        Player.breath = Player.breathMax;
        Player.noFallDmg = true;
        Player.dead = false;
    }

    // Bots float to where their mode says. Setting velocity here, after gravity, keeps them on it.
    public override void PreUpdateMovement()
    {
        if (!Bot)
            return;

        Player leader = Main.LocalPlayer;
        NPC boss = Main.npc.FirstOrDefault(n => n.active && n.boss);
        int side = Player.whoAmI % 2 == 0 ? -1 : 1;
        Vector2 goal = TestBots.Mode switch
        {
            BotMode.Follow => leader.Center + new Vector2(side * 160f * ((Player.whoAmI + 1) / 2), -40f),
            BotMode.Circle => (boss?.Center ?? leader.Center) + (Main.GameUpdateCount * 0.025f + Player.whoAmI * MathHelper.TwoPi / 3f).ToRotationVector2() * 480f,
            BotMode.FarAway => leader.Center + Vector2.UnitX * side * 3000f,
            _ => Player.Center,
        };
        Vector2 toGoal = goal - Player.Center;
        Player.velocity = toGoal.Length() > 4000f ? toGoal : (toGoal * 0.12f).SafeNormalize(Vector2.Zero) * Math.Min(toGoal.Length() * 0.12f, 22f);
        Player.direction = boss is null ? leader.direction : (boss.Center.X > Player.Center.X).ToDirectionInt();
    }
}
