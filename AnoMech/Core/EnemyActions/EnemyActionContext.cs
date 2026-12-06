using System;
using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// One resolve of one cast, shared by its effects in list order. What it decides for each target
// becomes that target's entries in the ActionEffect.
public sealed class EnemyActionContext
{
    // Never removed from, so it enumerates in insertion order.
    private readonly Dictionary<SimCharacter, TargetOutcome> outcomes = [];
    private readonly List<(SimStatus Status, float RevealAt, bool AnnounceGain)> hiddenStatuses = [];
    private readonly List<(SimCharacter, ushort, bool, bool)> impactRemovals = [];
    private readonly List<(ActionEffectEntry Entry, Action<SimCharacter> Apply)> casterStates = [];

    // Surecast, Arm's Length, Inner Strength.
    internal static readonly ushort[] KnockbackImmunityStatuses = [160, 1209, 2663];

    internal EnemyActionContext(EnemyAction action, SimCharacter caster, SimCharacter? target, SimCharacter? originator, Placement origin, SimParty party, float releaseDelay)
    {
        this.releaseDelay = releaseDelay;
        Action = action;
        Caster = caster;
        Target = target;
        Originator = originator;
        Origin = origin;
        Party = party;
    }

    // From this resolve to the ActionEffect: a cast's CastSpec.ActionEffectOffset, 0 for an instant action.
    private readonly float releaseDelay;

    public EnemyAction Action { get; }
    // An enemy, or a party member using an action through SimParty.Act.
    public SimCharacter Caster { get; }
    public SimCharacter? Target { get; }
    // The player the action comes out of; see CastTarget.Originator.
    public SimCharacter? Originator { get; }
    public Placement Origin { get; }
    public SimParty Party { get; }

    // The NPCs the area caught, the caster aside; effects reach them only through OnNpcs.
    public IReadOnlyList<SimEnemy> NpcHits { get; internal set; } = [];

    // Decided now; the character dies to this action after TimingSpec.ImpactDelay. The first kill wins.
    public void Kill(SimCharacter who, string? explanation = null)
    {
        var outcome = Outcome(who);
        if (outcome.Killed) return;
        outcome.Killed = true;
        outcome.Explanation = explanation;
    }

    public bool IsKilled(SimCharacter who) => outcomes.TryGetValue(who, out var outcome) && outcome.Killed;

    // Killed with no damage: the ActionEffect carries an instakill entry instead of a hit.
    public void Instakill(SimCharacter who, string? explanation = null)
    {
        Outcome(who).Instakilled = true;
        Kill(who, explanation);
    }

    // The largest hit is the one shown.
    public void ShowDamage(SimCharacter who, uint amount, DamageType type)
    {
        var outcome = Outcome(who);
        if (outcome.Damage is not { } shown || amount > shown.Amount) outcome.Damage = (amount, type);
    }

    // Decided now; moves the character after `delay` (null = TimingSpec.ImpactDelay), unless it died
    // meanwhile. knockbackRow goes into the ActionEffect; null for a push with no Knockback sheet
    // row. The first push wins. Unless ignoresKbi, a knockback immunity status stops it.
    public void Knockback(SimCharacter who, float distance, float speed, float? delay = null, uint? knockbackRow = null, bool ignoresKbi = true)
    {
        if (!ignoresKbi && Array.Exists(KnockbackImmunityStatuses, who.HasStatus)) return;
        var row = knockbackRow is { } id ? Natives.Data.Knockback(id) : null;
        var from = row switch
        {
            { AwayFromTarget: true } when Target is not null => Target.Position,
            // Pushed along the caster's facing: away from a point right behind the pushed one.
            { Direction: 3 } => who.Position - new System.Numerics.Vector3(System.MathF.Sin(Caster.Rotation), 0f, System.MathF.Cos(Caster.Rotation)),
            _ => Caster.Position,
        };
        Outcome(who).Push ??= new Push(from, distance, speed, delay, knockbackRow);
    }

    // Shown as a dodge, for one who escaped the action, e.g. by facing a gaze correctly.
    public void Dodge(SimCharacter who) => Outcome(who).Dodged = true;

    // Applied now, so effects after this one see it, and shown to the client, from the caster, with
    // the ActionEffect. atImpact: shown only with the EffectResult at TimingSpec.ImpactDelay, as
    // always for a character outside the party, whom retail sends no status list for it. Either way
    // the full duration runs from when it shows. statusParam: see SimCharacter.AddStatus; amplitude and
    // inActionEffect: see EnemyActionEffects.ApplyStatus.
    public void AddStatus(SimCharacter who, ushort statusId, float duration = 0f, bool atImpact = false,
        ushort? statusParam = null, int amplitude = 0, bool inActionEffect = true)
    {
        var shownAtImpact = atImpact || who is not ISimPartyMember;
        var revealAt = shownAtImpact ? MathF.Max(Action.Timing.ImpactDelay, releaseDelay) : releaseDelay;
        var delay = duration > 0f ? revealAt : 0f;
        var hidden = revealAt > 0f;
        var unchanged = who.FindStatus(statusId)?.IsUnchangedBy(duration + delay, statusParam ?? 0) == true;
        var status = who.AddStatusFromAction(statusId, duration + delay, statusParam, hidden, announceGain: !inActionEffect,
            listed: !ShownByEffectResultAlone(who, inActionEffect), Action, Caster);
        if (status is not { Slot: >= 0 }) return;
        status.ShownAsFrom(Caster);
        var outcome = Outcome(who);
        if (inActionEffect && !SimOnlyStatus.Is(statusId)) outcome.StatusGains.Add((statusId, status.StatusParam, amplitude, unchanged));
        if (inActionEffect && !unchanged || who is not ISimPartyMember) outcome.ChangedSlots.Add(status);
        if (status.Hidden) hiddenStatuses.Add((status, revealAt, !inActionEffect));
    }

    // Taken off now, or at TimingSpec.ImpactDelay (always, for a character outside the party) unless
    // the character died meanwhile. inActionEffect: see EnemyActionEffects.RemoveStatus.
    public void RemoveStatus(SimCharacter who, ushort statusId, bool atImpact = false, bool inActionEffect = true)
    {
        var held = who.FindStatus(statusId);
        if (held is { Slot: >= 0 })
        {
            var outcome = Outcome(who);
            if (inActionEffect) outcome.StatusLosses.Add((statusId, held.StatusParam));
            if (inActionEffect || who is not ISimPartyMember) outcome.ChangedSlots.Add(held);
        }
        if (atImpact || who is not ISimPartyMember) impactRemovals.Add((who, statusId, !inActionEffect, !ShownByEffectResultAlone(who, inActionEffect)));
        else held?.Despawn(announceLoss: !inActionEffect);
    }

    // A party member gets the status list with every change; anyone else gets none for a change the
    // ActionEffect lists, only the EffectResult.
    private static bool ShownByEffectResultAlone(SimCharacter who, bool inActionEffect) => inActionEffect && who is not ISimPartyMember;

    public void RemoveStatusAtImpact(SimCharacter who, ushort statusId) => RemoveStatus(who, statusId, atImpact: true, inActionEffect: false);

    // The entry goes on the ActionEffect's first target; apply runs on the caster at impact.
    internal void ChangeCasterState(ActionEffectEntry entry, Action<SimCharacter> apply) => casterStates.Add((entry, apply));

    internal bool Unknown3D { get; set; }

    internal IReadOnlyCollection<TargetOutcome> Outcomes => outcomes.Values;
    internal IReadOnlyList<(SimStatus Status, float RevealAt, bool AnnounceGain)> HiddenStatuses => hiddenStatuses;
    internal IReadOnlyList<(SimCharacter Who, ushort StatusId, bool AnnounceLoss, bool Listed)> ImpactRemovals => impactRemovals;
    internal IReadOnlyList<(ActionEffectEntry Entry, Action<SimCharacter> Apply)> CasterStates => casterStates;

    private TargetOutcome Outcome(SimCharacter who)
    {
        if (outcomes.TryGetValue(who, out var outcome)) return outcome;
        outcome = new TargetOutcome(who);
        outcomes.Add(who, outcome);
        return outcome;
    }

    internal sealed class TargetOutcome(SimCharacter target)
    {
        public SimCharacter Target { get; } = target;
        public (uint Amount, DamageType Type)? Damage { get; set; }
        public bool Killed { get; set; }
        public bool Instakilled { get; set; }
        public bool Dodged { get; set; }
        public string? Explanation { get; set; }
        public Push? Push { get; set; }
        // Unchanged: SimStatus.IsUnchangedBy, sent as ActionEffectEntry.StatusRefresh.
        public List<(ushort StatusId, ushort Param, int Amplitude, bool Unchanged)> StatusGains { get; } = [];
        public List<(ushort StatusId, ushort Param)> StatusLosses { get; } = [];
        // Outside the party: the statuses whose slots its EffectResult carries.
        public List<SimStatus> ChangedSlots { get; } = [];
    }

    internal sealed record Push(System.Numerics.Vector3 From, float Distance, float Speed, float? Delay, uint? KnockbackRow);
}
