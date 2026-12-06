namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

// User-forced rolls for DsrP5DeathOfTheHeavensState; null leaves a field randomized.
public sealed class DsrP5DeathOfTheHeavensStateOverrides
{
    public Direction? Darkscale { get; set; }
    public bool? GuerriqueNearDarkscale { get; set; }
    public Direction? Thordan { get; set; }
    // Eighth turns clockwise from straight across Thordan: -1, 0 or 1.
    public int? EyeOffset { get; set; }

    public PerRoleSetting<bool> Doomed { get; set; } = new();
}
