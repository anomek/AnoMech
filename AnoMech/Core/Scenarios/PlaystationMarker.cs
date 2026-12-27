using System.Collections.Generic;

namespace AnoMech.Core.Scenarios;

// Each fight has its own four Lockon rows, always circle, triangle, square, cross in that order.
// That's probably because they have different timing
public sealed record PlaystationMarker(uint LockonOffset)
{
    public static readonly PlaystationMarker Circle = new(0);
    public static readonly PlaystationMarker Triangle = new(1);
    public static readonly PlaystationMarker Square = new(2);
    public static readonly PlaystationMarker Cross = new(3);

    public static readonly IReadOnlyList<PlaystationMarker> All = [Circle, Triangle, Square, Cross];

    public uint Lockon(uint firstLockon) => firstLockon + LockonOffset;
}
