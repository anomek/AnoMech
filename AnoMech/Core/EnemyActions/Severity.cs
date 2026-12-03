namespace AnoMech.Core.EnemyActions;

public enum SeverityKind
{
    Normal,
    TankBuster,
    Lethal,
    Harmless,
    NoHit,
    Flat,
    InstantDeath,
}

// How big a hit is, coarsely: who can live through it, and on how much mitigation.
public sealed record Severity(SeverityKind Kind, float MinMitigation = 0f)
{
    public static readonly Severity Normal = new(SeverityKind.Normal);
    public static readonly Severity TankBuster = new(SeverityKind.TankBuster);
    public static readonly Severity Lethal = new(SeverityKind.Lethal);
    // A hit that lands for 0: survivable unless the action's vulns say otherwise.
    public static readonly Severity Harmless = new(SeverityKind.Harmless);
    // Lands on nobody: no damage and no ActionEffect entry, unless a distribution swaps in another hit
    // or the target carries one of the action's vulnerabilities.
    public static readonly Severity NoHit = new(SeverityKind.NoHit);
    // An amount the server sets itself instead of working it out from potency: survivable unless the
    // action's vulns say otherwise.
    public static readonly Severity Flat = new(SeverityKind.Flat);
    // The server's 9,999,999: kills whoever it lands on.
    public static readonly Severity InstantDeath = new(SeverityKind.InstantDeath);

    public bool SetsAmount => Kind is SeverityKind.Harmless or SeverityKind.Flat or SeverityKind.InstantDeath;

    // Checked on the human player only: a bot always passes.
    public Severity MinMit(float required) => this with { MinMitigation = required };

    // Flytext only, never compared to HP.
    public uint FlyTextAmount(bool kills) => (Kind, kills) switch
    {
            (SeverityKind.InstantDeath, _)  => 9_999_999u,
            (_, true) => 120_000u,
            (SeverityKind.TankBuster, false) => 80_000u,
            (SeverityKind.Harmless, false) => 0u,
            _ => 40_000u,
    };
}

// A null Vulns is the cast's own.
public sealed record Hit(VulnSpec? Vulns, Severity Severity)
{
    public static implicit operator Hit(Severity severity) => new(null, severity);
}
