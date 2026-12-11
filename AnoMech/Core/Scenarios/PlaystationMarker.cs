namespace AnoMech.Core.Scenarios;

// The head markers DSR and TOP chain into pairs. Each fight has its own four Lockon rows, always
// circle, triangle, square, cross in that order.
public sealed record PlaystationMarker(uint LockonOffset)
{
    public static readonly PlaystationMarker Circle = new(0);
    public static readonly PlaystationMarker Triangle = new(1);
    public static readonly PlaystationMarker Square = new(2);
    public static readonly PlaystationMarker Cross = new(3);

    public uint Lockon(uint firstLockon) => firstLockon + LockonOffset;
}
