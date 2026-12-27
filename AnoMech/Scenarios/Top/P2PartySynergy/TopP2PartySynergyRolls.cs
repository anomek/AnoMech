using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Core.Scenarios.PlaystationMarker;
using static AnoMech.Scenarios.Top.P2PartySynergy.TopP2PartySynergyRolls;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public sealed class TopP2PartySynergyRolls : RollsDefinition<TopP2PartySynergyRolls>
{
    public static readonly Roll<Direction> NewNorthA = Roll.AnyDirection();

    public static readonly Roll<Direction> NewNorthB = Roll.AnyDirection();

    // Where Omega-F's clone stands; Omega-M's is opposite.
    public static readonly Roll<Direction> CloneDirection =
        Roll.OneOf(Direction.All.Select(d => d.RotateRad(MathF.Tau / 16)).ToArray());

    public static readonly Roll<GlitchType> Glitch = Roll.OneOf(GlitchType.Mid, GlitchType.Far).Ui("Glitch");

    public static readonly Roll<OmegaAttack> AttackM = Roll.OneOf(OmegaAttack.Sword, OmegaAttack.Shield).Ui("Omega-M form");

    public static readonly Roll<OmegaAttack> AttackF = Roll.OneOf(OmegaAttack.Staff, OmegaAttack.Legs).Ui("Omega-F form");

    public static readonly Assignment<PlaystationMarker> Symbols = Roll
        .Assign(Cross, Cross, Square, Square, Circle, Circle, Triangle, Triangle)
        .Ui("Symbol");

    public static readonly Assignment<Picked> Stacks = Roll.PickRoles(2).Ui("Stack");
}

public static class TopP2PartySynergyRollsExtensions
{
    extension(Rolls<TopP2PartySynergyRolls> rolls)
    {
        public Direction NewNorthA => rolls.Get(NewNorthA);
        public Direction NewNorthB => rolls.Get(NewNorthB);
        public Direction CloneDirection => rolls.Get(CloneDirection);
        public GlitchType Glitch => rolls.Get(Glitch);
        public OmegaAttack AttackM => rolls.Get(AttackM);
        public OmegaAttack AttackF => rolls.Get(AttackF);
        public Assigned<PlaystationMarker> Symbols => rolls.Get(Symbols);
        public Assigned<Picked> Stacks => rolls.Get(Stacks);

        // Symbol pairs: 0-1 cross, 2-3 square, 4-5 circle, 6-7 triangle.
        public IReadOnlyList<PartyRole> SymbolOrder
            => new[] { Cross, Square, Circle, Triangle }.SelectMany(rolls.Symbols.Holders).ToList();
    }
}
