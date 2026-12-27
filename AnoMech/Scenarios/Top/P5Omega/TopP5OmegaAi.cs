using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;

using static AnoMech.Scenarios.Top.P5Omega.HelloWorldSlot;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P5Omega;

public class TopP5OmegaAi : IScenarioAi<Rolls<TopP5OmegaRolls>>
{
    public string Name => "Standard";

    private Rolls<TopP5OmegaRolls> rolls = null!;
    private SimWorld world = null!;

    private IReadOnlyList<PartyRole> helloWorld1 = [];
    private IReadOnlyList<PartyRole>? helloWorld2;

    private IReadOnlyList<PartyRole> HelloWorld2 => helloWorld2 ??= LineUpHelloWorld2();

    public void Run(Rolls<TopP5OmegaRolls> rollsParam, SimWorld worldParam)
    {
        rolls = rollsParam;
        world = worldParam;
        helloWorld1 = LineUpHelloWorld1();
        helloWorld2 = null;
        var ai = new AiManager(world);
        ai.Move(0f, InitialPositions);
        ai.Move(20f, Dodge(0), arrivalTime: 24f);
        ai.Move(24f, Dodge(1), arrivalTime: 28f);
        ai.Automarker(28f, () => HelloWorldMarkers(helloWorld1));
        ai.Move(32f, HelloWorld1Pos, jitter: 0.1f, arrivalTime: 41f);
        ai.Automarker(47f, () => HelloWorldMarkers(HelloWorld2));
        ai.Move(48f, GatherMiddle, jitter: 0f);
        ai.Move(53f, HelloWorld2Pos, arrivalTime: 57f);
        ai.Move(62f, InitialPositions);
    }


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

    private Func<IAiMove> Dodge(int attack)
    {
        return () => AiMove.All(new(0, -1f))
                           .ApplyPositions(
                               AdjustSafeCardinal(attack),
                               AdjustSafeSpot(attack)
                           );
    }

    private Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole> list)
    {
        return new Dictionary<PartyRole, Sign>() {
            [list[0]] = Sign.Triangle,
            [list[1]] = Sign.Cross,
            [list[2]] = Sign.Bind1,
            [list[3]] = Sign.Bind2,
            [list[4]] = Sign.Attack1,
            [list[5]] = Sign.Attack2,
            [list[6]] = Sign.Attack3,
            [list[7]] = Sign.Attack4,
        };
    }

    private IAiMove HelloWorld1Pos()
    {
        return AiMove.Create(
            new(10f, 0),
            new(.2f,-10),
            new(-10, -10),
            new(-10, 10),
            new(0.2f, -19),
            new(19, -4),
            new(19, 4),
            new (0.2f, 19)
        )
        .Assignments(helloWorld1)
        .ApplyPositions(AdjustForSafeMonitorSide);
    }

    private IAiMove GatherMiddle()
    {
        return AiMove.Create(
            new (0, 0),
            new (0, 0),
            new(0, -3f),
            new(0, -3f),
            new (0, 0),
            new (0, 0),
            new (0, 0),
            new (0, 0)
        )
        .Assignments(HelloWorld2)
        .ApplyPositions(rolls.BeetleSpawn.Apply);
    }

    private IAiMove HelloWorld2Pos()
    {
        return AiMove.Create(
            new (0, 10),
            new (10, 0),
            new (-9.5f, -16.5f),
            new (9.5f, -16.5f),
            new (-19f, 0),
            new (-4, 19f),
            new (4, 19f),
            new (19f, 0)
        )
        .Assignments(HelloWorld2)
        .ApplyPositions(rolls.BeetleSpawn.Apply);
    }

    Action<IAiPositions> AdjustSafeCardinal(int attack)
    {
        var startDirection = rolls.AttackDirections[attack * 2];
        var adjustmentToSafeVertical = startDirection.Index() % 4 == 1 ? -1 : +1;
        var safeAdjustment = rolls.WaveCannon.FrontFirst ? -1 : +1;
        var doubleAdjustment = attack == 0 ? 1 : -1;
        var safe = startDirection.Rotate(adjustmentToSafeVertical * safeAdjustment * doubleAdjustment);
        return safe.Apply;
    }

    Action<IAiPositions> AdjustSafeSpot(int attack)
    {
        var attackf = rolls.OmegaAttacks[attack * 2];
        var attackm = rolls.OmegaAttacks[attack * 2 + 1];
        float mul;
        if (attackf == OmegaAttack.Legs)
            mul = attackm == OmegaAttack.Sword ? 2.5f : -2.5f;
        else
            mul = attackm == OmegaAttack.Sword ? -17f : -10f;
        return move => move.Multiply(mul);
    }

    private void AdjustForSafeMonitorSide(IAiPositions move)
    {
        move.MultiplyX(rolls.Monitors.Mul);
    }

    private IReadOnlyList<PartyRole> LineUpHelloWorld1()
    {
        var first = new[] { rolls.HelloWorlds.Holder(FirstNear), rolls.HelloWorlds.Holder(FirstFar) };
        var monitors = MonitorBaiters();
        var jumpers = rolls.FirstHW.Except(first).Except(monitors);
        return [.. first, .. monitors, .. jumpers];
    }

    private IReadOnlyList<PartyRole> MonitorBaiters()
    {
        var candidates = rolls.FirstHW.Where(role => rolls.ExtraDynamis.Holds(role) && !IsFirstInLine(role)).ToList();
        var baiters = candidates.Where(IsSecondInLine).Concat(candidates.Where(role => !IsSecondInLine(role))).Take(2);
        return candidates.Intersect(baiters).ToList();
    }

    private bool IsFirstInLine(PartyRole role) => rolls.HelloWorlds.TryGet(role, out var slot) && slot.First;

    private bool IsSecondInLine(PartyRole role) => rolls.HelloWorlds.TryGet(role, out var slot) && !slot.First;

    private IReadOnlyList<PartyRole> LineUpHelloWorld2()
    {
        var second = new[] { rolls.HelloWorlds.Holder(SecondNear), rolls.HelloWorlds.Holder(SecondFar) };
        var others = rolls.SecondHW.Except(second).ToList();
        var tethers = others.Where(HasThreeDynamisStacks).ToList();
        var freeAgents = others.Where(role => !HasThreeDynamisStacks(role)).ToList();
        while (tethers.Count < 2) tethers.Add(Pop(freeAgents));
        while (freeAgents.Count < 4) freeAgents.Add(Pop(tethers));
        return [.. second, tethers[0], tethers[1], .. freeAgents.Take(4)];
    }

    private bool HasThreeDynamisStacks(PartyRole role)
        => world.Party.Get(role)?.FindStatus(StatusId.QuickeningDynamis) is { Stacks: 3 };

    private static PartyRole Pop(List<PartyRole> list)
    {
        var last = list[^1];
        list.RemoveAt(list.Count - 1);
        return last;
    }
}
