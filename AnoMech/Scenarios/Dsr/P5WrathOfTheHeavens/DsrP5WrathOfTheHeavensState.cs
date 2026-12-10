using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public enum WrathPick
{
    IgnasseTether,
    VellguineTether,
    SkywardLeap,
    Thunderstruck,
    Cauterize,
    LiquidHeaven,
    Nothing,
}

// Vedrfolnir and the two tethering knights land on any cardinal, Ser Grinnaux on his side or across
// with Ser Charibert opposite. Three players take Ser Ignasse's tether, Ser Vellguine's tether and
// Skyward Leap's blue marker. Of the other five, two take Thunderstruck and one the Cauterize marker,
// which may be one of the two; Liquid Heaven drops on one of those left with nothing. Altar Flare
// chases one of the three.
public sealed class DsrP5WrathOfTheHeavensState
{
    public Direction Vedrfolnir { get; }
    public bool GrinnauxNearVedrfolnir { get; }
    public PartyRole IgnasseTether { get; }
    public PartyRole VellguineTether { get; }
    public PartyRole SkywardLeap { get; }
    public IReadOnlyList<PartyRole> Thunderstruck { get; }
    public PartyRole Cauterize { get; }
    public PartyRole LiquidHeaven { get; }
    public PartyRole AltarFlare { get; }

    private readonly IReadOnlyDictionary<PartyRole, WrathPick> forced;
    private readonly IReadOnlyList<PartyRole> drawOrder;

    public DsrP5WrathOfTheHeavensState(Rng rng, PartyRole playerRole, DsrP5WrathOfTheHeavensStateOverrides overrides)
    {
        Vedrfolnir = overrides.Vedrfolnir ?? rng.NextCardinal();
        GrinnauxNearVedrfolnir = overrides.GrinnauxNearVedrfolnir ?? rng.NextBool();
        forced = overrides.Pick.Resolve(playerRole).ToDictionary(p => p.Role, p => p.Value);
        drawOrder = rng.Shuffle(Enum.GetValues<PartyRole>());

        var outers = new HashSet<PartyRole>();
        IgnasseTether = Deal(WrathPick.IgnasseTether, outers);
        outers.Add(IgnasseTether);
        VellguineTether = Deal(WrathPick.VellguineTether, outers);
        outers.Add(VellguineTether);
        SkywardLeap = Deal(WrathPick.SkywardLeap, outers);
        outers.Add(SkywardLeap);

        var thunderstruck = new HashSet<PartyRole>(outers);
        var first = Deal(WrathPick.Thunderstruck, thunderstruck, WrathPick.Cauterize);
        thunderstruck.Add(first);
        var second = Deal(WrathPick.Thunderstruck, thunderstruck, WrathPick.Cauterize);
        Thunderstruck = [first, second];

        Cauterize = Deal(WrathPick.Cauterize, outers, WrathPick.Thunderstruck);
        LiquidHeaven = Deal(WrathPick.LiquidHeaven, new HashSet<PartyRole>(outers) { first, second, Cauterize });

        AltarFlare = (overrides.AltarFlareOn ?? rng.NextObj(WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap)) switch
        {
            WrathPick.IgnasseTether => IgnasseTether,
            WrathPick.VellguineTether => VellguineTether,
            _ => SkywardLeap,
        };
    }

    // A role forced to `pick` first, else the first in draw order not forced to anything but `alsoFree`.
    private PartyRole Deal(WrathPick pick, IReadOnlySet<PartyRole> taken, params WrathPick[] alsoFree)
    {
        foreach (var role in drawOrder)
            if (!taken.Contains(role) && forced.TryGetValue(role, out var wanted) && wanted == pick)
                return role;
        foreach (var role in drawOrder)
            if (!taken.Contains(role) && (!forced.TryGetValue(role, out var wanted) || alsoFree.Contains(wanted)))
                return role;
        return drawOrder.First(r => !taken.Contains(r));
    }

    public bool IsOuter(PartyRole role) => role == IgnasseTether || role == VellguineTether || role == SkywardLeap;

    public bool IsThunderstruck(PartyRole role) => Thunderstruck.Contains(role);
}
