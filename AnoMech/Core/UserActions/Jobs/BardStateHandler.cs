using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed unsafe class BardStateHandler : IUserActionHandler
{
    private const uint MagesBallad = 114, ArmysPaeon = 116, WanderersMinuet = 3559;
    private const uint PitchPerfect = 7404, EmpyrealArrow = 3558, Bloodletter = 110;
    private const uint IronJaws = 3560, ApexArrow = 16496, RadiantFinale = 25785;
    internal const uint RadiantEncore = 36977;
    internal const ushort EncoreReady = 3863, TroubadourBuff = 1934;
    private const ushort BlastArrowReady = 2692, FinaleBuff = 2722;
    private const ushort ArmysMuse = 1932, ArmysEthos = 1933;
    private const ushort MagesBalladStatus = 2217, ArmysPaeonStatus = 2218, WanderersMinuetStatus = 2216;
    private static readonly ushort[] Dots = [124, 129, 1200, 1201];   // Venomous Bite, Windbite, Caustic Bite, Stormbite

    private const ushort SongMs = 45000;
    private const float TickSeconds = 3f, DotSeconds = 45f;
    private const float RepertoireChance = 0.8f;
    private const int MinuetMaxRepertoire = 3, PaeonMaxRepertoire = 4;
    private const int SoulVoicePerRepertoire = 5, SoulVoiceLevel = 80, SoulVoiceMax = 100;
    private const float BalladRefundSeconds = 7.5f;
    private const SongFlags SongMask = (SongFlags)3;
    private const SongFlags CodaMask = (SongFlags)0x70;

    internal const ushort BarrageStatus = 1407;
    internal static bool ConsumesBarrage(uint action) => action is 7409 or 16494 or 36974;

    // UNVERIFIED: the client's triple-hit animation may require a different reply variation.
    internal static ActionEffectEntry[]? BarrageHits(uint action, bool barrage)
        => barrage && action == 7409
            ? [ActionEffectEntry.Damage(0, 7, 0), ActionEffectEntry.Damage(0, 7, 0), ActionEffectEntry.Damage(0, 7, 0)]
            : null;

    internal static uint? BarrageButton(uint action, int level) => action switch
    {
        97 or 16495 when level >= 70 => 7409u,
        106 or 25783 when level >= 72 => 16494u,
        106 when level >= 25 => 36974u,
        _ => null,
    };

    public uint? AdjustActionId(uint action)
        => PlayerJob.Current == JobId.Bard && Plugin.Game?.Player?.HasStatus(BarrageStatus) == true
            ? BarrageButton(action, PlayerJob.Level) : null;

    public uint? AdjustStatefulActionStatus(ActionType type, uint action, bool checkRecast, uint native)
    {
        if (type != ActionType.Action || PlayerJob.Current != JobId.Bard ||
            Plugin.Game?.Player?.HasStatus(BarrageStatus) != true || native is not (572 or 579))
            return null;
        action = AdjustActionId(action) ?? action;
        if (!ConsumesBarrage(action) || Natives.Data.Action(action) is not { ClassJobLevel: > 0 } row ||
            row.ClassJobLevel > PlayerJob.Level) return null;
        var manager = ActionManager.Instance();
        return manager != null && (!checkRecast || !manager->IsRecastTimerActive(type, action)) ? 0u : null;
    }

    private readonly Random rng = new();
    private float tickIn;

    public void OnScenarioStart() => tickIn = 0f;


    internal static bool HandlesGaugeAction(uint actionId) => PlayerJob.Current == JobId.Bard &&
        actionId is ApexArrow or RadiantFinale;

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action || PlayerJob.Current != JobId.Bard) return;
        if (Plugin.Game?.Player is not { Dead: false } player) return;
        if (actionId == IronJaws) RefreshDots(player, targetId);

        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        var g = &jgm->Bard;
        switch (actionId)
        {
            case MagesBallad: Sing(player, g, SongFlags.MagesBallad, SongFlags.MagesBalladLastPlayed); break;
            case ArmysPaeon: Sing(player, g, SongFlags.ArmysPaeon, SongFlags.ArmysPaeonLastPlayed); break;
            case WanderersMinuet: Sing(player, g, SongFlags.WanderersMinuet, SongFlags.WanderersMinuetLastPlayed); break;
            case PitchPerfect: g->Repertoire = 0; break;
            case EmpyrealArrow: Repertoire(g); break;
            case ApexArrow:
                if (g->SoulVoice < 20) break;
                var blastReady = GrantsBlastArrow(g->SoulVoice, PlayerJob.Level);
                g->SoulVoice = 0;
                if (blastReady) player.AddStatus(BlastArrowReady, 10f);
                break;
            case RadiantFinale:
                var codas = ConsumeCodas(ref g->SongFlags);
                if (codas == 0) break;
                foreach (var member in ActionTargets.FriendlyWithin(player, 30f))
                    if (!member.Dead) member.AddStatus(FinaleBuff, 20f, (ushort)codas, sourceObject: ReferenceEquals(member, player) ? default : player.GameObjectId);
                if (PlayerJob.Level >= 100)
                {
                    player.RemoveStatus(EncoreReady);
                    player.AddStatus(EncoreReady, 30f, 0);
                }
                break;
        }
    }

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Bard || Plugin.Game is not { Player: { Dead: false } player } game ||
            game.Paused) return;
        var jgm = JobGaugeManager.Instance();
        if (jgm == null || (jgm->Bard.SongFlags & SongMask) == 0) return;

        if (!player.HasStatus(SongStatus(jgm->Bard.SongFlags)))
        {
            using var ended = JobGaugeEdit.Begin();
            if (ended.Gauge == null) return;
            var bard = &ended.Gauge->Bard;
            if (!player.Dead && PlayerJob.Level >= 78 &&
                (bard->SongFlags & SongMask) == SongFlags.ArmysPaeon && bard->Repertoire > 0)
            {
                player.RemoveStatus(ArmysEthos);
                player.AddStatus(ArmysEthos, 30f, bard->Repertoire);
            }
            ended.Gauge->Bard.SongFlags &= ~SongMask;
            ended.Gauge->Bard.SongTimer = 0;
            ended.Gauge->Bard.Repertoire = 0;
            return;
        }

        tickIn -= deltaSeconds * game.EventTimeScale;
        while (tickIn <= 0f)
        {
            tickIn += TickSeconds;
            if (rng.NextSingle() >= RepertoireChance) continue;
            using var edit = JobGaugeEdit.Begin();
            if (edit.Gauge != null) Repertoire(&edit.Gauge->Bard);
        }
    }


    // Iron Jaws renews the DoTs already on its target, and applies none.
    private static void RefreshDots(SimPlayer player, ulong targetId)
    {
        if (Plugin.Game?.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && (ulong)e.GameObjectId == targetId) is not { } enemy) return;
        foreach (var dot in Dots)
        {
            if (enemy.FindStatus(dot, player.GameObjectId) is { } status)
            {
                enemy.AddStatus(dot, DotSeconds, sourceObject: player.GameObjectId);

            }
        }
    }

    private void Sing(SimPlayer player, BardGauge* g, SongFlags song, SongFlags lastPlayed)
    {
        if (PlayerJob.Level >= 78 && song != SongFlags.ArmysPaeon)
        {
            var repertoire = (g->SongFlags & SongMask) == SongFlags.ArmysPaeon
                ? g->Repertoire : player.FindStatus(ArmysEthos)?.StatusParam ?? 0;
            if (repertoire > 0)
            {
                player.RemoveStatus(ArmysEthos);
                player.RemoveStatus(ArmysMuse);
                player.AddStatus(ArmysMuse, 10f, (ushort)repertoire);
            }
        }
        foreach (var member in Plugin.Game?.World.Party.ActiveMembers() ?? [])
            foreach (var old in new[] { MagesBalladStatus, ArmysPaeonStatus, WanderersMinuetStatus })
                if (old != SongStatus(song))
                    member.RemoveStatus(old, sourceObject: ReferenceEquals(member, player) ? default : player.GameObjectId);
        g->SongFlags = (g->SongFlags & ~(SongMask | SongFlags.WanderersMinuetLastPlayed)) | song | lastPlayed;
        if (PlayerJob.Level >= 90)
            g->SongFlags |= (SongFlags)(1 << (3 + (int)song));
        g->SongTimer = SongMs;
        g->Repertoire = 0;
        tickIn = TickSeconds;
    }

    // A Repertoire for the song playing; none outside one.
    private static void Repertoire(BardGauge* g)
    {
        switch (g->SongFlags & SongMask)
        {
            case SongFlags.WanderersMinuet: g->Repertoire = (byte)Math.Min(g->Repertoire + 1, MinuetMaxRepertoire); break;
            case SongFlags.ArmysPaeon: g->Repertoire = (byte)Math.Min(g->Repertoire + 1, PaeonMaxRepertoire); break;
            case SongFlags.MagesBallad:
                RecastTimes.Advance(PlayerJob.Level >= 92 ? 36975u : Bloodletter, BalladRefundSeconds);
                break;
            default: return;
        }
        if (PlayerJob.Level >= SoulVoiceLevel)
            g->SoulVoice = (byte)Math.Min(g->SoulVoice + SoulVoicePerRepertoire, SoulVoiceMax);
    }

    internal static bool GrantsBlastArrow(int soulVoice, int level) => soulVoice >= 80 && level >= 86;

    internal static int HasteReduction(SimPlayer player)
    {
        if (player.FindStatus(ArmysMuse) is { } muse)
            return muse.StatusParam switch { 1 => 1, 2 => 2, 3 => 4, >= 4 => 12, _ => 0 };
        var gauge = JobGaugeManager.Instance();
        return player.HasStatus(ArmysPaeonStatus) && gauge != null && (gauge->Bard.SongFlags & SongMask) == SongFlags.ArmysPaeon
            ? Math.Min((int)gauge->Bard.Repertoire, PaeonMaxRepertoire) * 4 : 0;
    }

    internal static int ConsumeCodas(ref SongFlags flags)
    {
        var codas = BitOperations.PopCount((uint)(flags & CodaMask));
        flags &= ~CodaMask;
        return codas;
    }

    internal void ApplyStartingState(System.Collections.Generic.IReadOnlyDictionary<StartingResource, int> resources)
    {
        if (Plugin.Game?.Player is not { Dead: false } player) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var g = &edit.Gauge->Bard;
        var song = (SongFlags)resources.GetValueOrDefault(StartingResource.BardSong);
        var seconds = resources.GetValueOrDefault(StartingResource.BardSongSeconds);
        var coda = PlayerJob.Level >= 90 ? resources.GetValueOrDefault(StartingResource.BardCoda) : 0;
        g->SongFlags = (SongFlags)(coda << 4);
        g->SongTimer = 0;
        g->Repertoire = 0;
        g->SoulVoice = (byte)resources.GetValueOrDefault(StartingResource.BardSoulVoice);
        if (song == 0 || seconds == 0) return;
        g->SongFlags |= song;
        g->SongTimer = (ushort)(seconds * 1000);
        g->Repertoire = (byte)Math.Min(resources.GetValueOrDefault(StartingResource.BardRepertoire),
            song == SongFlags.WanderersMinuet ? 3 : song == SongFlags.ArmysPaeon ? 4 : 0);
        foreach (var member in ActionTargets.FriendlyWithin(player, 50f))
            member.AddStatus(SongStatus(song), seconds, sourceObject: ReferenceEquals(member, player) ? default : player.GameObjectId);
        tickIn = TickSeconds;
    }

    private static ushort SongStatus(SongFlags flags) => (flags & SongMask) switch
    {
        SongFlags.MagesBallad => MagesBalladStatus,
        SongFlags.ArmysPaeon => ArmysPaeonStatus,
        _ => WanderersMinuetStatus,
    };
}

internal sealed class BardTroubadourEffect : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        var level = ctx.CasterIsPlayer ? PlayerJob.Level : Plugin.ObjectTable.LocalPlayer?.Level ?? 100;
        foreach (var member in ActionTargets.FriendlyWithin(ctx.Caster, 30f))
            ApplyTo(member, level);
    }

    internal static void ApplyTo(SimCharacter member, int level)
    {
        if (level < 62 || member.Dead || member.HasStatus(1951) || member.HasStatus(1826)) return;
        member.RemoveStatus(BardStateHandler.TroubadourBuff);
        member.AddStatus(BardStateHandler.TroubadourBuff, 15f, (ushort)(level >= 98 ? 15 : 10));
    }
}
