using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Umad.P2Trine;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios;
namespace AnoMech.Tests;

public class UmadP2TrineTests
{
    [Test]
    public void SeparateRunsDoNotShareBoundTriangleModels()
    {
        FakeGame.Install();
        var first = new UmadP2TrineState(new Rng(0), new());
        var second = new UmadP2TrineState(new Rng(0), new());
        var world = new SimWorld(new EventScheduler());
        var preview = world.SpawnEventObject(new() { EObjId = first.Triangles[0].ObjectId, Placement = new(Vector3.Zero, 0) })!;
        first.Triangles[0].BindPreview(preview);
        Assert.That(second.Triangles[0].Vertices.Any(p => Vector2.Distance(p, new(-5.7735027f, -10f)) < 0.01f), Is.True);
        preview.Despawn();
    }

    [TestCase(11.5f, false)]
    [TestCase(-11.5f, true)]
    public void CentralDamageFollowsRenderedRotationInsteadOfActorRotation(float x, bool shouldHit)
    {
        var run = ScenarioRun.Execute(ScenarioType(), 0, 42, new()
        {
            PlayerRole = PartyRole.CasterDps,
            Overrides = o =>
            {
                var s = (UmadP2TrineStateOverrides)o;
                s.Pattern = 0;
                s.CenterPointsRight = true;
                s.LeftWing = true;
            },
            Probe = p =>
            {
                if (!p.Crossed(8f)) return;
                ((FakeEventObjects)Natives.EventObjects).VisualTransformOverride = placement =>
                    Matrix4x4.CreateRotationY(placement.Position.X == 100f && placement.Position.Z == 100f ? placement.Rotation + MathF.PI : placement.Rotation)
                    * Matrix4x4.CreateTranslation(placement.Position);
            },
            Takeovers = [new(19.7f, new(x, 0))],
            StopAt = 20.28f,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Failure, Is.Null, run.ToString());
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.CasterDps && d.ActionId == 47840), Is.EqualTo(shouldHit), run.ToString());
    }

    [TestCase(0x1EBFB2u, 1f)]
    [TestCase(0x1EBFB3u, -1f)]
    public void TriangleTipsFollowTheRenderedModelWhenActorAndModelTransformsDiffer(uint objectId, float sign)
    {
        var game = FakeGame.Install();
        game.EventObjects.VisualTransformOverride = _ => Matrix4x4.CreateScale(2f)
            * Matrix4x4.CreateRotationY(sign * MathF.PI / 2f + MathF.PI / 2f) * Matrix4x4.CreateTranslation(103f, 0, 98f);
        var world = new SimWorld(new EventScheduler()) { ScenarioOrigin = new(100f, 0, 100f) };
        var triangle = world.SpawnEventObject(new() { EObjId = objectId, Placement = new(Vector3.Zero, 0) })!;
        var tips = TrineTriangle.VerticesOf(triangle);
        Vector2[] expected = [new(3f, -2f - sign * 2f * TrineTriangle.Circumradius),
            new(13f, -2f + sign * TrineTriangle.Circumradius),
            new(-7f, -2f + sign * TrineTriangle.Circumradius)];
        foreach (var tip in expected)
            Assert.That(tips.Any(p => Vector2.Distance(p, tip) < 0.01f), Is.True, tip.ToString());
        triangle.Despawn();
    }

    [TestCase(0x1EBFB2u, 1f)]
    [TestCase(0x1EBFB3u, -1f)]
    public void TriangleTipsFollowTheSpawnedObjectsPositionAndRotation(uint objectId, float sign)
    {
        FakeGame.Install();
        var world = new SimWorld(new EventScheduler());
        var triangle = world.SpawnEventObject(new()
        {
            EObjId = objectId,
            Placement = new(new(3f, 0f, -2f), sign * MathF.PI / 2f + MathF.PI / 2f),
        })!;
        var tips = TrineTriangle.VerticesOf(triangle);
        Vector2[] expected = [new(3f, -2f - sign * TrineTriangle.Circumradius),
            new(8f, -2f + sign * TrineTriangle.Circumradius / 2),
            new(-2f, -2f + sign * TrineTriangle.Circumradius / 2)];
        foreach (var tip in expected)
            Assert.That(tips.Any(p => Vector2.Distance(p, tip) < 0.01f), Is.True, tip.ToString());
        triangle.Despawn();
    }

    [Test]
    public void ResolvedTrianglesDisappearWhilePendingWavesRemain()
    {
        var checks = 0;
        ScenarioRun.Execute(ScenarioType(), 0, 42, new ScenarioRunOptions
        {
            StopAt = 20.1f,
            Probe = p =>
            {
                foreach (var (at, remaining) in new[] { (10f, 7), (16f, 4), (18f, 3), (20f, 0) })
                {
                    if (!p.Crossed(at)) continue;
                    Assert.That(p.World.Children.OfType<SimEventObject>().Count(e => e.IsAlive), Is.EqualTo(remaining), $"at {at}s");
                    checks++;
                }
            },
        });
        Assert.That(checks, Is.EqualTo(4));
    }

    [Test]
    public void CentralThirdWaveIncludesBothArticleOrientations()
    {
        var left = false;
        var right = false;
        for (var seed = 0; seed < 100; seed++)
        {
            var vertices = new UmadP2TrineState(new Rng(seed), new()).WaveVertices(2);
            left |= vertices.Any(p => Vector2.Distance(p, new(-5.7735027f, 0)) < 0.01f);
            right |= vertices.Any(p => Vector2.Distance(p, new(5.7735027f, 0)) < 0.01f);
        }
        Assert.That(left && right, Is.True, "The center must not always use the left-pointing blast positions");
    }

    [Test]
    public void OuterDirectionsAndWaveOrdersMatchTheSuppliedImages()
    {
        int[][] expected = [[0, 2, 1, 0, 0, 2, 2], [0, 0, 0, 2, 1, 2, 2], [2, 2, 0, 0, 0, 1, 2]];
        for (var pattern = 0; pattern < UmadP2TrineState.PatternCount; pattern++)
        {
            var state = new UmadP2TrineState(new Rng(0), new() { Pattern = pattern });
            Assert.That(Enumerable.Range(0, 7).Select(state.WaveOf), Is.EqualTo(expected[pattern]));
            Assert.That(state.Triangles.Take(6).Select(t => t.PointsRight), Is.EqualTo(new[] { true, true, false, true, false, true }));
        }
    }

    [Test]
    public void EveryTriangleIsShownBeforeItsCountdownStarts()
    {
        var path = Path.GetTempFileName();
        try
        {
            ScenarioRun.Execute(ScenarioType(), 0, 42, new ScenarioRunOptions { StopAt = 10f, TimelinePath = path });
            var rows = File.ReadAllLines(path);
            var shows = rows.Where(r => r.Contains(",ac,") && r.Contains(",0x19D,") && r.Contains("\"0x1,0x2\"")).ToArray();
            var countdowns = rows.Where(r => r.Contains(",ac,") && r.Contains(",0x19D,") && r.Contains("\"0x10,0x20\"")).ToArray();
            Assert.That(shows, Has.Length.EqualTo(7), "Hidden Trine VFX must be enabled before arming the countdown");
            Assert.That(countdowns, Has.Length.EqualTo(7));
            foreach (var countdown in countdowns)
            {
                var actor = countdown.Split(',')[2];
                Assert.That(rows.Take(Array.IndexOf(rows, countdown)).Any(r => shows.Contains(r) && r.Split(',')[2] == actor), Is.True);
            }
        }
        finally { File.Delete(path); }
    }
    internal static Type ScenarioType()
    {
        var scenario = ScenarioCatalog.Create().Scenarios.FirstOrDefault(s => s.Name == "Trine");
        Assert.That(scenario, Is.Not.Null, "P2 Trine is not registered");
        return scenario!.GetType();
    }

    [Test]
    public void YoruhaTrineIsRegistered()
    {
        var scenario = (IScenario)Activator.CreateInstance(ScenarioType())!;
        Assert.That(scenario.Phase.Name, Is.EqualTo("P2"));
        Assert.That(scenario.AiStrats.Single().Name, Is.EqualTo("Yoruha"));
        Assert.That(scenario.AiStrats.Single().Group, Is.EqualTo("JP"));
    }

    [Test]
    public void AllGuidePatternsAndWingsClearInsideArenaWithCorrectTankBaits()
    {
        for (var pattern = 0; pattern < UmadP2TrineState.PatternCount; pattern++)
        foreach (var left in new[] { false, true })
        foreach (var rightCenter in new[] { false, true })
        {
            var escaped = false;
            PartyRole? closest = null, furthest = null;
            var separated = false;
            var run = ScenarioRun.Execute(ScenarioType(), 0, 42, new ScenarioRunOptions
            {
                Overrides = o =>
                {
                    var s = (UmadP2TrineStateOverrides)o;
                    s.Pattern = pattern;
                    s.LeftWing = left;
                    s.CenterPointsRight = rightCenter;
                },
                Probe = p =>
                {
                    var members = Enum.GetValues<PartyRole>().Select(r => (Role: r, Member: p.Member(r)!)).ToArray();
                    escaped |= members.Any(m => new Vector2(m.Member.Position.X, m.Member.Position.Z).Length() > 20.01f);
                    if (!p.Crossed(20.25f)) return;
                    var sorted = members.OrderBy(m => m.Member.Position.LengthSquared()).ToArray();
                    closest = sorted[0].Role;
                    furthest = sorted[^1].Role;
                    var mt = p.Member(PartyRole.MainTank)!.Position;
                    var st = p.Member(PartyRole.OffTank)!.Position;
                    separated = Vector3.Distance(mt, st) > 7f &&
                        members.Where(m => (int)m.Role >= 2).All(m =>
                            Vector3.Distance(m.Member.Position, mt) > 7f && Vector3.Distance(m.Member.Position, st) > 7f);
                },
            });
            Assert.Multiple(() =>
            {
                Assert.That(run.Passed, $"pattern={pattern} left={left} centerRight={rightCenter}: {run}");
                Assert.That(escaped, Is.False);
                Assert.That(closest, Is.EqualTo(PartyRole.MainTank));
                Assert.That(furthest, Is.EqualTo(PartyRole.OffTank));
                Assert.That(separated, Is.True);
            });
        }
    }

    [Test]
    public void OneHundredSeededRollsClear()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var run = ScenarioRun.Execute(ScenarioType(), 0, seed);
            Assert.That(run.Passed, run.ToString);
        }
    }

    [Test]
    public void CenterTriangleAlwaysThirdAndBlastCountsMatchObservedWaves()
    {
        for (var pattern = 0; pattern < UmadP2TrineState.PatternCount; pattern++)
        {
            var state = new UmadP2TrineState(new Rng(0), new() { Pattern = pattern });
            Assert.Multiple(() =>
            {
                Assert.That(state.WaveOf(6), Is.EqualTo(2));
                Assert.That(new[] { state.WaveVertices(0).Count, state.WaveVertices(1).Count, state.WaveVertices(2).Count }, Is.EqualTo(new[] { 9, 3, 9 }));
            });
        }
    }

    private static NegativeRun<UmadP2TrineScenario> Trine(PartyRole role)
        => Negative<UmadP2TrineScenario>(role).Overrides<UmadP2TrineStateOverrides>(o =>
        {
            o.Pattern = 0;
            o.LeftWing = true;
            o.CenterPointsRight = false;
        });

    [Test]
    public void FirstTriangleVertexKills()
        => Trine(PartyRole.CasterDps).TeleportAt(15.5f, new(-17.3205f, -10f)).ShouldKill(47840, PartyRole.CasterDps);

    [Test]
    public void SecondWaveStillExplodesAfterFirstClears()
        => Trine(PartyRole.CasterDps).TeleportAt(17.5f, new(17.320508f, 0f)).ShouldKill(47840, PartyRole.CasterDps);

    [TestCase(true, 0, 11.7f, true)]
    [TestCase(true, 0, 11.9f, false)]
    [TestCase(false, 2, -11.7f, true)]
    [TestCase(false, 2, -11.9f, false)]
    [TestCase(false, 0, 10f, false)]
    [TestCase(true, 0, 10f, true)]
    public void CentralVertexBlastUsesItsActualOrientationAndSixYalmRadius(bool rightCenter, int pattern, float x, bool shouldHit)
    {
        var run = ScenarioRun.Execute(ScenarioType(), 0, 42, new()
        {
            PlayerRole = PartyRole.CasterDps,
            Overrides = o =>
            {
                var s = (UmadP2TrineStateOverrides)o;
                s.Pattern = pattern;
                s.CenterPointsRight = rightCenter;
                s.LeftWing = true;
            },
            Probe = p =>
            {
                if (!p.Crossed(19.6f)) return;
                foreach (var triangle in p.World.Children.OfType<SimEventObject>().Where(t => t.Position.LengthSquared() > 0.01f))
                    triangle.Despawn();
            },
            Takeovers = [new(19.7f, new(x, 0))],
            StopAt = 20.28f,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Failure, Is.Null);
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.CasterDps && d.ActionId == 47840), Is.EqualTo(shouldHit), run.ToString());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void CenterTelegraphAndActualDamageQueriesUseTheSameThreeVertices(bool rightCenter)
    {
        var headings = new List<float>();
        var explosions = new HashSet<Vector2>();
        void Record(AoeQuery query)
        {
            if (query.ActionId != 47840 || query.Source.Position.LengthSquared() > 36) return;
            explosions.Add(new(query.Source.Position.X, query.Source.Position.Z));
        }
        AoeQuery.Evaluated += Record;
        try
        {
            var run = ScenarioRun.Execute(ScenarioType(), 0, 42, new()
            {
                Overrides = o => ((UmadP2TrineStateOverrides)o).CenterPointsRight = rightCenter,
                Probe = p =>
                {
                    if (!p.Crossed(9.3f)) return;
                    var previews = p.World.Children.OfType<SimEventObject>().Where(e => e.EObjRowId is 0x1EBFB2 or 0x1EBFB3).ToArray();
                    Vector2[] centers = [new(-11.547f, -10), new(2.887f, -15), new(14.434f, -5), new(11.547f, 10),
                        new(-2.887f, 15), new(-14.434f, 5), Vector2.Zero];
                    foreach (var center in centers)
                        headings.Add(previews.Single(e => Vector2.Distance(new(e.Position.X, e.Position.Z), center) < 0.01f).Rotation);
                },
            });
            Assert.That(run.Passed, Is.True, run.ToString());
            var east = MathF.PI / 2;
            Assert.That(headings, Is.EqualTo(new[] { east, east, -east, east, -east, east, rightCenter ? east : -east }).Within(0.001f));
            var sign = rightCenter ? 1 : -1;
            Vector2[] expected = [new(sign * 5.7735027f, 0), new(sign * -2.8867513f, 5), new(sign * -2.8867513f, -5)];
            Assert.That(explosions.Count, Is.EqualTo(3));
            foreach (var point in expected) Assert.That(explosions.Any(p => Vector2.Distance(p, point) < 0.01f), Is.True, point.ToString());
        }
        finally { AoeQuery.Evaluated -= Record; }
    }

    [Test]
    public void CenterIsNotSafeBeforeThirdWave()
        => Trine(PartyRole.CasterDps).TeleportAt(19.7f, Vector2.Zero).ShouldKill(47840, PartyRole.CasterDps);

    [TestCase(true, 8f, 47821u)]
    [TestCase(false, -8f, 47822u)]
    public void WrongWingHalfKills(bool left, float x, uint action)
        => Negative<UmadP2TrineScenario>(PartyRole.CasterDps)
            .Overrides<UmadP2TrineStateOverrides>(o => { o.Pattern = 0; o.LeftWing = left; })
            .TeleportAt(8.5f, new(x, 0)).ShouldKill(action, PartyRole.CasterDps);

    [Test]
    public void NonTankTakingNearestBusterDies()
        => Trine(PartyRole.CasterDps).TeleportAt(20.1f, Vector2.Zero).ShouldKill(47823, PartyRole.CasterDps);

    [Test]
    public void NonTankTakingFurthestBusterDies()
        => Trine(PartyRole.CasterDps).FreezeAt(20.1f)
            .At(20.1f, p => p.Member(PartyRole.CasterDps)!.SetPosition(Vector3.Normalize(p.Member(PartyRole.OffTank)!.Position) * 19.8f))
            .ShouldKill(47823, PartyRole.CasterDps);

    [Test]
    public void TankAndPartyUseTheirGuideFirstWaveTrianglePriority()
    {
        for (var pattern = 0; pattern < UmadP2TrineState.PatternCount; pattern++)
        foreach (var right in new[] { false, true })
        {
            var state = new UmadP2TrineState(new Rng(0), new() { Pattern = pattern, CenterPointsRight = right });
            var formation = UmadP2TrineAi.FinalPositions(state);
            var tankTriangle = Enumerable.Range(0, 6).Select(i => (6 - i) % 6).First(i => state.WaveOf(i) == 0);
            var partyTriangle = Enumerable.Range(1, 6).Select(i => i % 6).First(i => state.WaveOf(i) == 0);
            Assert.That(Vector2.Dot(Vector2.Normalize(formation.St), Vector2.Normalize(state.Triangles[tankTriangle].Center)), Is.GreaterThan(0.866f), $"pattern={pattern}, ST");
            Assert.That(Vector2.Dot(Vector2.Normalize(formation.Party), Vector2.Normalize(state.Triangles[partyTriangle].Center)), Is.GreaterThan(0.866f), $"pattern={pattern}, party");
        }
    }

    [Test]
    public void PartyMemberStandingOnMainTankDiesToSplash()
        => Trine(PartyRole.CasterDps).FreezeAt(20.1f)
            .At(20.1f, p => p.Member(PartyRole.CasterDps)!.SetPosition(p.Member(PartyRole.MainTank)!.Position))
            .ShouldKill(47823, PartyRole.CasterDps);
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(42)]
    public void SeededPracticeClears(int seed)
    {
        var run = ScenarioRun.Execute(ScenarioType(), 0, seed);
        Assert.That(run.Passed, run.ToString);
    }
}



