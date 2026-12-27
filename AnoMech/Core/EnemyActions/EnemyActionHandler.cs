using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.EnemyActions;

// Runs EnemyActions for one caster, an enemy or a party member: the visuals go out as its
// SimCast's packets, everything mechanical goes on the scenario's EventScheduler.
internal sealed class EnemyActionHandler(SimCharacter caster, SimCast cast, SimWorld world)
{
    private string CasterName => caster switch
    {
        SimEnemy enemy => enemy.DisplayName,
        ISimPartyMember member => member.Role.ToString(),
        _ => caster.GetType().Name,
    };

    private EnemyActionCast? casting;
    private EnemyActionCast? releasing;

    // From a cast's start until its ActionEffect: the bar ends ActionEffectOffset before it, and
    // the caster stays put through that gap.
    public bool AwaitingRelease => releasing is not null;

    public void Start(EnemyAction action, CastTarget at, byte animationVariation)
    {
        if (caster.Dead || !at.TryAim(world.Party, out var target)) return;
        var handle = new EnemyActionCast();
        var id = action.ActionId;
        var location = at.Location;
        var sheetRow = Natives.Data.Action(id);
        var sheetCastTime = sheetRow?.CastSeconds ?? 0f;
        var castTime = action.Cast.CastSecondsOverride ?? MathF.Max(0f, sheetCastTime - CastSpec.ActionEffectOffset);
        // Only a ground-target action goes out without a target; any other action aimed at a point
        // still targets its caster, or the client never applies the effect (no flytext until despawn).
        // A ground-target action is always aimed at a point: cast at a character or at nothing, it
        // takes where that character, or the caster, stands as it starts. The character stays the
        // action's target for its effects.
        if (location is null && sheetRow?.TargetArea == true) location = (target ?? caster).Position;
        GameObjectId? castTarget = location is not null && sheetRow?.TargetArea == true ? null : (target ?? caster).GameObjectId;
        // Cast at no one and nowhere, it's aimed at its caster, which a single-target action then hits.
        if (location is null) target ??= caster;
        DiagnosticLog.Info(
            $"[EnemyAction] Cast: {Natives.Data.ActionName(id)} ({id}) by {CasterName} from ({caster.Position.X:F1},{caster.Position.Z:F1}) castSeconds={castTime:F2}.");

        if (castTime > 0f)
        {
            casting = handle;
            releasing = handle;
            cast.NativeCast(id, ActionType.Action, action.Cast.OmenDelay, castTime, interruptible: false,
                rotation: CastRotation(action, target, location), position: location, targetId: castTarget);
        }

        // Resolve goes first: an instant action runs both inline, and the ActionEffect carries the hits.
        var delivery = new Delivery();
        var resolveAt = castTime + action.Timing.ResolveSnapshotOffset;
        var releaseAt = action.Cast.CastSecondsOverride is { } bar ? bar + CastSpec.ActionEffectOffset : sheetCastTime;
        Schedule(resolveAt, () =>
        {
            if (handle.IsCancelled) return;
            if (casting == handle) casting = null;
            Resolve(action, target, at.Originator, location, delivery, MathF.Max(0f, releaseAt - resolveAt));
        });
        Schedule(releaseAt, () =>
        {
            if (releasing == handle) releasing = null;
            if (handle.IsCancelled) return;
            if (casting == handle) casting = null;
            Release(action, target, location, castTarget, animationVariation, delivery);
        });
    }

    // False when nothing was on its bar.
    public bool CancelCast(CastCancelReason reason)
    {
        if (casting is not { } handle) return false;
        casting = null;
        if (releasing == handle) releasing = null;
        handle.Cancelled();
        cast.Cancel(reason);
        return true;
    }

    // The server aims a cast on another character at it, whichever way the caster faces.
    private float CastRotation(EnemyAction action, SimCharacter? target, Vector3? location)
    {
        if (location is null && target is not null && target != caster) return caster.Placement().Face(target.Position).Rotation;
        return caster.Rotation + action.Cast.Rotation;
    }

    // Faces a target first: the packet carries the caster's rotation. A ground location doesn't turn
    // the caster, since the game aims some lines from behind it, and an action with Cast.FaceTarget
    // off keeps its facing for any target. Some actions animate only when delivered to a target, but one outside
    // CharacterManager null-derefs ApplyAll.
    private void Release(EnemyAction action, SimCharacter? target, Vector3? location, GameObjectId? castTarget, byte animationVariation, Delivery delivery)
    {
        var id = action.ActionId;
        if (target == caster) target = null;
        // The client plays the release along the caster's model facing, not the packet's rotation, and
        // a turn reaches the model only on the next flush, so an unseen helper snaps to its target.
        if (action.Cast.FaceTarget && target is not null)
        {
            if (caster is SimEnemy { SpawnConfig.Visibility: SpawnVisibility.InvisibleHelper } helper)
                helper.SetRotation(caster.Placement().Face(target.Position).Rotation);
            else
                caster.Face(target.Position);
        }
        var outcomes = delivery.Outcomes
            .Where(o => o.Damage is not null || o.Instakilled || o.Push is not null || o.Dodged || o.StatusGains.Count > 0 || o.StatusLosses.Count > 0).ToList();
        var listed = new List<SimCharacter>();
        // Retail lists the caster, with nothing done to it, of a single-target action aimed at itself
        // and of a ground circle; a single-target action aimed at a ground point lists no one. A
        // character it's aimed at is listed only if the area caught them: not a donut's holder, nor
        // one AreaSpec.AdjustTargets leaves out.
        var castType = action.Area.CastTypeOverride ?? Natives.Data.Action(id)?.CastType;
        if (castType is CastType.SingleTarget && castTarget is not null) listed.Add(target ?? caster);
        else if (castType is CastType.GroundCircle) listed.Add(caster);
        else if (target is not null && delivery.Hits?.Contains(target) != false) listed.Add(target);
        // The caster is listed only as the cast's target; what the action does to its state rides on
        // whoever comes first.
        listed.AddRange(outcomes.Select(o => o.Target).Where(t => t != caster));
        // Everyone else the area caught, with nothing done to them: the marker alone.
        listed.AddRange((delivery.Hits ?? []).Where(t => t != caster));
        var targets = new List<ActionEffectTarget>();
        var confirmations = new List<(SimCharacter Target, byte Index)>();
        var statusConfirmations = new List<(SimCharacter Target, byte Index)>();
        foreach (var who in listed.Distinct())
        {
            if (!Natives.BattleCharas.IsInCharacterManager(who.GameObjectId.ObjectId)) continue;
            var outcome = outcomes.FirstOrDefault(o => o.Target == who);
            var first = targets.Count == 0;
            var effects = new List<ActionEffectEntry>();
            if (first && delivery.Unknown3D) effects.Add(ActionEffectEntry.Unknown3D());
            // A hit for 0 gets an EffectResult only when the action changes the target's statuses.
            var statusesChanged = outcome is not null && (outcome.StatusGains.Exists(g => !g.Unchanged) || outcome.StatusLosses.Count > 0);
            if (outcome?.Instakilled == true)
            {
                effects.Add(ActionEffectEntry.Instakill());
                confirmations.Add((who, (byte)targets.Count));
            }
            else if (outcome?.Damage is { } damage)
            {
                effects.Add(ActionEffectEntry.Damage(damage.Amount, damage.Type.AttackType, damage.Type.Aspect));
                if (damage.Amount > 0 || statusesChanged) confirmations.Add((who, (byte)targets.Count));
            }
            // A knockback that deals nothing still gets a typeless zero hit; an NPC's gets only its
            // Knockback entry, and a push without a Knockback row lists the target with nothing.
            else if (outcome?.Push is { KnockbackRow: not null } && who is ISimPartyMember)
            {
                effects.Add(ActionEffectEntry.Damage(0, 0, 0));
                if (statusesChanged) confirmations.Add((who, (byte)targets.Count));
            }
            else if (outcome?.Dodged == true)
                effects.Add(ActionEffectEntry.Dodge());
            foreach (var (statusId, param) in outcome?.StatusLosses ?? [])
                effects.Add(ActionEffectEntry.StatusLoss(statusId, param));
            foreach (var (statusId, param, amplitude, unchanged) in outcome?.StatusGains.Take(MaxEffectsPerTarget - 3) ?? [])
                effects.Add(unchanged
                    ? ActionEffectEntry.StatusRefresh(statusId, param, amplitude)
                    : ActionEffectEntry.StatusGain(statusId, param, amplitude));
            if (outcome?.Push?.KnockbackRow is { } row)
                effects.Add(ActionEffectEntry.Knockback(row));
            if (first) effects.AddRange(delivery.CasterStates.Select(c => c.Entry));
            effects.Add(ActionEffectEntry.ActionMarker(id));
            if (outcome?.ChangedSlots.Count > 0) statusConfirmations.Add((who, (byte)targets.Count));
            targets.Add(new ActionEffectTarget(who.GameObjectId, effects));
        }
        delivery.Sequence = cast.NativeActionEffect(
            id, action.Cast.AnimationLock, (ushort)id, animationVariation, ActionType.Action, 0,
            rotation: caster.Rotation + action.Cast.Rotation, position: castTarget is null ? location : null, animationTargetId: castTarget, targets: targets);
        delivery.Confirmations = confirmations;
        delivery.StatusConfirmations = statusConfirmations;
        if (delivery.ImpactDue) Impact(delivery);
    }

    private void Resolve(EnemyAction action, SimCharacter? target, SimCharacter? originator, Vector3? location, Delivery delivery, float releaseDelay)
    {
        var party = world.Party;
        var origin = target is not null && target != caster && IsDirectional(action)
            ? caster.Placement().Face(target.Position)
            : target?.Placement()
              ?? (location is { } at ? new Placement(at, caster.Rotation) : caster.Placement());
        var ctx = new EnemyActionContext(action, caster, target, originator, origin, party, releaseDelay);

        // A party member's own action never hits them.
        IReadOnlyList<SimCharacter> hits = IsSingleTarget(action)
            ? (target is { } aimed && aimed.IsAlive() ? [aimed] : [])
            : AreaHits(action, origin, origin.Position == caster.Position ? caster.HitboxRadius : 0f, party)
                .Where(h => h != caster).ToList();
        if (action.Area.AdjustTargets is { } adjust) hits = adjust.Adjust(ctx, hits);
        if (!IsSingleTarget(action))
            ctx.NpcHits = NpcAreaHits(action, origin, origin.Position == caster.Position ? caster.HitboxRadius : 0f);
        DiagnosticLog.Info(
            $"[EnemyAction] Resolve: {Natives.Data.ActionName(action.ActionId)} at ({origin.Position.X:F1},{origin.Position.Z:F1}) rot={origin.Rotation:F3} -- {hits.Count} target(s): "
            + string.Join(", ", hits.Select(t => (t as ISimPartyMember)?.Role.ToString() ?? "?")));

        foreach (var effect in action.Effects)
            effect.Apply(ctx, hits);
        world.SimEvents.Raise(new ActionResolved(action, caster, origin, hits, ctx.NpcHits, hits.Where(ctx.IsKilled).ToList(), releaseDelay));

        delivery.Hits = hits;
        delivery.Outcomes = ctx.Outcomes;
        delivery.CasterStates = ctx.CasterStates;
        delivery.Unknown3D = ctx.Unknown3D;
        foreach (var (status, revealAt, announceGain) in ctx.HiddenStatuses)
            Schedule(revealAt, () => status.Reveal(announceGain));
        foreach (var (who, statusId, announceLoss, listed) in ctx.ImpactRemovals)
            Schedule(action.Timing.ImpactDelay, () =>
            {
                if (who.IsAlive()) who.FindStatus(statusId)?.Despawn(announceLoss, listed);
            });
        // After the statuses it confirms, ahead of the deaths it shares a time with, so the killing
        // hit lands on a living target.
        if (ctx.Outcomes.Any(o => o.Damage is not null || o.Instakilled || o.ChangedSlots.Count > 0) || ctx.CasterStates.Count > 0)
            Schedule(action.Timing.ImpactDelay, () => Impact(delivery));
        foreach (var outcome in ctx.Outcomes)
        {
            var who = outcome.Target;
            if (outcome.Push is { } push)
            {
                // A player's client slides itself by the row; an NPC goes as far as the server lets it.
                Schedule(push.Delay ?? action.Timing.ImpactDelay, () =>
                {
                    if (push.KnockbackRow is { } row && who is ISimPartyMember) who.Knockback(push.From, row);
                    else if (push.Speed > 0f)
                    {
                        var distance = who is ISimPartyMember ? push.Distance : world.NpcPushDistance(who.Position, push.From, push.Distance);
                        who.Push(push.From, distance, distance / push.Speed);
                    }
                });
            }
            if (outcome.Killed)
                Schedule(action.Timing.ImpactDelay, () => who.Die(action.ActionId, Explain(action.DeathExplanation, outcome.Explanation)));
        }
    }

    // The ActionEffect's limit; damage, knockback and the marker take three.
    private const int MaxEffectsPerTarget = 8;

    private static IReadOnlyList<SimCharacter> AreaHits(EnemyAction action, Placement origin, float casterHitboxRadius, SimParty party)
    {
        var query = new AoeQuery(action.ActionId, origin, action.Cast.Rotation + action.Area.Rotation, action.Area.Size, action.Area.CastTypeOverride, casterHitboxRadius);
#if DEBUG
        AnoMech.Windows.DamageDebugWindow.Instance?.Record(query);
#endif
        return query.Run(party.Find);
    }

    // Unlike a player, whose center has to be inside, an NPC is hit anywhere on its hitbox.
    private IReadOnlyList<SimEnemy> NpcAreaHits(EnemyAction action, Placement origin, float casterHitboxRadius)
    {
        var query = new AoeQuery(action.ActionId, origin, action.Cast.Rotation + action.Area.Rotation, action.Area.Size, action.Area.CastTypeOverride, casterHitboxRadius);
        return world.Children.OfType<SimEnemy>()
            .Where(e => e != caster && e.IsAlive() && query.SignedDistance(e.Position) <= e.HitboxRadius)
            .ToList();
    }

    // No area, only the cast target is hit.
    private static bool IsSingleTarget(EnemyAction action)
        => (action.Area.CastTypeOverride ?? Natives.Data.Action(action.ActionId)?.CastType) is CastType.SingleTarget;

    // Cones and lines.
    private static bool IsDirectional(EnemyAction action)
        => (action.Area.CastTypeOverride ?? Natives.Data.Action(action.ActionId)?.CastType)
            is CastType.Cone2 or CastType.Cone or CastType.Rectangle2 or CastType.Rectangle or CastType.Charge;

    private static string? Explain(string? action, string? hit)
        => action is null ? hit : hit is null ? action : $"{action}; {hit}";

    // The EffectResults that make the client apply a target's entries, flytext included: the full
    // one, with its status slots, for a target whose statuses changed; outside the party it is all
    // that shows them. Then the caster's state changes. An impact due before the ActionEffect went
    // out waits for it.
    private void Impact(Delivery delivery)
    {
        delivery.ImpactDue = delivery.Sequence == 0;
        if (delivery.ImpactDue) return;
        foreach (var (who, index) in delivery.StatusConfirmations)
            if (who.Proxy is { Exists: true } chara)
                chara.ReceiveEffectResult(delivery.Sequence, index, chara.Health, Slots(delivery.Outcomes.First(o => o.Target == who)));
        foreach (var (who, index) in delivery.Confirmations)
            if (!delivery.StatusConfirmations.Any(c => c.Target == who) && who.Proxy is { Exists: true } chara)
                chara.ReceiveEffectResult(delivery.Sequence, index, chara.Health);
        if (!caster.Dead)
            foreach (var (_, apply) in delivery.CasterStates)
                apply(caster);
    }

    // A slot taken by a status and freed by another goes out once, as the one holding it.
    private static List<EffectResultStatus> Slots(EnemyActionContext.TargetOutcome outcome)
        => outcome.ChangedSlots
            .GroupBy(s => s.Slot)
            .Select(g => g.FirstOrDefault(s => s.IsActive) ?? g.First())
            .Select(s => new EffectResultStatus((byte)s.Slot, s.IsActive
                ? new StatusSlot(s.StatusId, s.StatusParam, s.RemainingTime, (s.ShownSource ?? s.SourceObject).ObjectId)
                : default))
            .ToList();

    // Resolve's outcomes, for the ActionEffect; the ActionEffect's ids, for the EffectResults.
    private sealed class Delivery
    {
        public IReadOnlyCollection<EnemyActionContext.TargetOutcome> Outcomes = [];
        // Null while unresolved: a snapshot after the ActionEffect.
        public IReadOnlyList<SimCharacter>? Hits;
        public IReadOnlyList<(ActionEffectEntry Entry, Action<SimCharacter> Apply)> CasterStates = [];
        public bool Unknown3D;
        public uint Sequence;
        public IReadOnlyList<(SimCharacter Target, byte Index)> Confirmations = [];
        public IReadOnlyList<(SimCharacter Target, byte Index)> StatusConfirmations = [];
        public bool ImpactDue;
    }

    // Anything due now runs inline: an instant action resolves inside the Cast() call, so casts
    // issued in one timeline event see each other's statuses in call order.
    private void Schedule(float delay, Action run)
    {
        if (delay <= 0f) run();
        else world.Events.Add(delay, run);
    }
}
