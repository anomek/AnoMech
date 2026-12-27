using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.Top.P5Sigma;

public class TopP5SigmaAi : IScenarioAi<Rolls<TopP5SigmaRolls>>
{
    public virtual string Name => "Standard";

    protected Rolls<TopP5SigmaRolls> rolls = null!;
    protected RoleList markingsOrder = null!;

    public void Run(Rolls<TopP5SigmaRolls> rollsParam, SimWorld world)
    {
        rolls = rollsParam;
        var ai = new AiManager(world);

        markingsOrder = BuildMarkingsOrder(world.Party);

        ai.Move(0.5f, InitialPositions);
        ai.Move(14.1f, Lineup);
        ai.Move(20f, WaveCannonSpread, arrivalTime: 29f);
        ai.Move(32f, KnockbackPrePosition);
        ai.Move(36f, KnockbackPosition, jitter: 0.1f, arrivalTime: 39.5f);
        ai.Move(41.5f, TowerPositions, jitter: 0.1f);
        ai.Automarker(43.5f, MarkerMapping);
        ai.Move(44f, InitialPositions, jitter: 3f);
        ai.Move(50f, RearLasersPrePosition, arrivalTime: 56.5f);
        ai.Move(58f, AdjustForLegs, arrivalTime: 60.5f);
        ai.Move(62f, HelloWorldPositions, arrivalTime: 67f);
        ai.Move(73f, InitialPositions);
    }

    protected virtual RoleList BuildMarkingsOrder(SimParty party)
    {
        var hellos = HelloWorldTargets;
        var handBait = rolls.HW.Where(role => rolls.Dynamis.Holds(role) && !hellos.Contains(role)).Take(2).ToList();
        var hWJumpsOrder = rolls.HW.Except(hellos).Except(handBait).ToList();
        return new(party, [handBait[0], hWJumpsOrder[0], handBait[1], hWJumpsOrder[1],
                        hWJumpsOrder[2], hWJumpsOrder[3], hellos[0], hellos[1]]);
    }

    protected IReadOnlyList<PartyRole> HelloWorldTargets
        => [rolls.HelloWorlds.Holder(HelloWorldDebuff.NearWorld), rolls.HelloWorlds.Holder(HelloWorldDebuff.DistantWorld)];

    private (PartyRole left, PartyRole right) FullPair(int index)
    {
        int i;
        for (i = 0; i < 4; i++)
        {
            if (i == rolls.FirstMissing / 2 || i == rolls.SecondMissing / 2) continue;
            else if (index == 0) break;
            else index--;
        }

        return (rolls.SymbolOrder[2 * i], rolls.SymbolOrder[2 * i + 1]);
    }

    private (PartyRole baiting, PartyRole marked) HalfPair(int index)
    {
        var missing = index == 0 ? rolls.FirstMissing : rolls.SecondMissing;
        var other = missing % 2 == 0 ? missing + 1 : missing - 1;
        return (rolls.SymbolOrder[missing], rolls.SymbolOrder[other]);
    }

    protected virtual IReadOnlyList<PartyRole> OmegaFOrder() => markingsOrder.List;

    private IAiMove InitialPositions()
    {
        return AiMove.Create(
            new(-2.10f, -5.08f),
            new(2.10f, -5.08f),
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        ).NaturalOrder();
    }

    protected virtual IAiMove Lineup()
    {
        return AiMove.Create(
            new(-2, -18), new(2, -18),
            new(-2, -15), new(2, -15),
            new(-2, -13), new(2, -13),
            new(-2, -11), new(2, -11)
        )
        .Assignments(rolls.SymbolOrder)
        .ApplyPositions(rolls.NewNorthA.Apply);
    }

    private IAiMove WaveCannonSpread()
    {
        return AiMove.Create(
            new(0f, -12.5f),  // N
            new(8.8f, -8.8f), // NE
            new(12.5f, 0f),   // E
            new(8.8f, 8.8f),  // SE
            new(0f, 12.5f),   // S
            new(-8.8f, 8.8f), // SW
            new(-12.5f, 0f),  // W
            new(-8.8f, -8.8f) // NW
        )
        .Assignments(WaveCannonAssignments())
        .ApplyPositions(FarGlitchWaveCannonAdjustment, rolls.NewNorthA.Apply);
    }
    
    protected virtual IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        return [
            FullPair(0).left,
            HalfPair(1).baiting,
            FullPair(1).right,
            HalfPair(0).marked,
            FullPair(0).right,
            HalfPair(1).marked,
            FullPair(1).left,
            HalfPair(0).baiting,
        ];
    }

    private IAiMove KnockbackPrePosition()
    {
        return AiMove.Create(
            new(0f, -4f),     // N (absolute)
            new(2.8f, -2.8f), // NE
            new(4f, 0f),      // E
            new(2.8f, 2.8f),  // SE
            new(0f, 4f),      // S
            new(-2.8f, 2.8f), // SW
            new(-4f, 0f),     // W
            new(-2.8f, -2.8f) // NW
        )
        .Assignments(WaveCannonAssignments())
        .ApplySwaps(AbsoluteToRelativeClockSpot);
    }
    

    private IAiMove KnockbackPosition()
    {
        return (rolls.Glitch == GlitchType.Mid
                    ? AiMove.Create(
                        new(-1.5f, 0.7f),  // A
                        new(-0.7f, -1.5f), // 1
                        new(-0.7f, 1.5f),  // B
                        new(0.7f, -1.5f),  // 2
                        new(0.7f, 1.5f),   // C
                        new(-1.5f, 0.7f),  //  3
                        new(1.5f, 0.7f),  //D
                        new(1.5f, 0.7f)   //4
                    )
                    : AiMove.Create(
                        new (-1.8f, 0),    // A
                        new (0, -1.8f),    // 1
                        new (-1.2f, 1.2f), // B
                        new (0, -1.8f),    // 2
                        new (1.2f, 1.2f),  // C
                        new (-1.2f, 1.2f), // 3
                        new(1.8f, 0),      // D
                        new (1.2f, 1.2f)   // 4
                    )
               )
               .Assignments(WaveCannonAssignments())
               .ApplySwaps(AbsoluteToRelativeClockSpot)
               .ApplyPositions(rolls.AdjustedNorthA.Apply);
    }

    private IAiMove TowerPositions()
    {
        return (rolls.Glitch == GlitchType.Mid
                    ? AiMove.Create(
                        new(-15.7f, 6.5f),  // A
                        new(-6.5f, -15.7f), // 1
                        new(-6.5f, 15.7f),  // B
                        new(6.5f, -15.7f),  // 2
                        new(6.5f, 15.7f),   // C
                        new(-15.7f, 6.5f),  //  3
                        new(15.7f, 6.5f),   //D
                        new(15.7f, 6.5f)    //4
                    )
                    : AiMove.Create(
                        new (-19f, -1),    // A
                        new (1, -19f),    // 1
                        new (-13.7f, 13.1f), // B
                        new (-1, -19f),    // 2
                        new (13.1f, 13.7f),  // C
                        new (-13.1f, 13.7f), // 3
                        new(19f, -1),      // D
                        new (13.7f, 13.1f)   // 4
                    )
               )
               .Assignments(WaveCannonAssignments())
               .ApplySwaps(AbsoluteToRelativeClockSpot)
               .ApplyPositions(rolls.AdjustedNorthA.Apply);
    }

    protected virtual Dictionary<PartyRole, Sign> MarkerMapping()
    {
        return new Dictionary<PartyRole, Sign>()
        {
            [markingsOrder[0]] = Sign.Bind1,
            [markingsOrder[1]] = Sign.Attack1,
            [markingsOrder[2]] = Sign.Bind2,
            [markingsOrder[3]] = Sign.Attack2,
            [markingsOrder[4]] = Sign.Attack3,
            [markingsOrder[5]] = Sign.Attack4,
            [markingsOrder[6]] = Sign.Triangle,
            [markingsOrder[7]] = Sign.Cross,
        };
    }

    private IAiMove RearLasersPrePosition()
    {
        return AiMove.Create(
            new(6.5f, -17),
            new(6.5f, -17),
            new(6.5f, -17),
            new(-6.5f, 17),
            new(-6.5f, 17),
            new(-6.5f, 17),
            new(-6.5f, 17),
            new(-6.5f, 17)
        )
        .Assignments(OmegaFOrder())
        .ApplyPositions(SpinnerRotation, rolls.NewNorthB.Apply);
    }

    private IAiMove AdjustForLegs()
    {
        return rolls.OmegaF == OmegaAttack.Staff
            ? AiMove.Create().NaturalOrder()
            : AiMove.Create(
                new(2f, -18f),
                new(2f, -18f),
                new(2f, -18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f)
            )
            .Assignments(OmegaFOrder())
            .ApplyPositions(SpinnerRotation, rolls.NewNorthB.Apply);
    }


    private IAiMove HelloWorldPositions()
    {
        return AiMove.Create(
            new(-13.5f, -14.2f),
            new(0, -19.5f),
            new(13.5f, -14.2f),
            new(19.5f, 0),
            new(18.9f, 5),
            new(0, 19.5f),
            new(10f, 0),
            new(0f, 10f)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, rolls.NewNorthB.Apply);
    }

    private void AbsoluteToRelativeClockSpot(IAiRoles s)
    {
        s.Offset(-rolls.NewNorthA.Index());
    }

    private void FarGlitchWaveCannonAdjustment(IAiPositions move)
    {
        if (rolls.Glitch == GlitchType.Far)
        {
            move.Multiply(1.5f); // goes to wall
        }
    }

    private void SpinnerRotation(IAiPositions move)
    {
        move.MultiplyX(rolls.Spinner.Mul);
    }
}
