using System;
using System.Linq;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// What a player action does client-side, standing in for the firewalled server response.
// Composable: leaf effects (Gauge / Status) do the work; wrappers (Combo / Random) gate
// them. Authored via the factory helpers in JobActions (Gauge(...), Status(...), etc.).
internal interface IActionEffect
{
    void Apply(ActionContext ctx);
}

// Per-dispatch state an effect may need. The caster is the local player for a real press, or
// a bot for SimPartyNpc.UseAction.
internal sealed class ActionContext(uint actionId, ulong targetId, SimCharacter caster, Random rng)
{
    public ulong TargetId { get; } = targetId;
    public uint ActionId { get; } = actionId;
    public SimCharacter Caster { get; } = caster;
    // The job gauge and combo state are the local player's alone.
    public bool CasterIsPlayer => Caster is SimPlayer;
    public Random Rng { get; } = rng;
}

// Leaf: add an amount to a job gauge (ResourceGauge.Add clamps to [0, Max]).
internal sealed unsafe class GaugeEffect(ResourceGauge gauge, int amount) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) gauge.Add(edit.Gauge, amount);
    }
}

// Leaf: set a job gauge to an absolute value, clamped like Add.
internal sealed unsafe class SetGaugeEffect(ResourceGauge gauge, int value) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer) return;
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge != null) gauge.Set(edit.Gauge, value);
    }
}

// Leaf: grant a status to the player for `duration` seconds; statusParam: see SimCharacter.AddStatus.
internal sealed class StatusEffect(ushort statusId, float duration, ushort? statusParam = null) : IActionEffect
{
    public void Apply(ActionContext ctx) => ctx.Caster.AddStatus(statusId, duration, statusParam);
}

// Leaf: remove the first dispellable status (Status sheet CanDispel) from each friendly recipient.
// The status is picked at the press and comes off 1.11s later, as the game's does.
internal sealed class DispelEffect : IActionEffect
{
    private const float Delay = 1.11f;

    public void Apply(ActionContext ctx)
    {
        foreach (var member in ActionTargets.Friendly(ctx))
            Dispel(member);
    }

    public static void Dispel(SimCharacter member)
    {
        if (member.ActiveStatuses.FirstOrDefault(s => Natives.Data.Status(s.StatusId) is { CanDispel: true }) is not { } status) return;
        void Remove() => member.RemoveStatus(status.StatusId, sourceObject: status.SourceObject);
        if (Plugin.Game is { } game) game.Events.Add(Delay, Remove);
        else Remove();
    }
}

// Leaf: grant a status to the action's friendly recipients (see ActionTargets).
internal sealed class TargetStatusEffect(ushort statusId, float duration, ushort? statusParam = null, ushort incompatible = 0, ushort secondIncompatible = 0) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var member in ActionTargets.Friendly(ctx))
        {
            if ((incompatible != 0 && member.HasStatus(incompatible)) ||
                (secondIncompatible != 0 && member.HasStatus(secondIncompatible))) continue;
            member.AddStatus(statusId, duration, statusParam);
        }
    }
}

// Leaf: debuff the enemies the action hits (Reprisal).
internal sealed class EnemyStatusEffect(ushort statusId, float duration, ushort? statusParam = null) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var enemy in ActionTargets.Hostile(ctx))
            enemy.AddStatus(statusId, duration, statusParam);
    }
}

// Leaf: the enemy the action hits turns on the caster (Provoke).
internal sealed class ProvokeEffect : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var enemy in ActionTargets.Hostile(ctx)) enemy.Provoke(ctx.Caster);
    }
}

// Wrapper: apply the inner effects only when the action lands as a valid combo continuation.
internal sealed class ComboEffect(IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer || !PlayerCombo.IsActiveContinuation(ctx.ActionId)) return;
        foreach (var e in inner) e.Apply(ctx);
    }
}

// Wrapper: apply the inner effects only once the player's level reaches the action they unlock. A
// trait's Ready status granted below it would turn a button into an action the player can't use yet.
internal sealed class UnlocksEffect(uint actionId, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ctx.CasterIsPlayer && Plugin.ObjectTable.LocalPlayer?.Level < Natives.Data.Action(actionId)?.ClassJobLevel) return;
        foreach (var e in inner) e.Apply(ctx);
    }
}

// Wrapper: apply the inner effects with `chance` probability (procs, e.g. DNC feathers).
internal sealed class RandomEffect(float chance, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ctx.Rng.NextSingle() >= chance) return;
        foreach (var e in inner) e.Apply(ctx);
    }
}

internal sealed class LevelEffect(int level, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ctx.CasterIsPlayer && PlayerJob.Level < level) return;
        foreach (var effect in inner) effect.Apply(ctx);
    }
}

internal sealed class BelowLevelEffect(int level, IActionEffect[] inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer || PlayerJob.Level >= level) return;
        foreach (var effect in inner) effect.Apply(ctx);
    }
}

internal sealed class RecastReductionEffect(float seconds, uint[] actionIds) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (!ctx.CasterIsPlayer) return;
        foreach (var actionId in actionIds) RecastTimes.Advance(actionId, seconds);
    }
}

// Extend an existing timed status without resetting accumulated duration.
internal sealed class StatusExtensionEffect(ushort statusId, float seconds, float maximum, bool existingOnly) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        var existing = ctx.Caster.FindStatus(statusId);
        if (existing == null && existingOnly) return;
        ctx.Caster.AddStatus(statusId, Math.Min(maximum, (existing?.RemainingTime ?? 0f) + seconds));
    }
}

internal sealed class OnHostileHitEffect(IActionEffect inner) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        if (ActionTargets.Hostile(ctx).Count > 0) inner.Apply(ctx);
    }
}

// DoT presentation only, keyed by its actual caster; no outgoing damage simulation.
internal sealed class OwnedBarrierEffect(ushort statusId) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var target in ActionTargets.Friendly(ctx))
        {
            var owner = ctx.Caster.GameObjectId;
            if (statusId == Jobs.SageStateHandler.PrognosisBarrier &&
                target.FindStatus(Jobs.SageStateHandler.DiagnosisBarrier, owner) != null) continue;
            if (statusId == Jobs.SageStateHandler.DiagnosisBarrier)
                target.RemoveStatus(Jobs.SageStateHandler.PrognosisBarrier, sourceObject: owner);
            target.RemoveStatus(statusId, sourceObject: owner);
            target.AddStatus(statusId, 30f, sourceObject: owner);
        }
    }
}

internal sealed class DamageOverTimeEffect(ushort statusId, float duration, ushort incompatible = 0, ushort secondIncompatible = 0, bool targetCentered = false) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var target in ActionTargets.Hostile(ctx.ActionId, ctx.TargetId, ctx.Caster, targetCentered))
        {
            if (incompatible != 0) target.RemoveStatus(incompatible, sourceObject: ctx.Caster.GameObjectId);
            if (secondIncompatible != 0) target.RemoveStatus(secondIncompatible, sourceObject: ctx.Caster.GameObjectId);
            target.AddStatus(statusId, duration, sourceObject: ctx.Caster.GameObjectId);
        }
    }
}

internal sealed class PartyBuffEffect(ushort statusId, float duration, float range, ushort? statusParam = null) : IActionEffect
{
    public void Apply(ActionContext ctx)
    {
        foreach (var member in ActionTargets.FriendlyWithin(ctx.Caster, range))
            if (!member.Dead)
                member.AddStatus(statusId, duration, statusParam, sourceObject: ReferenceEquals(member, ctx.Caster) ? default : ctx.Caster.GameObjectId);
    }
}