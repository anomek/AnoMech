using System;
using AnoMech.Core.Game;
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
    public ushort Stacks { get; private set; }

    // The StatusManager slot the client shows it in; -1 for a status the client never sees.
    internal int Slot { get; }

    // In effect for the sim but left out of the status list until Reveal, like a status the server
    // only shows the client with the action's EffectResult.
    internal bool Hidden { get; private set; }

    // 0 = permanent until removed.
    public float RemainingTime => duration > 0f ? Math.Max(0f, duration - elapsed) : 0f;

    // The status of the same exclusion group this one takes the place of when it shows.
    private SimStatus? replaces;

    internal SimStatus(SimCharacter target, ushort statusId, float duration, ushort stacks, GameObjectId sourceObject, int slot, bool hidden,
        SimStatus? replaces = null)
    {
        this.replaces = replaces;
        this.target = target;
        this.duration = duration;
        StatusId = statusId;
        SourceObject = sourceObject;
        IsActive = true;
        Stacks = stacks;
        Slot = slot;
        Hidden = hidden;
        if (!hidden) Replace();
    }

    private void Replace()
    {
        replaces?.End(StatusLossReason.Replaced, announceLoss: false);
        replaces = null;
    }

    // Shows `applier` as the status's source, e.g. a boss's own transformation.
    public SimStatus ShownAsFrom(SimCharacter applier)
    {
        ShownSource = applier.GameObjectId;
        return this;
    }

    internal void Reveal()
    {
        if (!Hidden) return;
        Hidden = false;
        if (IsActive) Replace();
        if (IsActive && Slot >= 0) target.StatusListChanged();
    }

    public void Reapply(float duration, int stacks)
    {
        if (duration > 0f)
        {
            this.duration = duration;
            elapsed = 0f;
        }
        // Negative stacks decrement; clamp to 0 (callers handle removal at 0).
        Stacks = (ushort)Math.Max(0, Stacks + stacks);
    }

    public void Tick(float deltaSeconds)
    {
        if (!IsActive || duration <= 0f) return;
        elapsed += deltaSeconds;
        if (elapsed >= duration) End(StatusLossReason.Expired);
    }

    public void Despawn() => End(StatusLossReason.Removed);

    // announceLoss false: the client learns of it from a status packet alone, as from an EffectResult.
    internal void Despawn(bool announceLoss) => End(StatusLossReason.Removed, announceLoss);

    // A null reason raises nothing: the character itself is going away, or leaving the run.
    internal void End(StatusLossReason? reason, bool announceLoss = true)
    {
        if (!IsActive) return;
        IsActive = false;
        if (Slot >= 0 && !Hidden)
        {
            target.StatusListChanged();
            if (announceLoss) target.ActorControl.LoseEffect(StatusId, Stacks, SourceObject);
        }
        if (reason is { } why) target.SimEvents?.Raise(new StatusLost(target, StatusId, Stacks, why));
    }
}
