using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Core.Scenarios.Rolls.Relation;
using static AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens.DsrP5WrathOfTheHeavensRolls;
using static AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens.WrathDrop;
using static AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens.WrathMarker;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed record GrinnauxLanding(string Label, bool WithVedrfolnir) : IRollValue
{
    public static readonly GrinnauxLanding VedrfolnirsSide = new("Vedrfolnir's side", true);
    public static readonly GrinnauxLanding Across = new("Across", false);
}

public sealed record WrathMarker(string Label) : IRollValue
{
    public static readonly WrathMarker Tether = new("Tether");
    public static readonly WrathMarker SkywardLeap = new("Blue marker");
    public static readonly WrathMarker Thunderstruck = new("Thunderstruck");
}

public sealed record WrathDrop(string Label) : IRollValue
{
    public static readonly WrathDrop Cauterize = new("Cauterize marker");
    public static readonly WrathDrop LiquidHeaven = new("Liquid Heaven");
}

// Vedrfolnir and the two tethering knights land on any cardinal, Ser Grinnaux on his side or across
// with Ser Charibert opposite.
public sealed class DsrP5WrathOfTheHeavensRolls : RollsDefinition<DsrP5WrathOfTheHeavensRolls>
{
    public static readonly Roll<Direction> Vedrfolnir = Roll.AnyCardinal().Ui("Vedrfolnir");

    public static readonly Roll<GrinnauxLanding> GrinnauxSide = Roll.AnyOf<GrinnauxLanding>().Ui("Ser Grinnaux");

    public static readonly Assignment<WrathMarker> Main = Roll
        .Assign(Tether, Tether, SkywardLeap, Thunderstruck, Thunderstruck)
        .Ui("Marker");

    public static readonly Assignment<WrathDrop> Drops = Roll
        .Assign(
            (Cauterize, Except(Main, Tether, SkywardLeap)),
            (LiquidHeaven, Except(Main)))
        .Ui("Extra");

    public static readonly Assignment<Picked> AltarFlare = Roll
        .PickRoles(1)
        .Among(Main, Tether, SkywardLeap)
        .Ui("Altar Flare");
}

public static class DsrP5WrathOfTheHeavensRollsExtensions
{
    extension(Rolls<DsrP5WrathOfTheHeavensRolls> rolls)
    {
        public Direction Vedrfolnir => rolls.Get(Vedrfolnir);
        public GrinnauxLanding GrinnauxSide => rolls.Get(GrinnauxSide);
        public Assigned<WrathMarker> Main => rolls.Get(Main);
        public Assigned<WrathDrop> Drops => rolls.Get(Drops);
        public Assigned<Picked> AltarFlare => rolls.Get(AltarFlare);

        public PartyRole IgnasseTether => rolls.Main.Holders(WrathMarker.Tether)[0];
        public PartyRole VellguineTether => rolls.Main.Holders(WrathMarker.Tether)[1];
        public PartyRole SkywardLeap => rolls.Main.Holder(WrathMarker.SkywardLeap);
        public IReadOnlyList<PartyRole> Thunderstruck => rolls.Main.Holders(WrathMarker.Thunderstruck);
        public PartyRole Cauterize => rolls.Drops.Holder(WrathDrop.Cauterize);
        public PartyRole LiquidHeaven => rolls.Drops.Holder(WrathDrop.LiquidHeaven);

        public bool IsThunderstruck(PartyRole role) => rolls.Main.Holds(role, WrathMarker.Thunderstruck);
        public bool IsOuter(PartyRole role) => rolls.Main.Holds(role) && !rolls.IsThunderstruck(role);
    }
}
