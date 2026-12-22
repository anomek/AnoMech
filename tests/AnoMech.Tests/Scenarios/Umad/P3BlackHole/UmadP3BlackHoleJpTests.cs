using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Core.Game.Party.PartyRole;
using A = AnoMech.Scenarios.Umad.UmadConstants.ActionId;
using S = AnoMech.Scenarios.Umad.UmadConstants.StatusId;
using B = AnoMech.Scenarios.Umad.UmadConstants.BNpcBaseId;

namespace AnoMech.Tests;

public class UmadP3BlackHoleJpTests
{
    private static int JpIndex => new UmadP3BlackHoleScenario().AiStrats.ToList().FindIndex(s => s.Name == "Yoruha" && s.Group == "JP");

    [Test]
    public void BlizzardPracticeSkipsWavesAndSpreadsOnArenaDiagonals(
        [Range(0, 7)] int direction, [Values] bool supportsFirst)
    {
        var spread = false;
        var centre = false;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleBlizzardScenario), 0, 42, new()
        {
            Overrides = o =>
            {
                var settings = (UmadP3BlackHoleStateOverrides)o;
                settings.KefkaPositions[4] = AnoMech.Scenarios.Direction.All[direction];
                settings.SupportsStackFirst = supportsFirst;
            },
            Probe = p =>
            {
                if (p.Crossed(7.68f))
                {
                    centre = true;
                    var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.KefkaP3);
                    Assert.That(boss.SpawnConfig.Visibility, Is.EqualTo(SpawnVisibility.Visible));
                    var facing = AnoMech.Scenarios.Direction.All[direction].Apply(new Placement(Vector3.Zero, 0f));
                    Assert.That(MathF.Cos(boss.Rotation - facing.Rotation), Is.GreaterThan(0.999f));
                    Assert.That(p.World.Children.OfType<SimEnemy>().Any(e => e.BNpcBaseId == B.BlackHole), Is.False);
                    foreach (var role in Enum.GetValues<PartyRole>())
                        Assert.That(p.Member(role)!.Position.Length(), Is.LessThan(1f));
                }
                if (!p.Crossed(10.73f)) return;
                spread = true;
                var positions = Enum.GetValues<PartyRole>().Select(r => p.Member(r)!.Position).ToArray();
                foreach (var v in positions)
                {
                    Assert.That(v.Length(), Is.GreaterThan(12f));
                    Assert.That(Math.Abs(v.X), Is.EqualTo(Math.Abs(v.Z)).Within(0.01f));
                }
                Assert.That(positions.GroupBy(v => (Math.Sign(v.X), Math.Sign(v.Z))).Select(g => g.Count()),
                    Is.EquivalentTo(new[] { 2, 2, 2, 2 }));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(centre && spread, Is.True);
    }

    [Test]
    public void FirstBlizzardBaitsTogetherInMotionBeforeCornerSpread()
    {
        var samples = new List<Vector3[]>();
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            Probe = p =>
            {
                if (p.Crossed(143.3f) || p.Crossed(146.68f) || p.Crossed(146.95f) ||
                    (p.Time >= 143.61f && p.Time < 146.68f))
                    samples.Add(Enum.GetValues<PartyRole>().Select(r => p.Member(r)!.Position).ToArray());
                if (p.Crossed(149.7f))
                    foreach (var role in Enum.GetValues<PartyRole>())
                        Assert.That(p.Member(role)!.Position.Length(), Is.GreaterThan(12f));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(samples.Count, Is.GreaterThan(30));
        Assert.That(samples.SelectMany(s => s).Max(v => v.Length()), Is.LessThan(1f));
        for (int i = 0; i < 8; i++)
        {
            var path = samples.Select(s => s[i]).ToArray();
            Assert.That(path.Zip(path.Skip(1), Vector3.Distance).Sum(), Is.GreaterThan(17f));
            Assert.That(path.Select(v => (Math.Sign(v.X), Math.Sign(v.Z))).Distinct().Count(), Is.GreaterThanOrEqualTo(4));
        }
    }

    [TestCase(true, "g", 114.38f)]
    [TestCase(false, "e", 114.72f)]
    public void ImplosionDisplaysItsGroundEffectAtTheFrozenCastPosition(bool horizontal, string variant, float at)
    {
        Dictionary<string, string>[] cues = [];
        Placement expected = new();
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            StopAt = 123f,
            Overrides = o => ((UmadP3BlackHoleStateOverrides)o).ImplosionAttack = horizontal ? A.LatitudinalImplosion : A.LongitudinalImplosion,
            Probe = p =>
            {
                if (p.Crossed(113.5f)) expected = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.ChaosP3).Placement();
                if (!p.Crossed(122.5f)) return;
                var fake = (FakeBattleCharas)Natives.BattleCharas;
                cues = fake.Timeline.Rows.Where(r => r["kind"] == "ground_vfx").ToArray();
                Assert.That(cues, Has.Length.EqualTo(2));
                var chaos = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.ChaosP3);
                Assert.That(cues[0]["actor"], Is.EqualTo(chaos.GameObjectId.ObjectId.ToString("X8")));
                Assert.That(cues[0]["detail"], Is.EqualTo($"vfx/monster/m0295/eff/m0295cbbm_sp_{variant}_2lp_c0i.avfx"));
                var global = p.World.Coordinates.ToGlobal(expected.Position);
                Assert.That(float.Parse(cues[0]["x"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(global.X).Within(0.02f));
                Assert.That(float.Parse(cues[0]["z"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(global.Z).Within(0.02f));
                Assert.That(float.Parse(cues[0]["rot"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(expected.Rotation).Within(0.02f));
                Assert.That(float.Parse(cues[0]["t"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(at).Within(0.03f));
                Assert.That(cues[1]["detail"], Is.EqualTo("clear"));
                Assert.That(float.Parse(cues[1]["t"], System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(118.38f).Within(0.03f));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(cues, Has.Length.EqualTo(2));
    }

    [Test]
    public void StoppingDuringImplosionClearsTheGroundEffect()
    {
        FakeBattleCharas? fake = null;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            StopAt = 115.5f,
            Overrides = o => ((UmadP3BlackHoleStateOverrides)o).ImplosionAttack = A.LatitudinalImplosion,
            Probe = p => { if (p.Crossed(115f)) fake = (FakeBattleCharas)Natives.BattleCharas; },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        var cues = fake!.Timeline.Rows.Where(r => r["kind"] == "ground_vfx").ToArray();
        Assert.That(cues, Has.Length.EqualTo(2));
        Assert.That(cues[0]["detail"], Does.EndWith("sp_g_2lp_c0i.avfx"));
        Assert.That(cues[1]["detail"], Is.EqualTo("clear"));
    }

    [TestCase(MainTank, 42.5f, 43.1f)]
    [TestCase(OffTank, 45.5f, 46.1f)]
    [TestCase(MainTank, 83.8f, 84.4f)]
    [TestCase(OffTank, 86.8f, 87.4f)]
    public void HumanTankSurvivesTheirAssignedHitWithoutMitigation(PartyRole role, float takeAt, float stopAt)
    {
        var checkedHit = false;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            PlayerRole = role, UserActionsEnabled = true, StopAt = stopAt,
            Takeovers = [new Takeover(takeAt, null)],
            Probe = p =>
            {
                if (!p.Crossed(takeAt)) return;
                var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.Exdeath);
                p.Member(role)!.SetPosition(boss.Position);
                foreach (var status in p.Member(role)!.ActiveStatusSnapshot.ToArray())
                    if (AnoMech.Core.UserActions.Mitigation.ByStatusId.ContainsKey(status.StatusId)) p.Member(role)!.RemoveStatus(status.StatusId);
                checkedHit = true;
            },
        });
        Assert.That(checkedHit && run.Passed, Is.True, run.ToString());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void BothThunderSetsTargetMainTankThenOffTankEvenWithLegacyPlan(bool mitigationChecks)
    {
        Recorder? recorder = null;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            UserActionsEnabled = mitigationChecks, StopAt = 88f,
            Overrides = o =>
            {
                var s = (UmadP3BlackHoleStateOverrides)o;
                s.ThunderSet1 = ThunderIIIAssignment.MtInvulnsBoth;
                s.ThunderSet2 = ThunderIIIAssignment.OtInvulnsBoth;
            },
            Probe = p => { if (p.Crossed(0.1f)) p.World.SimEvents.Listener = recorder = new(p.World.SimEvents.Listener, p.World); },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        var targets = recorder!.Actions.Where(a => a.Event.Action.ActionId == A.ThunderIII_Resolve)
            .Select(a => a.Event.Hits.Cast<ISimPartyMember>().Single().Role);
        Assert.That(targets, Is.EqualTo(new[] { MainTank, OffTank, MainTank, OffTank }));
    }

    [TestCase(false, 0)]
    [TestCase(true, 0)]
    [TestCase(false, 82)]
    [TestCase(true, 82)]
    [TestCase(true, 409)]
    [TestCase(true, 810)]
    [TestCase(true, 1836)]
    public void RepeatingTankNeedsInvulnerabilityRegardlessOfMitigationSetting(bool mitigationChecks, int invulnerability)
    {
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            PlayerRole = MainTank, UserActionsEnabled = mitigationChecks, StopAt = 46.1f,
            Takeovers = [new Takeover(42.5f, null)],
            Probe = p =>
            {
                if (!p.Crossed(42.5f) && !p.Crossed(45.5f)) return;
                var boss = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.Exdeath);
                p.Member(MainTank)!.SetPosition(boss.Position);
                if (invulnerability != 0) p.Member(MainTank)!.AddStatus((ushort)invulnerability, 8f);
            },
        });
        if (invulnerability != 0) Assert.That(run.Passed, Is.True, run.ToString());
        else Assert.That(run.Deaths.Any(d => d.Role == MainTank && d.ActionId == A.ThunderIII_Resolve), Is.True, run.ToString());
    }

    [TestCase(true)]
    [TestCase(false)]
    public void JapanStrategyReplicatesToAPeer(bool bot)
    {
        var run = MultiplayerRun.Play(typeof(UmadP3BlackHoleScenario), JpIndex, 42,
            new PlayerSeat(MeleeDpsA), [new PlayerSeat(CasterDps, bot)], immortal: !bot);
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Relay.Rejected, Is.Empty);
        Assert.That(ClientParity.Compare(run, run.Peers[0]), Is.Empty);
    }

    [Test]
    public void JapanDecisionGroupsMatchTheGuide()
    {
        var checkedGroups = false;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            StopAt = 1f,
            Probe = p =>
            {
                if (!p.Crossed(0.5f)) return;
                foreach (var role in new[] { OffTank, ShieldHealer, MeleeDpsA, MeleeDpsB })
                    Assert.That(p.Member(role)!.HasStatus(S.EpicHero), Is.True, role.ToString());
                foreach (var role in new[] { MainTank, RegenHealer, PhysRangedDps, CasterDps })
                    Assert.That(p.Member(role)!.HasStatus(S.FatedHero), Is.True, role.ToString());
                checkedGroups = true;
            },
        });
        Assert.That(run.Passed && checkedGroups, Is.True, run.ToString());
    }

    [Test]
    public void JapanStrategyIsSelectableAlongsideBothOriginalStrategies()
    {
        var scenario = new UmadP3BlackHoleScenario();
        Assert.That(JpIndex, Is.EqualTo(2));
        Assert.That(scenario.AiStrats.Take(2).Select(s => s.Name), Is.EqualTo(new[] { "Black Hole: D>S>A", "Black Hole: S>D>A" }));
    }

    private sealed class Recorder(IWorldEventListener? inner, SimWorld world) : IWorldEventListener
    {
        public readonly List<(float At, ActionResolved Event)> Actions = [];
        public void OnActionResolved(ActionResolved resolved) { Actions.Add((world.Events.Elapsed, resolved)); inner?.OnActionResolved(resolved); }
        public void OnStatusAdded(StatusAdded added) => inner?.OnStatusAdded(added);
        public void OnStatusLost(StatusLost lost) => inner?.OnStatusLost(lost);
        public void OnTetherEnded(TetherEnded ended) => inner?.OnTetherEnded(ended);
    }

    [Test]
    public void JapanTetherRecipientsMatchEveryVolleyOfTheGuide()
    {
        Recorder? recorder = null;
        IReadOnlyDictionary<Sign, PartyRole> markers = null!;
        var observedWaves = 0;
        var firstPullChecked = false;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            Overrides = o => UmadP3BlackHoleScenarioTests.Pin((UmadP3BlackHoleStateOverrides)o),
            Probe = p =>
            {
                if (p.Crossed(0.1f))
                {
                    p.World.SimEvents.Listener = recorder = new(p.World.SimEvents.Listener, p.World);
                    markers = UmadP3BlackHoleAi.JapanMarkers(((UmadP3BlackHoleScenario)p.Game.ActiveScenario!).LastState!);
                }
                foreach (var at in new[] { 25.5f, 56f, 90.3f, 124.1f })
                    if (p.Crossed(at))
                    {
                        Assert.That(p.World.Children.OfType<SimEnemy>().Count(e => e.IsActive && e.BNpcBaseId == B.BlackHole), Is.EqualTo(11), $"at {at}");
                        observedWaves++;
                    }
                if (p.Crossed(31.8f))
                {
                    var tether = p.World.Children.OfType<SimTether>().Single(t => t.IsActive);
                    Assert.That(((ISimPartyMember)tether.B!).Role, Is.EqualTo(markers[Sign.Attack1]));
                    var hole = tether.A!.Position;
                    var holder = tether.B!.Position;
                    Assert.That(hole.X * holder.Z - hole.Z * holder.X, Is.LessThan(0), "The first beam must be baited counterclockwise");
                    firstPullChecked = true;
                }
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        Assert.That(observedWaves, Is.EqualTo(4));
        Assert.That(firstPullChecked, Is.True);
        var volleys = recorder!.Actions.Where(a => a.Event.Action.ActionId == A.Nothingness)
            .GroupBy(a => MathF.Round(a.At, 1)).OrderBy(g => g.Key).ToArray();
        Sign[][] expected =
        [
            [Sign.Attack1], [Sign.Attack1, Sign.Attack2],
            [Sign.Attack1, Sign.Attack2, Sign.Attack3], [Sign.Bind1, Sign.Attack2, Sign.Attack3], [Sign.Bind1, Sign.Bind2, Sign.Attack3],
            [Sign.Bind1, Sign.Bind2, Sign.Bind3], [Sign.Ignore1, Sign.Bind2, Sign.Bind3], [Sign.Ignore1, Sign.Ignore2, Sign.Bind3],
            [Sign.Ignore1, Sign.Ignore2], [Sign.Ignore2],
        ];
        Assert.That(volleys, Has.Length.EqualTo(expected.Length));
        for (var i = 0; i < expected.Length; i++)
        {
            var targets = volleys[i].SelectMany(a => a.Event.Hits).Cast<ISimPartyMember>().Select(m => m.Role);
            Assert.That(targets, Is.EquivalentTo(expected[i].Select(s => markers[s])), $"volley {i + 1} at {volleys[i].Key}");
        }
    }

    [Test]
    public void MarkersShuffleWithinEachDebuffGroupWithoutRolePriority()
    {
        var firstOrders = new HashSet<string>();
        var secondOrders = new HashSet<string>();
        var thirdOrders = new HashSet<string>();
        var repeat = new Dictionary<int, string>();
        for (var seed = 0; seed < 128; seed++)
        {
            var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, seed, new()
            {
                StopAt = 9f,
                Overrides = o => UmadP3BlackHoleScenarioTests.Pin((UmadP3BlackHoleStateOverrides)o),
                Probe = p =>
                {
                    if (!p.Crossed(8.6f)) return;
                    var state = ((UmadP3BlackHoleScenario)p.Game.ActiveScenario!).LastState!;
                    var markers = UmadP3BlackHoleAi.JapanMarkers(state);
                    Assert.That(markers.Values.Distinct().Count(), Is.EqualTo(8));
                    var first = new[] { Sign.Attack1, Sign.Attack2, Sign.Attack3 }.Select(s => markers[s]).ToArray();
                    var second = new[] { Sign.Bind1, Sign.Bind2, Sign.Bind3 }.Select(s => markers[s]).ToArray();
                    var third = new[] { Sign.Ignore1, Sign.Ignore2 }.Select(s => markers[s]).ToArray();
                    Assert.That(first, Is.EquivalentTo(new[] { MainTank, MeleeDpsA, ShieldHealer }));
                    Assert.That(second, Is.EquivalentTo(new[] { OffTank, MeleeDpsB, CasterDps }));
                    Assert.That(third, Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps }));
                    firstOrders.Add(string.Join(",", first)); secondOrders.Add(string.Join(",", second)); thirdOrders.Add(string.Join(",", third));
                    repeat[seed] = string.Join(",", state.JapanSeats);
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString());
        }
        Assert.That(firstOrders.Count, Is.EqualTo(6));
        Assert.That(secondOrders.Count, Is.EqualTo(6));
        Assert.That(thirdOrders.Count, Is.EqualTo(2));
        ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            StopAt = 9f,
            Overrides = o => UmadP3BlackHoleScenarioTests.Pin((UmadP3BlackHoleStateOverrides)o),
            Probe = p => { if (p.Crossed(8.6f)) Assert.That(string.Join(",", ((UmadP3BlackHoleScenario)p.Game.ActiveScenario!).LastState!.JapanSeats), Is.EqualTo(repeat[42])); },
        });
    }

    [Test]
    public void AccretionAlwaysCleansesHealerBeforeDpsAcrossRandomAssignments()
    {
        for (var seed = 0; seed < 24; seed++)
        {
            PartyRole? healer = null, dps = null;
            var checkedOrder = false;
            var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, seed, new()
            {
                StopAt = 18f,
                Probe = p =>
                {
                    if (p.Crossed(9f))
                    {
                        var holders = p.World.Party.ActiveMembers().OfType<ISimPartyMember>()
                            .Where(m => ((SimCharacter)m).HasStatus(S.Accretion)).ToArray();
                        healer = holders.Single(m => !m.Role.IsDps()).Role;
                        dps = holders.Single(m => m.Role.IsDps()).Role;
                    }
                    if (p.Crossed(12.6f))
                    {
                        Assert.That(p.Member(healer!.Value)!.HasStatus(S.Accretion), Is.False);
                        Assert.That(p.Member(dps!.Value)!.HasStatus(S.Accretion), Is.True);
                        checkedOrder = true;
                    }
                },
            });
            Assert.That(run.Passed && checkedOrder, Is.True, $"seed={seed}: {run}");
        }
    }

    private static IEnumerable<TestCaseData> Branches()
    {
        for (var mask = 0; mask < 8; mask++)
        foreach (var horizontal in new[] { false, true })
        foreach (var supportsFirst in new[] { false, true })
            yield return new TestCaseData(mask, horizontal, supportsFirst);
    }

    private static IEnumerable<TestCaseData> RandomLayouts()
        => Enumerable.Range(0, 64).Select(seed => new TestCaseData(seed));

    [TestCaseSource(nameof(RandomLayouts))]
    public void JapanStrategyClearsRandomBossPositionsAndBlackHoleLayouts(int seed)
    {
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, seed);
        Assert.That(run.Passed, Is.True, run.ToString());
    }

    [TestCaseSource(nameof(Branches))]
    public void EachForcedBranchClearsAndOnlyItsChosenAttacksResolve(int mask, bool horizontal, bool supportsFirst)
    {
        Recorder? recorder = null;
        float chaosFacing = 0;
        var run = ScenarioRun.Execute(typeof(UmadP3BlackHoleScenario), JpIndex, 42, new()
        {
            Overrides = o =>
            {
                var s = (UmadP3BlackHoleStateOverrides)o;
                UmadP3BlackHoleScenarioTests.Pin(s);
                for (var i = 0; i < 3; i++)
                {
                    s.SlapAttacks[i] = (mask & (1 << i)) != 0 ? A.SlapHappy_Left : A.SlapHappy_Right;
                    s.ConeTargets[i] = null;
                }
                s.ImplosionAttack = horizontal ? A.LatitudinalImplosion : A.LongitudinalImplosion;
                s.StackTargets = null;
                s.SupportsStackFirst = supportsFirst;
            },
            Probe = p =>
            {
                if (p.Crossed(0.1f)) p.World.SimEvents.Listener = recorder = new(p.World.SimEvents.Listener, p.World);
                if (p.Crossed(113.5f)) chaosFacing = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == B.ChaosP3).Rotation;
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString());
        for (var i = 0; i < 3; i++)
        {
            var from = new[] { 24f, 55f, 123f }[i];
            var followups = recorder!.Actions.Where(a => a.At >= from && a.At < from + 1f
                && a.Event.Action.ActionId is A.ShockingImpact or A.ShockwaveCone).ToArray();
            var stack = (mask & (1 << i)) != 0;
            Assert.That(followups, Has.Length.EqualTo(stack ? 1 : 3));
            Assert.That(followups.All(a => a.Event.Action.ActionId == (stack ? A.ShockingImpact : A.ShockwaveCone)), Is.True);
        }
        var implosions = recorder!.Actions.Where(a => a.Event.Action.ActionId == A.Shockwave).ToArray();
        Assert.That(implosions, Has.Length.EqualTo(4));
        Assert.That(implosions[0].At, Is.EqualTo(implosions[1].At));
        Assert.That(implosions[2].At - implosions[0].At, Is.EqualTo(2.02f).Within(0.04f));
        var expectedAxis = chaosFacing + (horizontal ? MathF.PI / 2 : 0);
        Assert.That(MathF.Abs(MathF.Cos(implosions[0].Event.Origin.Rotation - expectedAxis)), Is.GreaterThan(0.999f));
        Assert.That(MathF.Abs(MathF.Cos(implosions[2].Event.Origin.Rotation - expectedAxis - MathF.PI / 2)), Is.GreaterThan(0.999f));
        var stacks = recorder.Actions.Where(a => a.Event.Action.ActionId == A.KnockDown).ToArray();
        Assert.That(stacks, Has.Length.EqualTo(2));
        Assert.That(stacks[0].Event.Hits.Cast<ISimPartyMember>().All(m => m.Role.IsDps() != supportsFirst), Is.True);
        Assert.That(stacks[1].Event.Hits.Cast<ISimPartyMember>().All(m => m.Role.IsDps() == supportsFirst), Is.True);
    }
}
