using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P25Intermission;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using System.Numerics;
using static AnoMech.Tests.NegativeRun;
using static AnoMech.Scenarios.Fru.P25Intermission.FruP25IntermissionTimeline;

namespace AnoMech.Tests;

public class FruP25IntermissionTests
{
    [Test]
    public void CatalogExposesJapanesePartyFinderCrystalPractice()
    {
        var scenario = ScenarioCatalog.Create().Scenarios.SingleOrDefault(s => s.Phase.Zone.Name == "Futures Rewritten" && s.Phase.Name == "P2.5");
        Assert.That(scenario, Is.Not.Null, "P2.5 crystal practice must be selectable");
        Assert.That(scenario!.AiStrats.Any(ai => ai.Group == "JP" && ai.Name.Contains("Yoruha")), Is.True);
    }

    [Test]
    public void OpeningWaitsInTheCenterAndCrystalsDoNotAppearDuringTheTransition()
    {
        var checkedStart = false;
        var checkedGap = false;
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            StopAt = CrystalsAt - 0.1f,
            Probe = p =>
            {
                if (p.Crossed(0.1f))
                {
                    foreach (var role in Enum.GetValues<PartyRole>()) Assert.That(p.Member(role)!.Position.Length(), Is.LessThan(2), $"{role} central entry");
                    checkedStart = true;
                }
                if (!p.Crossed(CrystalsAt - 0.6f)) return;
                Assert.That(p.World.Children.OfType<SimEnemy>().Any(e => e.SpawnConfig.BNpcBaseId is 17827 or 17828), Is.False, "No crystals during the post-thaw reposition window");
                Assert.That(p.Member(PartyRole.MainTank)!.Position.Length(), Is.GreaterThan(16), "Players can reposition before crystals appear");
                checkedGap = true;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(checkedStart && checkedGap, Is.True);
    }

    [TestCase(PartyRole.MainTank)]
    [TestCase(PartyRole.OffTank)]
    [TestCase(PartyRole.RegenHealer)]
    [TestCase(PartyRole.ShieldHealer)]
    [TestCase(PartyRole.MeleeDpsA)]
    [TestCase(PartyRole.MeleeDpsB)]
    [TestCase(PartyRole.PhysRangedDps)]
    [TestCase(PartyRole.CasterDps)]
    public void SwellingFrostPushesTenYalmsAndFreezesUntilTheRepositionWindow(PartyRole role)
    {
        var before = Vector3.Zero;
        var frozen = Vector3.Zero;
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            PlayerRole = role,
            StopAt = CrystalsAt + 0.2f,
            Probe = p =>
            {
                var member = p.Member(role)!;
                if (p.Crossed(13f)) before = member.Position;
                if (p.Crossed(14.5f))
                {
                    frozen = member.Position;
                    Assert.That(Vector3.Distance(before, frozen), Is.EqualTo(10).Within(0.25f));
                    Assert.That(member.HasStatus(2252), Is.True, "Deep Freeze must be visible");
                    member.MoveTo(new Vector3(15, 0, 0));
                }
                if (p.Crossed(KnockbackAt + 3.7f)) Assert.That(Vector3.Distance(frozen, member.Position), Is.LessThan(0.15f), "Movement is locked during freeze");
                if (p.Crossed(KnockbackAt + 4.3f)) Assert.That(member.HasStatus(2252), Is.False, "The requested four-second freeze must have ended");
                if (p.Crossed(CrystalsAt + 0.1f)) Assert.That(p.World.Children.OfType<SimEnemy>().Count(e => e.SpawnConfig.BNpcBaseId is 17827 or 17828), Is.EqualTo(8));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void JapaneseAssignmentClearsAtEveryCrystalBreakSpeed(int speed)
    {
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            Overrides = o => ((FruP25IntermissionSettings)o).CrystalBreakSpeed = speed,
        });
        Assert.That(run.Passed, Is.True, $"{run.Failure}; {string.Join(", ", run.Deaths.Select(d => $"{d.Role}@{d.Time}: {d.Cause}"))}; {string.Join(",", run.MechanicFailures.Select(f => f.Reason))}; {run.ArtifactDirectory}");
    }

    private static IEnumerable<TestCaseData> SeatsAndSpeeds()
        => from role in Enum.GetValues<PartyRole>() from speed in Enumerable.Range(0, 3)
           select new TestCaseData(role, speed);

    [TestCaseSource(nameof(SeatsAndSpeeds))]
    public void EverySeatClearsAndReturnsToItsCorrectGroup(PartyRole role, int speed)
    {
        for (var seed = 0; seed < 8; seed++)
        {
            var positions = new Dictionary<PartyRole, Vector3>();
            var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, seed, new()
            {
                PlayerRole = role,
                Overrides = o => ((FruP25IntermissionSettings)o).CrystalBreakSpeed = speed,
                Probe = p =>
                {
                    if (p.Crossed(FinishAt - 6.5f))
                        foreach (var seat in Enum.GetValues<PartyRole>()) positions[seat] = p.Member(seat)!.Position;
                },
            });
            Assert.That(run.Passed, Is.True, $"{role}, speed={speed}, seed={seed}: {run}; {run.ArtifactDirectory}");
            foreach (var (seat, position) in positions)
                Assert.That(position.Length(), FruP25IntermissionJpAi.Octant(seat) % 2 == 0 ? Is.LessThan(7.25f) : Is.GreaterThan(9f), seat.ToString());
            Assert.That(positions.Count, Is.EqualTo(8));
        }
    }

    [Test]
    public void StationaryStormBaitDies()
        => Negative<FruP25IntermissionScenario>(PartyRole.MainTank)
            .TeleportAt(FirstStormAt - 0.2f, new(0, -18))
            .ShouldKill(FruP25IntermissionActions.StormId, PartyRole.MainTank);

    [Test]
    public void BaitingADarkConeIntoTheIceVeilFails()
        => Negative<FruP25IntermissionScenario>(PartyRole.ShieldHealer)
            .TeleportAt(FirstBlizzardAt - 0.2f, new(3.5f, -3.5f))
            .ShouldFail();

    [Test]
    public void EnteringAnExistingRayPuddleAppliesLethalBleeding()
    {
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((FruP25IntermissionSettings)o).CrystalBreakSpeed = 2,
            Takeovers = [new(FirstRayAt + 0.8f, null)],
            Probe = p =>
            {
                if (!p.Crossed(FirstRayAt + 0.85f)) return;
                var puddle = p.World.Children.OfType<SimEventObject>().First(e => e.EObjRowId == 0x1EA1CB);
                p.Member(PartyRole.MainTank)!.SetPosition(puddle.Position);
                p.Member(PartyRole.MainTank)!.StopMoving();
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.StatusId == AnoMech.Scenarios.Fru.FruConstants.StatusId.Bleeding), Is.True, run.ToString());
    }

    [Test]
    public void SlowBreakProducesThreeNewRayPositionsPerCrystal()
    {
        var drops = new List<Vector3>();
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            StopAt = FirstRayAt + 4.9f,
            Overrides = o => ((FruP25IntermissionSettings)o).CrystalBreakSpeed = 2,
            Probe = p =>
            {
                if (!p.Crossed(FirstRayAt + 4.8f)) return;
                var puddles = p.World.Children.OfType<SimEventObject>().Where(e => e.EObjRowId == 0x1EA1CB).ToArray();
                drops.AddRange(puddles.Select(e => e.Position));
                Assert.That(puddles.All(e => (e.SpawnConfig.Arg2 & 0xFFFF) == 3), Is.True);
                Assert.That(puddles.Select(e => e.SpawnConfig.Arg2).Distinct().Count(), Is.EqualTo(12));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(drops.Count, Is.EqualTo(12));
        for (var i = 0; i < 4; i++)
        {
            Assert.That(Vector3.Distance(drops[i], drops[i + 4]), Is.GreaterThan(4));
            Assert.That(Vector3.Distance(drops[i + 4], drops[i + 8]), Is.GreaterThan(4));
        }
    }

    [Test]
    public void IceVeilShowsTheFortySecondEnrageCast()
    {
        var run = ScenarioRun.Execute(typeof(FruP25IntermissionScenario), 0, 1, new()
        {
            StopAt = EndlessIceAgeAt + 0.1f,
            Probe = p => { if (p.Crossed(EndlessIceAgeAt + 0.05f)) p.Snapshot("Ice Veil enrage cast"); },
            TimelinePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "fru25-enrage.csv"),
        });
        var timeline = File.ReadAllText(Path.Combine(TestContext.CurrentContext.WorkDirectory, "fru25-enrage.csv"));
        Assert.That(timeline, Does.Contain("40259"));
    }

    [Test]
    public void StandingAtTheEdgeBeforeSwellingFrostGetsKnockedOff()
        => Negative<FruP25IntermissionScenario>(PartyRole.MainTank)
            .TeleportAt(KnockbackAt - 0.2f, new(0, -15))
            .ShouldKill(TheEnvironment, PartyRole.MainTank);

    [TestCase(PartyRole.MainTank, 0)]
    [TestCase(PartyRole.OffTank, 4)]
    [TestCase(PartyRole.RegenHealer, 5)]
    [TestCase(PartyRole.ShieldHealer, 1)]
    [TestCase(PartyRole.MeleeDpsA, 6)]
    [TestCase(PartyRole.MeleeDpsB, 2)]
    [TestCase(PartyRole.PhysRangedDps, 7)]
    [TestCase(PartyRole.CasterDps, 3)]
    public void PartyFinderRolesMatchThePublishedMacro(PartyRole role, int octant)
        => Assert.That(FruP25IntermissionJpAi.Octant(role), Is.EqualTo(octant));
}
