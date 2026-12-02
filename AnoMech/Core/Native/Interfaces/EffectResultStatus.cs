namespace AnoMech.Core.Native.Interfaces;

// One StatusManager slot an EffectResult sets; a StatusId 0 clears it.
public readonly record struct EffectResultStatus(byte Slot, StatusSlot Status);
