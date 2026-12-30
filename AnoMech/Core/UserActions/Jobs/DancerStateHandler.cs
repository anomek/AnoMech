using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed unsafe class DancerStateHandler : IUserActionHandler
{
    internal const uint StandardStep = 15997, TechnicalStep = 15998, FirstStep = 15999, LastStep = 16002;
    internal const uint StandardFinish = 16003, TechnicalFinish = 16004, FinishingMove = 36984;
    internal const uint SaberDance = 16005, ClosedPosition = 16006, Ending = 18073, Devilment = 16011;
    internal const uint Samba = 16012, Improvisation = 16014, Waltz = 16015, ImprovisedFinish = 25789;
    internal const ushort StandardDancing = 1818, TechnicalDancing = 1819, StandardBuff = 1821, TechnicalBuff = 1822;
    internal const ushort PartnerSource = 1823, PartnerTarget = 1824, DevilmentBuff = 1825, Esprit = 1847;
    internal const ushort SambaBuff = 1826, ImprovisationRegen = 2695, RisingRhythm = 2696, ImprovisedBarrier = 2697;
    private const ushort TechnicalEsprit = 1848;
    private const float TechnicalBuffDelay = 0.53f, BotGcd = 2.5f;
    internal const ushort ImprovisationChannel = 1827, ImprovisationLoopTimeline = 7001;
    internal const uint ImprovisationAreaObject = 714;
    internal const float ImprovisationRadius = 8f, ImprovisationVisualDelay = 0.9f;
    private static bool OwnsWorld => Plugin.Game?.Mode is SessionMode.Local or SessionMode.Host;

    private readonly byte[] steps = new byte[4];
    private readonly Dictionary<SimCharacter, float> botGcds = [];
    private readonly HashSet<SimCharacter> actionDrivenBots = [];
    private int stepCount;
    private int completed;
    private SimCharacter? partner;
    private SimPlayer? dancer;
    private float technicalDelay;
    private int technicalBonus;
    private float improvisationTime;
    private float improvisationVisualDelay;
    private IDisposable? improvisationVisual;
    private int rhythm;
    private ActionChannel improvChannel;

    public void OnScenarioStart() => OnSessionEnd();

    public void OnSessionEnd()
    {
        if (dancer is { } player)
        {
            RemovePartner(player);
            StopImprovisation(player);
            player.RemoveStatus(StandardDancing);
            player.RemoveStatus(TechnicalDancing);
        }
        ClearDance();
        dancer = null;
        technicalDelay = 0f;
        botGcds.Clear();
        actionDrivenBots.Clear();
    }

    public void OnAction(ActionType type, uint action, ulong targetId)
    {
        if (PlayerJob.Current != JobId.Dancer || Plugin.Game?.Player is not { Dead: false } player) return;
        if (improvisationTime > 0f && (type != ActionType.Action || action != ImprovisedFinish))
            StopImprovisation(player);
        if (type != ActionType.Action) return;
        dancer = player;
        var level = PlayerJob.Level;

        switch (action)
        {
            case StandardStep:
            case TechnicalStep:
                BeginDance(player, action == StandardStep ? 2 : 4, 15f, 0);
                break;
            case >= FirstStep and <= LastStep when stepCount > 0:
                var progress = AdvanceStep(steps.AsSpan(0, stepCount), completed, action);
                if (progress != completed)
                {
                    completed = progress;
                    SyncDanceGauge();
                }
                break;
            case 15991 or 15995:
                ConsumeProc(player, 2693, 3017);
                break;
            case 15992 or 15996:
                ConsumeProc(player, 2694, 3018);
                break;
            case StandardFinish or 16191 or 16192 when stepCount == 2:
                ApplyStandard(player, StandardBonus(completed), 60f);
                GrantLastDance(player, level);
                EndDance(player);
                break;
            case TechnicalFinish or >= 16193 and <= 16196 when stepCount == 4:
                technicalBonus = TechnicalBonus(completed);
                technicalDelay = TechnicalBuffDelay;
                EndDance(player);
                break;
            case FinishingMove:
                ApplyStandard(player, 5, 60f);
                GrantLastDance(player, level);
                break;
            case ClosedPosition:
                var member = Plugin.Game.World.Party.ActiveMembers()
                    .FirstOrDefault(m => m != player && !m.Dead && (ulong)m.GameObjectId == targetId);
                if (member != null) SetPartner(player, member);
                break;
            case Ending:
                RemovePartner(player);
                break;
            case Devilment:
                Refresh(player, DevilmentBuff, 20f, 20);
                if (partner is { Dead: false } && ActionTargets.FriendlyWithin(player, 30f).Contains(partner))
                    Refresh(partner, DevilmentBuff, 20f, 20, player);
                break;
            case Improvisation:
                improvisationTime = 15f;
                improvisationVisualDelay = ImprovisationVisualDelay;
                rhythm = 0;
                improvChannel = ActionChannel.From(player);
                StartImprovisationStatuses(player);
                RefreshImprovisationRegen(player);
                break;
            case ImprovisedFinish when improvisationTime > 0f:
                foreach (var recipient in ActionTargets.FriendlyWithin(player, 8f).Where(m => !m.Dead))
                    if (OwnsWorld || recipient == player)
                        HealerShield.Apply(recipient, recipient == player ? default : player.GameObjectId, ImprovisedBarrier, (ushort)BarrierPercent(rhythm));
                StopImprovisation(player);
                break;
        }

        var gain = PersonalEsprit(action, level);
        if (gain > 0 && (player.HasStatus(Esprit) || player.HasStatus(TechnicalEsprit)) &&
            ActionTargets.Hostile(action, targetId, player, targetCentered: false).Count > 0)
            AddEsprit(gain);
    }

    public void OnTick(float deltaSeconds)
    {
        if (dancer is not { } player) return;
        if (PlayerJob.Current != JobId.Dancer || player.Dead || Plugin.Game is not { } game || game.Player != player)
        {
            OnSessionEnd();
            return;
        }
        if (game.Paused) return;
        deltaSeconds *= game.EventTimeScale;

        if (partner is { IsActive: false })
            RemovePartner(player);
        if (partner is { Dead: false } && partner.FindStatus(PartnerTarget, player.GameObjectId) == null)
            Refresh(partner, PartnerTarget, 0f, source: player);
        if (stepCount != 0 && !player.HasStatus(stepCount == 2 ? StandardDancing : TechnicalDancing))
            ClearDance();
        if (technicalDelay > 0f && (technicalDelay -= deltaSeconds) <= 0f)
        {
            if (PlayerJob.Level >= 82) Refresh(player, 2698, 30f);
            if (PlayerJob.Level >= 100) Refresh(player, 3869, 30f);
            if (technicalBonus > 0) ApplyTechnical(player, technicalBonus, 20f, playEffect: true);
        }

        if (improvisationTime > 0f)
        {
            improvisationTime -= deltaSeconds;
            if (improvisationTime <= 0f || !player.HasStatus(ImprovisationChannel) || improvChannel.IsInterrupted(player))
                StopImprovisation(player);
            else
            {
                // The retail area object arrives separately from the channel-start reply.
                if (AdvanceImprovisationVisualDelay(ref improvisationVisualDelay, deltaSeconds) && OwnsWorld)
                    improvisationVisual = AreaObjects.Spawn(ImprovisationAreaObject, player.EntityId, ImprovisationRadius,
                        game.World.Coordinates.ToGlobal(improvChannel.Position));
                var stacks = Math.Clamp((int)((15f - improvisationTime) / 3f), 0, 4);
                if (stacks != rhythm)
                {
                    rhythm = stacks;
                    Refresh(player, RisingRhythm, improvisationTime, rhythm);
                    RefreshImprovisationRegen(player);
                }
            }
        }
        if (OwnsWorld) TickBotEsprit(player, deltaSeconds);
    }

    internal void OnPartyAction(SimCharacter member, uint action)
    {
        if (!OwnsWorld || dancer is not { Dead: false } player || member == player || member.Dead ||
            PlayerJob.Current != JobId.Dancer || PlayerJob.Level < 76 ||
            Natives.Data.Action(action) is not { } row || !CanGeneratePartyEsprit(row)) return;
        if (member is SimPartyNpc) actionDrivenBots.Add(member);
        if (HasPartyEsprit(player, member)) RollEsprit();
    }

    private void TickBotEsprit(SimPlayer player, float deltaSeconds)
    {
        if (PlayerJob.Level < 76 || Plugin.Game is not { } game || !Plugin.Condition[ConditionFlag.InCombat] ||
            !game.World.Children.OfType<SimEnemy>().Any(e => e.IsActive && e.Targetable && !e.Dead && e.SpawnConfig.IsHostile))
            return;

        var offset = 0;
        foreach (var member in game.World.Party.ActiveMembers().OfType<SimPartyNpc>())
        {
            offset++;
            if (member.Dead || member.ActionsLocked || actionDrivenBots.Contains(member) || !HasPartyEsprit(player, member))
                continue;
            var remaining = botGcds.GetValueOrDefault(member, BotGcd * offset / 8f) - deltaSeconds;
            if (remaining <= 0f)
            {
                RollEsprit();
                remaining += BotGcd;
            }
            botGcds[member] = remaining;
        }
    }

    private bool HasPartyEsprit(SimPlayer player, SimCharacter member)
        => member.FindStatus(TechnicalEsprit, player.GameObjectId) != null ||
            member == partner && member.FindStatus(Esprit, player.GameObjectId) != null;

    internal static bool CanGeneratePartyEsprit(ActionRow action)
    {
        if (action.Id is >= StandardStep and <= LastStep or 7427 or 25831 or 36992)
            return false;
        return action.ActionCategory switch
        {
            3 => action.CanTargetHostile || action.EffectRange > 0 && action.AttackType != 0,
            // Friendly AoE heals also have a radius and the Magic attack type.
            2 => action.CanTargetHostile || action.Id is 139 or 25860 or 16539 or 25882 or
                24297 or 24315 or 37032 or 16458 or 3621 or 16468,
            _ => false,
        };
    }

    private static void RollEsprit()
    {
        if (Random.Shared.NextSingle() < 0.20f) AddEsprit(10);
    }

    private static void AddEsprit(int gain)
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) JobActions.DncEsprit.Add(edit.Gauge, gain);
    }

    internal void ApplyStartingState(SimPlayer player, SimCharacter? chosenPartner, int count, int progress, int time)
    {
        dancer = player;
        if (chosenPartner is { Dead: false } && chosenPartner != player) SetPartner(player, chosenPartner);
        if (player.FindStatus(StandardBuff) is { } standard)
            ApplyStandard(player, StandardBonus(standard.Stacks), standard.RemainingTime);
        if (player.FindStatus(TechnicalBuff) is { } technical)
            ApplyTechnical(player, TechnicalBonus(technical.Stacks), technical.RemainingTime);
        if (player.FindStatus(DevilmentBuff) is { } devilment)
        {
            var duration = devilment.RemainingTime;
            Refresh(player, DevilmentBuff, duration, 20);
            if (partner is { } member && ActionTargets.FriendlyWithin(player, 30f).Contains(member))
                Refresh(member, DevilmentBuff, duration, 20, player);
        }
        if (count != 0 && time > 0) BeginDance(player, count, time, progress);
    }

    private void BeginDance(SimPlayer player, int count, float time, int progress)
    {
        stepCount = count;
        completed = Math.Clamp(progress, 0, count);
        SeedSteps(steps, count, Random.Shared);
        SyncDanceGauge();
        Refresh(player, count == 2 ? StandardDancing : TechnicalDancing, time);
    }

    private void EndDance(SimPlayer player)
    {
        player.RemoveStatus(stepCount == 2 ? StandardDancing : TechnicalDancing);
        ClearDance();
    }

    private void ClearDance()
    {
        if (stepCount == 0) return;
        stepCount = completed = 0;
        Array.Clear(steps);
        if (PlayerJob.Current == JobId.Dancer) SyncDanceGauge();
    }

    private void SyncDanceGauge()
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        steps.AsSpan().CopyTo(edit.Gauge->Dancer.DanceSteps);
        edit.Gauge->Dancer.StepIndex = (byte)completed;
    }

    private void SetPartner(SimPlayer player, SimCharacter member)
    {
        RemovePartner(player);
        partner = member;
        Refresh(player, PartnerSource, 0f);
        Refresh(member, PartnerTarget, 0f, source: player);
    }

    private void RemovePartner(SimPlayer player)
    {
        if (partner == null) return;
        if (OwnsWorld)
        {
            partner.RemoveStatus(PartnerTarget, sourceObject: player.GameObjectId);
            partner.RemoveStatus(StandardBuff, sourceObject: player.GameObjectId);
            partner.RemoveStatus(Esprit, sourceObject: player.GameObjectId);
            partner.RemoveStatus(DevilmentBuff, sourceObject: player.GameObjectId);
        }
        player.RemoveStatus(PartnerSource);
        partner = null;
    }

    private void ApplyStandard(SimPlayer player, int bonus, float duration)
    {
        if (bonus == 0) return;
        Refresh(player, StandardBuff, duration, bonus);
        var espritUnlocked = PlayerJob.Level >= 76;
        if (espritUnlocked) Refresh(player, Esprit, duration);
        if (partner is not { Dead: false } || !ActionTargets.FriendlyWithin(player, 30f).Contains(partner)) return;
        Refresh(partner, StandardBuff, duration, bonus, player);
        if (espritUnlocked) Refresh(partner, Esprit, duration, source: player);
    }

    private static void ApplyTechnical(SimPlayer player, int bonus, float duration, bool playEffect = false)
    {
        var members = ActionTargets.FriendlyWithin(player, 30f).Where(m => !m.Dead && (OwnsWorld || m == player)).ToArray();
        foreach (var member in members)
        {
            Refresh(member, TechnicalBuff, duration, bonus, player);
            if (PlayerJob.Level >= 76) Refresh(member, TechnicalEsprit, duration, source: player);
        }
        if (playEffect && OwnsWorld)
        {
            var proxy = Natives.BattleCharas.LocalPlayer;
            var action = TechnicalBuffAction(bonus);
            var targets = members.Select(member => new ActionEffectTarget(member.GameObjectId,
                [ActionEffectEntry.StatusGain(TechnicalBuff, (byte)bonus)])).ToArray();
            proxy.ReceiveActionEffect(new ActionEffectData(action, ActionType.Action, 0.1f, (ushort)action,
                0, 0, proxy.Rotation, proxy.Position, proxy.GameObjectId, targets));
        }
    }

    private void StopImprovisation(SimPlayer player)
    {
        improvisationTime = 0f;
        improvisationVisualDelay = 0f;
        improvisationVisual?.Dispose();
        improvisationVisual = null;
        rhythm = 0;
        ClearImprovisationStatuses(player);
    }

    internal static bool AdvanceImprovisationVisualDelay(ref float remaining, float deltaSeconds)
        => remaining > 0f && (remaining -= deltaSeconds) <= 0f;

    internal static void StartImprovisationStatuses(SimCharacter player)
    {
        Refresh(player, ImprovisationChannel, 15f, ImprovisationLoopTimeline);
        Refresh(player, RisingRhythm, 15f);
    }

    internal static ActionEffectData ImprovisationEffect(GameObjectId self, Vector3 position, float rotation, ushort sequence)
    {
        var channel = new ActionEffectEntry(0x0F, 0, 0, (byte)(ImprovisationLoopTimeline & 0xFF), 0, 0x80, ImprovisationChannel);
        return new(Improvisation, ActionType.Action, 0.6f, (ushort)Improvisation, 0, 0, rotation, position,
            AnimationTarget: self, Targets: [new(self, [channel])], SourceSequence: sequence);
    }

    internal static void ClearImprovisationStatuses(SimCharacter player)
    {
        player.RemoveStatus(RisingRhythm);
        player.RemoveStatus(ImprovisationChannel);
    }

    private void RefreshImprovisationRegen(SimPlayer player)
    {
        foreach (var recipient in ActionTargets.FriendlyWithin(player, 8f).Where(m => !m.Dead))
        {
            Refresh(recipient, ImprovisationRegen, 15f, source: player);
        }
    }

    private static void Refresh(SimCharacter recipient, ushort id, float duration, int param = 0, SimPlayer? source = null)
    {
        var sourceObject = source == null || recipient == source ? default : source.GameObjectId;
        if (source != null && recipient != source && !OwnsWorld) return;
        recipient.RemoveStatus(id, sourceObject: sourceObject);
        recipient.AddStatus(id, duration, (ushort)param, sourceObject);
    }

    internal IReadOnlyList<SimCharacter> WaltzRecipients(SimPlayer player)
    {
        var members = ActionTargets.FriendlyWithin(player, 5f).Where(m => !m.Dead).ToList();
        if (partner is { Dead: false }) members.AddRange(ActionTargets.FriendlyWithin(partner, 5f).Where(m => !m.Dead));
        return members;
    }

    private static void GrantLastDance(SimPlayer player, int level)
    {
        if (level >= 92) Refresh(player, 3867, 30f);
    }

    internal static void ConsumeProc(SimCharacter player, ushort silken, ushort flourishing)
        => player.RemoveStatus(player.HasStatus(silken) ? silken : flourishing);

    internal static bool IsDanceAction(uint id)
        => id is >= StandardStep and <= TechnicalFinish or >= 16191 and <= 16196;

    internal static bool PreservesCombo(uint id)
        => IsDanceAction(id) || id is 15991 or 15992 or 15995 or 15996 or SaberDance or 25790 or 25792 or 36983 or FinishingMove or 36985;

    internal static float DanceGcd(uint id) => id switch
    {
        >= FirstStep and <= LastStep => 1f,
        _ when IsDanceAction(id) => 1.5f,
        _ => 0f,
    };

    internal static uint FinishAction(bool technical, int steps) => (technical, steps) switch
    {
        (false, 0) => StandardFinish,
        (true, 0) => TechnicalFinish,
        (false, _) => 16190u + (uint)steps,
        _ => 16192u + (uint)steps,
    };

    internal static int AdvanceStep(ReadOnlySpan<byte> steps, int completed, uint action)
        => completed < steps.Length && action == FirstStep + steps[completed] - 1 ? completed + 1 : completed;

    internal static void SeedSteps(Span<byte> destination, int count, Random random)
    {
        Span<byte> available = [1, 2, 3, 4];
        random.Shuffle(available);
        destination.Clear();
        available[..count].CopyTo(destination);
    }

    internal static int StandardBonus(int steps) => steps == 2 ? 5 : 2 * steps;
    internal static int TechnicalBonus(int steps) => steps == 4 ? 5 : steps;
    internal static uint TechnicalBuffAction(int bonus) => bonus == 5 ? 33218u : 33214u + (uint)bonus;
    internal static int BarrierPercent(int stacks) => stacks == 4 ? 10 : 5 + stacks;

    internal static int PersonalEsprit(uint action, int level) => (action, level) switch
    {
        (_, < 76) => 0,
        (15991 or 15992 or 15995 or 15996, >= 84) => 10,
        (>= 15989 and <= 15996, _) => 5,
        _ => 0,
    };
}

internal sealed class DancerSambaEffect : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        var level = ctx.CasterIsPlayer ? PlayerJob.Level : Plugin.ObjectTable.LocalPlayer?.Level ?? 100;
        foreach (var member in ActionTargets.FriendlyWithin(ctx.Caster, 30f))
        {
            if (member.Dead || member.HasStatus(1934) || member.HasStatus(1951)) continue;
            member.AddStatus(DancerStateHandler.SambaBuff, 15f, (ushort)(level >= 98 ? 15 : 10),
                sourceObject: ReferenceEquals(member, ctx.Caster) ? default : ctx.Caster.GameObjectId);
        }
    }
}
