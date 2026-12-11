using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

// User-forced rolls for DsrP6WrothFlamesState; null leaves a field randomized.
public sealed class DsrP6WrothFlamesStateOverrides
{
    public Direction? SecondWave { get; set; }
    public bool? HotWing { get; set; }
    public bool? CauterizeFromNorth { get; set; }
    // -1 west, 0 centre, 1 east.
    public int? CauterizeLane { get; set; }
    public PartyRole? Atonement { get; set; }

    public PerRoleSetting<WrothFlame> Flame { get; set; } = new();
}
