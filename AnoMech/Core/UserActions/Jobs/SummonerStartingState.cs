using System;
using System.Linq;

namespace AnoMech.Core.UserActions.Jobs;

public enum SummonerOpening { Default, Bahamut, Phoenix, SolarBahamut, SecondSolarBahamut }

public sealed record SummonerStartingState
{
    public bool CarbuncleSummoned { get; init; } = true;
    public SummonerOpening Opening { get; init; }
    public int TranceSeconds { get; init; }
    public bool RubyArcanum { get; init; }
    public bool TopazArcanum { get; init; }
    public bool EmeraldArcanum { get; init; }
    public SummonerElement? Element { get; init; }
    public int AttunementStacks { get; init; }
    public int AttunementSeconds { get; init; }

    internal static SummonerOpening[] Openings(int level) => level switch
    {
        >= 100 => [SummonerOpening.Default, SummonerOpening.SolarBahamut, SummonerOpening.Bahamut,
            SummonerOpening.SecondSolarBahamut, SummonerOpening.Phoenix],
        >= 80 => [SummonerOpening.Default, SummonerOpening.Bahamut, SummonerOpening.Phoenix],
        >= 70 => [SummonerOpening.Default, SummonerOpening.Bahamut],
        _ => [SummonerOpening.Default],
    };

    internal static bool ElementUnlocked(SummonerElement element, int level) => element switch
    {
        SummonerElement.Fire => level >= 6,
        SummonerElement.Earth => level >= 15,
        SummonerElement.Wind => level >= 22,
        _ => false,
    };

    internal static int MaxAttunement(SummonerElement element) => element == SummonerElement.Fire ? 2 : 4;

    internal bool AllowsStatus(ushort id) => id switch
    {
        4403 or 2724 => TranceSeconds == 0 && Element is null or SummonerElement.Fire,
        2853 => TranceSeconds == 0 && Element is null or SummonerElement.Earth,
        2725 => TranceSeconds == 0 && Element is null or SummonerElement.Wind,
        _ => true,
    };

    internal SummonerStartingState Normalize(int level)
    {
        var trance = level >= 6 ? Math.Clamp(TranceSeconds, 0, SummonerRotation.TranceDurationSeconds) : 0;
        var element = trance == 0 && AttunementSeconds > 0 && AttunementStacks > 0 &&
            Element is { } selected && ElementUnlocked(selected, level) ? Element : null;
        return this with
        {
            CarbuncleSummoned = CarbuncleSummoned || trance > 0 || element != null,
            Opening = Openings(level).Contains(Opening) ? Opening : SummonerOpening.Default,
            TranceSeconds = trance,
            RubyArcanum = level >= 6 && (trance > 0 || RubyArcanum && element != SummonerElement.Fire),
            TopazArcanum = level >= 15 && (trance > 0 || TopazArcanum && element != SummonerElement.Earth),
            EmeraldArcanum = level >= 22 && (trance > 0 || EmeraldArcanum && element != SummonerElement.Wind),
            Element = element,
            AttunementStacks = element is { } attuned ? Math.Clamp(AttunementStacks, 1, MaxAttunement(attuned)) : 0,
            AttunementSeconds = element != null ? Math.Clamp(AttunementSeconds, 1, 30) : 0,
        };
    }
}
