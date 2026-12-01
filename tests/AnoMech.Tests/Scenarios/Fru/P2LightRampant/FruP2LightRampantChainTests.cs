using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

// Light Rampant links its six unmarked players from where they stand as the chains go on: from the
// one nearest a hammer target, each to the nearest one not yet linked, the last back to the first.
public class FruP2LightRampantChainTests
{
    private const float ChainsGoOnAt = 8.75f;
    private const float ReadChainsAt = ChainsGoOnAt + 0.15f;

    private static readonly int Conga = StratIndex<FruP2LightRampantAi>();
    private static readonly int Jp = StratIndex<FruP2LightRampantJpAi>();

    // The NA conga with MT and R marked, RH two yalms east of its spot and OT a little in. Beside MT
    // the loop starts at SH, runs to RH and then across to OT, which leaves C and SH chained on
    // neighbouring towers; beside R it starts at C and keeps to the conga.
    private static readonly Dictionary<PartyRole, Vector2> CrossedConga = new()
    {
        [MainTank] = new(1.16f, -6.97f),
        [OffTank] = new(5.00f, -5.75f),
        [RegenHealer] = new(-4.65f, -4.68f),
        [ShieldHealer] = new(-1.93f, -6.97f),
        [PhysRangedDps] = new(-7.76f, 1.88f),
        [CasterDps] = new(-3.21f, 7.16f),
        [MeleeDpsA] = new(2.30f, 7.77f),
        [MeleeDpsB] = new(5.25f, 5.36f),
    };

    [TestCase(MainTank, new[] { ShieldHealer, RegenHealer, OffTank, MeleeDpsB, MeleeDpsA, CasterDps })]
    [TestCase(PhysRangedDps, new[] { CasterDps, MeleeDpsA, MeleeDpsB, OffTank, ShieldHealer, RegenHealer })]
    public void ChainsLinkEachToTheNearestNotYetLinked(PartyRole startsBeside, PartyRole[] loop)
    {
        var chains = Chains(Conga, [MainTank, PhysRangedDps], startsBeside, run => run with
        {
            Takeovers = CrossedConga.Select(spot => new Takeover(8.5f, spot.Value, Bot: spot.Key)).ToList(),
        });
        Assert.That(chains, Is.EquivalentTo(Loop(loop)));
    }

    [Test]
    public void ALoopCrossingTheCongaSnapsOnTheTowers()
    {
        var run = Negative<FruP2LightRampantScenario>(RegenHealer, Conga)
            .Overrides<FruP2LightRampantStateOverrides>(o => Mark(o, [MainTank, PhysRangedDps], MainTank));
        foreach (var (role, spot) in CrossedConga)
            run = run.MoveBotAt(8.5f, role, spot);
        run.ShouldKill(ActionId.RefulgentFate, PerRole.All);
    }

    private static IEnumerable<TestCaseData> Swaps()
    {
        foreach (var (strat, name) in new[] { (Conga, "NA"), (Jp, "JP") })
        foreach (var hammers in new PartyRole[][] { [PhysRangedDps, RegenHealer], [MainTank, CasterDps], [OffTank, MeleeDpsA], [ShieldHealer, MeleeDpsB] })
        {
            var unmarked = PerRole.All.Except(hammers).ToArray();
            foreach (var (a, b) in new[] { (unmarked[0], unmarked[3]), (unmarked[1], unmarked[5]) })
                yield return new TestCaseData(strat, hammers, a, b).SetName($"{name}, {hammers[0]} and {hammers[1]} marked, {a} and {b} swap");
        }
    }

    [TestCaseSource(nameof(Swaps))]
    public void ChainsBelongToThePlacesNotTheRoles(int strat, PartyRole[] hammers, PartyRole a, PartyRole b)
    {
        var where = Chains(strat, hammers, hammers[0]);
        var swapped = Chains(strat, hammers, hammers[0], run => run with { Probe = Swap(a, b, at: 8.6f) });
        Assert.That(swapped, Is.EquivalentTo(Relabel(where, a, b)));
    }

    [Test]
    public void ChainsTakeThePlacesHeldAsTheyGoOn()
    {
        PartyRole[] hammers = [PhysRangedDps, RegenHealer];
        var onTheirSpots = Chains(Conga, hammers, RegenHealer);
        var swappedJustBefore = Chains(Conga, hammers, RegenHealer, run => run with { Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.7f) });
        var swappedBackInTime = Chains(Conga, hammers, RegenHealer, run => run with
        {
            Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.3f) + Swap(ShieldHealer, MeleeDpsA, at: 8.6f),
        });
        var swappedJustAfter = Chains(Conga, hammers, RegenHealer, run => run with { Probe = Swap(ShieldHealer, MeleeDpsA, at: 8.8f) });
        Assert.Multiple(() =>
        {
            Assert.That(swappedJustBefore, Is.EquivalentTo(Relabel(onTheirSpots, ShieldHealer, MeleeDpsA)), "swapped at 8.7");
            Assert.That(swappedBackInTime, Is.EquivalentTo(onTheirSpots), "swapped at 8.3, back at 8.6");
            Assert.That(swappedJustAfter, Is.EquivalentTo(onTheirSpots), "swapped at 8.8");
        });
    }

    private static int StratIndex<T>() => new FruP2LightRampantScenario().AiStrats
        .Select((ai, index) => (ai, index)).Single(s => s.ai is T).index;

    private static void Mark(FruP2LightRampantStateOverrides o, PartyRole[] hammers, PartyRole startsBeside)
    {
        foreach (var role in PerRole.All)
            o.Duty[role] = hammers.Contains(role) ? LightRampantDuty.Bait : LightRampantDuty.Tether;
        o.ChainStartsBeside = startsBeside;
    }

    private static Action<ScenarioProbe> Swap(PartyRole a, PartyRole b, float at) => p =>
    {
        if (!p.Crossed(at) || p.Member(a) is not { } first || p.Member(b) is not { } second) return;
        var (spotA, spotB) = (first.Position, second.Position);
        first.StopMoving();
        second.StopMoving();
        first.SetPosition(spotB);
        second.SetPosition(spotA);
    };

    // The chains on the field just after they go on, each as the two players it joins.
    private static List<(PartyRole, PartyRole)> Chains(int strat, PartyRole[] hammers, PartyRole startsBeside,
        Func<ScenarioRunOptions, ScenarioRunOptions>? tweak = null)
    {
        List<(PartyRole, PartyRole)>? chains = null;
        var options = new ScenarioRunOptions
        {
            PlayerRole = PerRole.All.Except(hammers).Last(),
            StopAt = ReadChainsAt + 0.05f,
            WriteArtifactsOnFailure = false,
            Overrides = o => Mark((FruP2LightRampantStateOverrides)o, hammers, startsBeside),
        };
        options = tweak?.Invoke(options) ?? options;
        var probe = options.Probe;
        options = options with
        {
            Probe = p =>
            {
                probe?.Invoke(p);
                if (p.Crossed(ReadChainsAt))
                    chains = p.World.Children.OfType<SimTether>()
                        .Where(t => t.IsActive && t.TetherId == TetherId.ChainsOfEverlastingLight)
                        .Select(t => Link(((ISimPartyMember)t.A!).Role, ((ISimPartyMember)t.B!).Role))
                        .ToList();
            },
        };
        var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, 1, options);
        Assert.That(run.Passed, Is.True, run.ToString);
        Assert.That(chains, Is.Not.Null, "no chains read");
        return chains!;
    }

    private static (PartyRole, PartyRole) Link(PartyRole a, PartyRole b) => a < b ? (a, b) : (b, a);

    private static List<(PartyRole, PartyRole)> Loop(PartyRole[] order)
        => order.Select((role, i) => Link(role, order[(i + 1) % order.Length])).ToList();

    private static List<(PartyRole, PartyRole)> Relabel(IEnumerable<(PartyRole, PartyRole)> links, PartyRole a, PartyRole b)
    {
        PartyRole Swapped(PartyRole r) => r == a ? b : r == b ? a : r;
        return links.Select(l => Link(Swapped(l.Item1), Swapped(l.Item2))).ToList();
    }
}
