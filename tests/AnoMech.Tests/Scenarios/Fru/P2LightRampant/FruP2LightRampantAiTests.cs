using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Tests;

// The NA bots run from the middle straight to their conga spots, and never set foot in the
// Usurper's hitbox on the way or while they wait for the chains.
public class FruP2LightRampantAiTests
{
    private const float ChainsLandAt = 8.75f;
    private const float Settled = 0.5f;
    private const float StandingStill = 0.01f;
    private const float Teleport = 0.5f;

    private static readonly int Conga = new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index))
        .Single(s => s.ai is FruP2LightRampantAi)
        .index;

    [Test]
    public void EveryBotsFirstStopIsItsSpot([Range(1, 8)] int seed)
    {
        var frames = RunUntilTheChains(seed);
        Assert.Multiple(() =>
        {
            foreach (var role in frames[^1].Bots.Keys)
            {
                var spot = frames[^1].Bots[role];
                var stop = FirstStopAfterMoving(frames, role);
                Assert.That(stop, Is.Not.Null, $"{role} never moves");
                Assert.That(Vector2.Distance(stop!.Value.At, spot), Is.LessThan(Settled),
                    $"{role} first stops at {stop.Value.At} ({stop.Value.Time:F2}s), its spot is {spot}");
            }
        });
    }

    [Test]
    public void NoBotSetsFootInTheUsurpersHitboxBeforeTheChains([Range(1, 8)] int seed)
    {
        var inside = RunUntilTheChains(seed)
            .Where(f => f.Boss is not null)
            .SelectMany(f => f.Bots
                .Where(m => Vector2.Distance(m.Value, f.Boss!.Value) < f.BossHitbox)
                .Select(m => $"{m.Key} {Vector2.Distance(m.Value, f.Boss!.Value):F2}y from the boss at {f.Time:F2}s"))
            .ToList();
        Assert.That(inside, Is.Empty);
    }

    private sealed record Frame(float Time, Dictionary<PartyRole, Vector2> Bots, Vector2? Boss, float BossHitbox);

    // Where a bot first stands still once it has started moving; a one-frame jump is a teleport, not a move.
    private static (float Time, Vector2 At)? FirstStopAfterMoving(List<Frame> frames, PartyRole role)
    {
        var moving = false;
        for (var i = 1; i < frames.Count; i++)
        {
            var step = Vector2.Distance(frames[i].Bots[role], frames[i - 1].Bots[role]);
            if (step >= Teleport) moving = false;
            else if (step >= StandingStill) moving = true;
            else if (moving) return (frames[i].Time, frames[i].Bots[role]);
        }
        return null;
    }

    // The player's own seat starts at the duty entrance, not among the bots; each seed seats the
    // player in a different role so every role is checked as a bot.
    private static List<Frame> RunUntilTheChains(int seed)
    {
        var player = PerRole.All[seed % PerRole.All.Length];
        var frames = new List<Frame>();
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), Conga, seed, new ScenarioRunOptions
        {
            PlayerRole = player,
            StopAt = ChainsLandAt,
            Probe = p =>
            {
                if (p.Time >= ChainsLandAt) return;
                var boss = p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.BNpcBaseId == BNpcBaseId.UsurperP2);
                frames.Add(new Frame(p.Time, PerRole.All.Where(r => r != player).ToDictionary(r => r, r => Flat(p.Member(r)!.Position)),
                    boss is null ? null : Flat(boss.Position), boss?.HitboxRadius ?? 0f));
            },
        });
        Assert.That(run.Passed, Is.True, run.ToString);
        return frames;
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);
}
