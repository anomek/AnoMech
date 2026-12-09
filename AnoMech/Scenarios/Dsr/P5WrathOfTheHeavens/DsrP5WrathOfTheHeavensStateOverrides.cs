namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

// User-forced rolls for DsrP5WrathOfTheHeavensState; null leaves a field randomized.
public sealed class DsrP5WrathOfTheHeavensStateOverrides
{
    public Direction? Vedrfolnir { get; set; }
    public bool? GrinnauxNearVedrfolnir { get; set; }
    // IgnasseTether, VellguineTether or SkywardLeap.
    public WrathPick? AltarFlareOn { get; set; }

    public PerRoleSetting<WrathPick> Pick { get; set; } = new();
}
