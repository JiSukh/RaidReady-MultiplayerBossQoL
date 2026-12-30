using System;
using System.IO;
using System.Reflection;
using InfernumMode.Content.BehaviorOverrides.BossAIs.QueenBee;
using RaidReady.Base;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Attack = InfernumMode.Content.BehaviorOverrides.BossAIs.QueenBee.QueenBeeBehaviorOverride.QueenBeeAttackState;

namespace RaidReady.Addons.Infernum;

// Queen Bee hunts one player for a few attacks (8 to 17 seconds), then turns to someone else between attacks:
//   above half health:  charges + stingers | honey + bees
//   below half health:  charges + stingers + honey | bee cone | bee swarm
//   below 10%:          charges + bee swarm
// Her charges and honey can start almost the moment she switches, so she hovers first. The player she turned to
// hears a roar.
[JITWhenModsEnabled("InfernumMode")]
public class QueenBeeLead : GlobalNPC
{
    public const string FixName = "Queen Bee steady lead";
    public const int HandoverFrames = 45;

    // She leaves if her target is over 3400 units away, so never turn to someone near that.
    private const float Range = 3000f;
    // Her final phase can cut an attack short. This stops that from cutting a turn short too.
    private const int MinFrames = 300;

    private int lead = -1, heard;
    private uint leadSince;
    private int[] waited = new int[Main.maxPlayers]; // handovers since each player last led

    // Synced: the server decides, clients need these to hover and play the roar.
    public int Handovers { get; private set; }
    public int HoverLeft { get; private set; }

    public override bool InstancePerEntity => true;
    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("InfernumMode");
    public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.QueenBee;

    public override GlobalNPC Clone(NPC from, NPC to)
    {
        QueenBeeLead clone = (QueenBeeLead)base.Clone(from, to);
        clone.waited = (int[])waited.Clone();
        return clone;
    }

    private delegate void OrigCharge(NPC npc, Player target, float generalAttackTimer, ref float frameType);
    private delegate void OrigHoney(NPC npc, Player target, ref float frameType, ref float attackTimer);
    private delegate void HoneyHook(OrigHoney orig, NPC npc, Player target, ref float frameType, ref float attackTimer);
    private delegate void ChargeHook(OrigCharge orig, NPC npc, Player target, float generalAttackTimer, ref float frameType);

    public static void Apply(Mod mod)
    {
        bool applied = false;
        try
        {
            MethodInfo charge = typeof(QueenBeeBehaviorOverride).GetMethod(nameof(QueenBeeBehaviorOverride.DoAttack_HorizontalCharge), BindingFlags.Public | BindingFlags.Static);
            MethodInfo honey = typeof(QueenBeeBehaviorOverride).GetMethod(nameof(QueenBeeBehaviorOverride.DoAttack_HoneyBlast), BindingFlags.Public | BindingFlags.Static);
            MonoModHooks.Add(charge, (ChargeHook)HoverBeforeCharging);
            MonoModHooks.Add(honey, (HoneyHook)HoverBeforeHoney);
            applied = true;
        }
        catch (Exception e)
        {
            mod.Logger.Error($"[{FixName}] could not hook her attacks.", e);
        }
        RaidReady.MarkFix(FixName, applied);
    }

    // Called on the server after she has picked her next attack.
    public static void OnAttackSelected(NPC npc)
    {
        if (!npc.TryGetGlobalNPC(out QueenBeeLead self))
            return;

        // Her target can also change because the last one died. The new one gets a fair turn too.
        if (self.lead != npc.target)
        {
            bool fightStart = self.lead < 0;
            self.lead = npc.target;
            self.leadSince = Main.GameUpdateCount;
            if (!fightStart)
                return;
            self.leadSince -= MinFrames; // she has already done her first attack on them
        }

        Attack attack = (Attack)(int)npc.ai[0];
        if (!StartsTurn(attack, npc.life / (float)npc.lifeMax) || Main.GameUpdateCount - self.leadSince < MinFrames)
            return;

        int next = self.Pick(npc);
        if (next < 0)
            return; // nobody else to hunt

        self.waited[self.lead] = 0;
        self.waited[next] = 0;
        self.lead = npc.target = next;
        self.leadSince = Main.GameUpdateCount;
        self.Handovers++;
        // The other attacks already begin with over a second of flying into place.
        self.HoverLeft = attack is Attack.HorizontalCharge or Attack.HoneyBlast ? HandoverFrames : 0;
        npc.netUpdate = true;
    }

    private static bool StartsTurn(Attack attack, float health) => attack switch
    {
        Attack.HorizontalCharge => true,
        Attack.HoneyBlast => health >= 0.5f,
        Attack.InwardMovingBees => true,
        Attack.BeeletHell => health >= 0.1f,
        _ => false,
    };

    // Never the current lead. By class weight, and more likely the longer someone has gone without a turn.
    private int Pick(NPC npc)
    {
        bool inOrder = RaidReadyConfig.Instance.TargetingMode == BossTargeting.Alternate;
        Span<int> chances = stackalloc int[Main.maxPlayers];
        int total = 0;
        for (int offset = 1; offset < Main.maxPlayers; offset++)
        {
            int i = (lead + offset) % Main.maxPlayers;
            Player player = Main.player[i];
            if (!player.active || player.dead || player.ghost || !player.WithinRange(npc.Center, Range))
                continue;
            if (inOrder)
                return i;
            waited[i]++;
            chances[i] = PlayerClassTracker.WeightFor(player) * waited[i];
            total += chances[i];
        }
        if (total <= 0)
            return -1;

        int roll = Main.rand.Next(total);
        for (int i = 0; i < chances.Length; i++)
            if ((roll -= chances[i]) < 0)
                return i;
        return -1;
    }

    private static void HoverBeforeCharging(OrigCharge orig, NPC npc, Player target, float generalAttackTimer, ref float frameType)
    {
        if (!Hover(npc, target, ref frameType))
            orig(npc, target, generalAttackTimer, ref frameType);
    }

    private static void HoverBeforeHoney(OrigHoney orig, NPC npc, Player target, ref float frameType, ref float attackTimer)
    {
        if (Hover(npc, target, ref frameType))
            attackTimer = -1f; // Infernum adds one after this, so the attack starts from zero
        else
            orig(npc, target, ref frameType, ref attackTimer);
    }

    private static bool Hover(NPC npc, Player target, ref float frameType)
    {
        if (!npc.TryGetGlobalNPC(out QueenBeeLead self) || self.HoverLeft <= 0)
            return false;
        self.HoverLeft--;
        frameType = (int)QueenBeeBehaviorOverride.QueenBeeFrameType.UpwardFly;
        npc.velocity *= 0.9f;
        npc.spriteDirection = (target.Center.X > npc.Center.X).ToDirectionInt();
        return true;
    }

    public override void PostAI(NPC npc)
    {
        if (heard == Handovers)
            return;
        heard = Handovers;
        if (npc.target != Main.myPlayer || Main.dedServ)
            return;
        SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.5f, Volume = 0.8f });
    }

    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter writer)
    {
        writer.Write((byte)Handovers);
        writer.Write((byte)HoverLeft);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader reader)
    {
        Handovers = reader.ReadByte();
        HoverLeft = reader.ReadByte();
    }
}
