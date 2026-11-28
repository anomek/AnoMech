using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P4CrystallizeTime;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

// The JP Nukemaru strat takes the second Tidal Light's origin as north. Return is saved in a Y: MT
// and ST far in its two corners, the rest stacked just north of the centre; the rewind brings
// everyone back there and knockback immunity holds them through the first Hallowed Wings. Spirit
// Taker spreads D3/D4 on its intercard markers, H1/H2 on the sides, D1/D2 on the far intercards.
// Akh Morn 2 is 7:1 with the ST solo, east of the party stack.
public class FruP4CrystallizeTimeJpAiTests
{
    private const float ReturnHeld = 44.7f;
    private const float SpreadHeld = 48.25f;
    private const float FirstWingPassed = 57.5f;
    private const float AkhMornHeld = 68.8f;

    private static readonly int Mana = new FruP4CrystallizeTimeScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP4CrystallizeTimeJpAi)
        .index;

    [TestCase(CrystallizeCorner.NW, 0)]
    [TestCase(CrystallizeCorner.SE, 4)]
    public void SpiritTakerSpreadsAroundTheSecondLinesOrigin(CrystallizeCorner corner, int relativeNorth)
    {
        var spread = Run(corner).Spread;
        Assert.Multiple(() =>
        {
            ExpectAt(spread, MainTank, relativeNorth - 0.7f, 17.6f);
            ExpectAt(spread, OffTank, relativeNorth + 0.7f, 17.6f);
            ExpectAt(spread, PhysRangedDps, relativeNorth - 1, 10);
            ExpectAt(spread, CasterDps, relativeNorth + 1, 10);
            ExpectAt(spread, RegenHealer, relativeNorth - 2, 10);
            ExpectAt(spread, ShieldHealer, relativeNorth + 2, 10);
            ExpectAt(spread, MeleeDpsA, relativeNorth - 3, 10);
            ExpectAt(spread, MeleeDpsB, relativeNorth + 3, 10);
        });
    }

    [TestCase(CrystallizeCorner.NW, 0)]
    [TestCase(CrystallizeCorner.SE, 4)]
    public void ReturnIsSavedInAYTowardTheSecondLinesOrigin(CrystallizeCorner corner, int relativeNorth)
    {
        var run = Run(corner);
        var stack = new Vector3(0, 0, relativeNorth == 0 ? -4 : 4);
        Assert.Multiple(() =>
        {
            ExpectAt(run.Return, MainTank, relativeNorth - 0.7f, 17.6f);
            ExpectAt(run.Return, OffTank, relativeNorth + 0.7f, 17.6f);
            foreach (var role in PerRole.All.Where(r => !r.IsTank()))
                Assert.That(Vector3.Distance(run.Return[role], stack), Is.LessThan(1f), $"{role} at {run.Return[role]}");
        });
    }

    [TestCase(CrystallizeCorner.NE)]
    [TestCase(CrystallizeCorner.SW)]
    public void KnockbackImmunityHoldsEveryoneOnTheirReturnThroughTheFirstWing(CrystallizeCorner corner)
    {
        var run = Run(corner);
        Assert.Multiple(() =>
        {
            foreach (var role in PerRole.All)
                Assert.That(Vector3.Distance(run.AfterFirstWing[role], run.Return[role]), Is.LessThan(1f),
                    $"{role} at {run.AfterFirstWing[role]}, saved Return at {run.Return[role]}");
        });
    }

    [Test]
    public void TheOffTankSolosAkhMorn()
    {
        var akhMorn = Run(CrystallizeCorner.NW).AkhMorn;
        Assert.Multiple(() =>
        {
            Assert.That(Vector3.Distance(akhMorn[OffTank], new Vector3(9.3f, 0, 0)), Is.LessThan(1f), $"OffTank at {akhMorn[OffTank]}");
            foreach (var role in PerRole.All.Where(r => r != OffTank))
                Assert.That(akhMorn[role].Length(), Is.LessThan(1f), $"{role} at {akhMorn[role]}");
        });
    }

    private static readonly Dictionary<PartyRole, CrystallizeDebuff> FixedDebuffs = new()
    {
        [MainTank] = CrystallizeDebuff.RedAero, [OffTank] = CrystallizeDebuff.RedAero,
        [RegenHealer] = CrystallizeDebuff.RedIce, [ShieldHealer] = CrystallizeDebuff.RedIce,
        [MeleeDpsA] = CrystallizeDebuff.BlueDarkness, [MeleeDpsB] = CrystallizeDebuff.BlueWater,
        [PhysRangedDps] = CrystallizeDebuff.BlueIce, [CasterDps] = CrystallizeDebuff.BlueEruption,
    };

    // Attack 1 takes the east-most puddle, 4 the west-most.
    [Test]
    public void EachBlueMarksItselfWithTheAttackNumberOfItsPuddle()
    {
        var marks = MarksAfterCleansing(steal: null);
        Assert.Multiple(() =>
        {
            Assert.That(marks[MeleeDpsA], Is.EqualTo(Sign.Attack1));
            Assert.That(marks[MeleeDpsB], Is.EqualTo(Sign.Attack2));
            Assert.That(marks[PhysRangedDps], Is.EqualTo(Sign.Attack3));
            Assert.That(marks[CasterDps], Is.EqualTo(Sign.Attack4));
            foreach (var role in new[] { MainTank, OffTank, RegenHealer, ShieldHealer })
                Assert.That(marks.ContainsKey(role), Is.False, $"{role} marked {marks.GetValueOrDefault(role)}");
        });
    }

    [Test]
    public void ABlueBumpedOffItsNumberTakesTheOneLeftFree()
    {
        var marks = MarksAfterCleansing(steal: (CasterDps, Sign.Attack1));
        Assert.Multiple(() =>
        {
            Assert.That(marks[CasterDps], Is.EqualTo(Sign.Attack1));
            Assert.That(marks[MeleeDpsA], Is.EqualTo(Sign.Attack4));
        });
    }

    private static Dictionary<PartyRole, Sign> MarksAfterCleansing((PartyRole Role, Sign Sign)? steal)
    {
        var marks = new Dictionary<PartyRole, Sign>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (FruP4CrystallizeTimeStateOverrides)o;
                overrides.Corner = CrystallizeCorner.NE;
                overrides.SlowNorthwest = true;
                overrides.Debuffs = FixedDebuffs;
            },
            Probe = p =>
            {
                if (steal is { } s && p.Crossed(16f)) p.World.Party.Mark(s.Sign, p.Member(s.Role)!);
                if (!p.Crossed(40.5f)) return;
                foreach (var role in PerRole.All)
                    if (p.Member(role) is { } member && p.World.Party.MarkOf(member) is { } sign)
                        marks[role] = sign;
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Mana, seed: 1, options);
        TestContext.Out.WriteLine(run.ToString());
        return marks;
    }

    private sealed record Positions(
        Dictionary<PartyRole, Vector3> Return,
        Dictionary<PartyRole, Vector3> Spread,
        Dictionary<PartyRole, Vector3> AfterFirstWing,
        Dictionary<PartyRole, Vector3> AkhMorn);

    private static Positions Run(CrystallizeCorner corner)
    {
        var saved = new Dictionary<PartyRole, Vector3>();
        var spread = new Dictionary<PartyRole, Vector3>();
        var afterFirstWing = new Dictionary<PartyRole, Vector3>();
        var akhMorn = new Dictionary<PartyRole, Vector3>();
        var options = new ScenarioRunOptions
        {
            PlayerRole = MainTank,
            Overrides = o =>
            {
                var overrides = (FruP4CrystallizeTimeStateOverrides)o;
                overrides.Corner = corner;
                overrides.SlowNorthwest = true;
            },
            Probe = p =>
            {
                if (p.Crossed(ReturnHeld)) Capture(p, saved);
                if (p.Crossed(SpreadHeld)) Capture(p, spread);
                if (p.Crossed(FirstWingPassed)) Capture(p, afterFirstWing);
                if (p.Crossed(AkhMornHeld)) Capture(p, akhMorn);
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP4CrystallizeTimeScenario), Mana, seed: 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        return new Positions(saved, spread, afterFirstWing, akhMorn);
    }

    private static void Capture(ScenarioProbe probe, Dictionary<PartyRole, Vector3> into)
    {
        foreach (var role in PerRole.All)
            if (probe.Member(role) is { } member)
                into[role] = member.Position;
    }

    private static void ExpectAt(Dictionary<PartyRole, Vector3> positions, PartyRole role, float octant, float radius)
    {
        var p = positions[role];
        var actual = MathF.Atan2(p.X, -p.Z) / (MathF.PI / 4);
        var off = ((actual - octant) % 8 + 12) % 8 - 4;
        var r = new Vector2(p.X, p.Z).Length();
        Assert.That(MathF.Abs(off), Is.LessThan(0.1f), $"{role} at octant {actual:F2}, expected {octant}");
        Assert.That(r, Is.EqualTo(radius).Within(0.6f), $"{role} at radius {r:F1}");
    }
}
