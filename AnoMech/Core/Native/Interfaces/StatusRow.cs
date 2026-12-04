namespace AnoMech.Core.Native.Interfaces;

// ParamEffect: what the status's param does (MovementSpeed reads it). ExclusionGroup: a character
// holds at most one status of a non-zero group. Transfiguration: the param is the Transformation row
// its holder turns into.
public sealed record StatusRow(ushort Id, string Name, bool LockMovement, bool LockActions, bool LockControl, byte MaxStacks, byte ParamEffect,
    bool CanDispel, byte ExclusionGroup, bool Transfiguration);
