using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Core.Scenarios.PlaystationMarker;
using static AnoMech.Scenarios.Top.P5Sigma.TopP5SigmaRolls;

namespace AnoMech.Scenarios.Top.P5Sigma;

// Where the towers' north is: on NewNorthA or opposite it.
public sealed record TowerNorth(string Label, bool Flipped) : IRollValue
{
    public static readonly TowerNorth AsNewNorth = new("Not flipped", false);
    public static readonly TowerNorth Opposite = new("Flipped", true);
}

public sealed class TopP5SigmaRolls : RollsDefinition<TopP5SigmaRolls>
{
    public static readonly Roll<Direction> NewNorthA = Roll.AnyDirection();

    public static readonly Roll<GlitchType> Glitch = Roll.OneOf(GlitchType.Mid, GlitchType.Far).Ui("Tether range");

    public static readonly Roll<TowerNorth> Towers = Roll.AnyOf<TowerNorth>().Ui("Tower north");

    public static readonly Roll<Direction> NewNorthB = Roll.AnyDirection();

    public static readonly Roll<Rotation> Spinner = Roll.AnyOf<Rotation>().Ui("Spinner rotation", "CW", "CCW");

    public static readonly Roll<OmegaAttack> OmegaF = Roll.OneOf(OmegaAttack.Legs, OmegaAttack.Staff).Ui("Omega-F form", "Leg blades", "Staff");

    public static readonly Assignment<Picked> WaveCannonSkips = Roll.PickRoles(2).Ui("Skipped by Wave Cannon");

    // Each symbol's first copy goes to someone Wave Cannon marks, so the two it skips hold different symbols.
    public static readonly Assignment<PlaystationMarker> Symbols = Roll
        .Assign(
            (Cross, Marked), (Square, Marked), (Circle, Marked), (Triangle, Marked),
            (Cross, null), (Square, null), (Circle, null), (Triangle, null))
        .Ui("Symbol");

    public static readonly Assignment<HelloWorldDebuff> HelloWorlds = Roll
        .Assign(HelloWorldDebuff.NearWorld, HelloWorldDebuff.DistantWorld)
        .Ui("Hello World");

    public static readonly Assignment<Picked> Dynamis = Roll.PickRoles(6).Ui("Start with Dynamis");

    // Read only by the AI: the order it fills the hand baits and Hello World jumps in, standing in
    // for a party's own unplanned choices. Not strat logic, so it sits here until AI rolls exist.
    public static readonly Roll<IReadOnlyList<PartyRole>> HW = Roll.Shuffle(PerRole.All);

    private static Relation Marked => Relation.Except(WaveCannonSkips);
}

public static class TopP5SigmaRollsExtensions
{
    extension(Rolls<TopP5SigmaRolls> rolls)
    {
        public Direction NewNorthA => rolls.Get(NewNorthA);
        public GlitchType Glitch => rolls.Get(Glitch);
        public TowerNorth Towers => rolls.Get(Towers);
        public Direction NewNorthB => rolls.Get(NewNorthB);
        public Rotation Spinner => rolls.Get(Spinner);
        public OmegaAttack OmegaF => rolls.Get(OmegaF);
        public Assigned<Picked> WaveCannonSkips => rolls.Get(WaveCannonSkips);
        public Assigned<PlaystationMarker> Symbols => rolls.Get(Symbols);
        public Assigned<HelloWorldDebuff> HelloWorlds => rolls.Get(HelloWorlds);
        public Assigned<Picked> Dynamis => rolls.Get(Dynamis);
        public IReadOnlyList<PartyRole> HW => rolls.Get(HW);

        public Direction AdjustedNorthA => rolls.Towers.Flipped ? rolls.NewNorthA.Flip() : rolls.NewNorthA;

        public IReadOnlyList<PartyRole> SymbolOrder
            => GlitchPairs.Order(rolls.Symbols);

        // Where in SymbolOrder the two players Wave Cannon skips stand, lower first.
        public int FirstMissing => rolls.MissingSlots[0];
        public int SecondMissing => rolls.MissingSlots[1];

        private IReadOnlyList<int> MissingSlots
            => rolls.SymbolOrder.Select((role, slot) => (role, slot))
                    .Where(entry => rolls.WaveCannonSkips.Holds(entry.role))
                    .Select(entry => entry.slot)
                    .ToList();
    }
}
