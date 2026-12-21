using System;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.SimObjects;

public sealed class SimStatus : ISimObject
{
    private readonly SimCharacter target;
    private float duration;
    private float elapsed;

    public ushort StatusId { get; }
    public GameObjectId SourceObject { get; }

    // Who the client is told applied it; unlike SourceObject, not part of the status's identity.
    internal GameObjectId? ShownSource { get; set; }
    public bool IsActive { get; private set; }

    // What the client is sent: the stack count of a stacking status, the param of any other.
    public ushort StatusParam { get; private set; }

    // A non-stacking status counts as one stack while held.
    public int Stacks => IsStacking(StatusId) ? StatusParam : 1;

    // A stacking status has MaxStacks on its sheet row; a sim-only id has no row.
    internal static bool IsStacking(ushort statusId) => Natives.Data.Status(statusId) is { MaxStacks: > 0 };

    // The StatusManager slot the client shows it in; -1 for a status the client never sees.
    internal int Slot { get; }

    // In effect for the sim but left out of the status list until Reveal, like a status the server
    // only shows the client with the action's EffectResult.
    internal bool Hidden { get; private set; }

    // 0 = permanent until removed.
    public float RemainingTime => duration > 0f ? Math.Max(0f, duration - elapsed) : 0f;

    // The status of the same exclusion group this one takes the place of when it shows.
    private SimStatus? replaces;

    // False while the client is to learn of it from an EffectResult rather than the status list.
    private bool listed;

    internal SimStatus(SimCharacter target, ushort statusId, float duration, ushort statusParam, GameObjectId sourceObject, int slot, bool hidden,
        SimStatus? replaces = null, bool listed = true)
    {
        this.replaces = replaces;
        this.listed = listed;
        this.target = target;
        this.duration = duration;
        StatusId = statusId;
        SourceObject = sourceObject;
        IsActive = true;
        StatusParam = statusParam;
        Slot = slot;
        Hidden = hidden;
        if (!hidden) Replace();
    }

    private void Replace()
    {
        replaces?.End(StatusLossReason.Replaced, announceLoss: false, listed);
        replaces = null;
    }

    // Shows `applier` as the status's source, e.g. a boss's own transformation.
    public SimStatus ShownAsFrom(SimCharacter applier)
    {
        ShownSource = applier.GameObjectId;
        return this;
    }

    internal void Reveal(bool announceGain = false)
    {
        if (!Hidden) return;
        Hidden = false;
        if (IsActive) Replace();
        if (IsActive && Slot >= 0 && listed) target.StatusListChanged(announceGain ? this : null);
        listed = true;
    }

    // Applying it again with these values changes nothing: same param, and either permanent or added
    // this tick (its timer runs, and the status list goes out, only from the character's next tick).
    // A stack or a hidden status always changes.
    internal bool IsUnchangedBy(float duration, ushort statusParam)
        => IsActive && !Hidden && !IsStacking(StatusId) && StatusParam == statusParam
           && (this.duration <= 0f ? duration <= 0f : elapsed == 0f && this.duration == duration);

    internal void Refresh(float duration, ushort statusParam)
    {
        if (duration > 0f)
        {
            this.duration = duration;
            elapsed = 0f;
        }
        StatusParam = statusParam;
    }

    public void Tick(float deltaSeconds)
    {
        if (!IsActive || duration <= 0f) return;
        elapsed += deltaSeconds;
        if (elapsed >= duration) End(StatusLossReason.Expired);
    }

    public void Despawn() => End(StatusLossReason.Removed);

    // announceLoss false: the client learns of it from a status packet alone, as from an EffectResult.
    // listed false: from the EffectResult alone, with no status list.
    internal void Despawn(bool announceLoss, bool listed = true) => End(StatusLossReason.Removed, announceLoss, listed);

    // A null reason raises nothing: the character itself is going away, or leaving the run.
    internal void End(StatusLossReason? reason, bool announceLoss = true, bool listed = true)
    {
        if (!IsActive) return;
        IsActive = false;
        if (Slot >= 0 && !Hidden)
        {
            if (listed) target.StatusListChanged();
            if (announceLoss) target.ActorControl.LoseEffect(StatusId, StatusParam, SourceObject);
        }
        if (reason is { } why)
        {
            target.SimEvents?.Raise(new StatusLost(target, StatusId, (ushort)Stacks, why));
            Natives.UserActions?.OnStatusLost(target, this, why);
        }
    }
}
