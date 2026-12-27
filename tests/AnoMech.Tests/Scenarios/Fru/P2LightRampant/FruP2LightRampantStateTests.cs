using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Fru.P2LightRampant;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class FruP2LightRampantStateTests
{
    private static readonly IEnumerable<int> Seeds = Enumerable.Range(0, 100);

    [SetUp]
    public void PlaySolo()
    {
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        PerRole.ForceSeats = false;
    }

    [TearDown]
    public void LeaveSeats() => PerRole.ForceSeats = false;

    [Test]
    public void PickedHammerBaitsAlwaysBait()
    {
        var overrides = new FruP2LightRampantStateOverrides { HammerBaits = [MainTank, CasterDps] };
        foreach (var seed in Seeds)
        {
            var state = new FruP2LightRampantState(new Rng(seed), RegenHealer, overrides);
            Assert.That(state.HammerBaiters, Is.EquivalentTo(new[] { MainTank, CasterDps }), $"seed {seed}");
            Assert.That(Enum.GetValues<PartyRole>().Where(r => !state.BaitsHammer(r)), Has.Exactly(6).Items, $"seed {seed}");
        }
    }

    [Test]
    public void OnePickLeavesTheOtherBaitRolled()
    {
        var overrides = new FruP2LightRampantStateOverrides { HammerBaits = [ShieldHealer] };
        var partners = new HashSet<PartyRole>();
        foreach (var seed in Seeds)
        {
            var state = new FruP2LightRampantState(new Rng(seed), RegenHealer, overrides);
            Assert.That(state.HammerBaiters, Does.Contain(ShieldHealer), $"seed {seed}");
            partners.UnionWith(state.HammerBaiters.Where(r => r != ShieldHealer));
        }
        Assert.That(partners, Has.Count.GreaterThan(1));
    }

    [Test]
    public void PickedHammerBaitsWinOverTheSoloPlayersOwnDuty()
    {
        var overrides = new FruP2LightRampantStateOverrides { HammerBaits = [RegenHealer, MeleeDpsB] };
        overrides.Duty.Mine = LightRampantDuty.Tether;
        foreach (var seed in Seeds)
        {
            var state = new FruP2LightRampantState(new Rng(seed), RegenHealer, overrides);
            Assert.That(state.HammerBaiters, Is.EquivalentTo(new[] { RegenHealer, MeleeDpsB }), $"seed {seed}");
        }
    }

    [Test]
    public void SettingsSummaryNamesThePickedSeats()
        => Assert.That(ScenarioSettingsSummary.Describe(new FruP2LightRampantStateOverrides { HammerBaits = [MainTank, CasterDps] }),
            Does.Contain("Hammer baits: MT, R2"));

    [Test]
    public void PickedHammerBaitsReachPeers()
    {
        var host = new FruP2LightRampantStateOverrides { HammerBaits = [OffTank, PhysRangedDps] };
        var peer = new FruP2LightRampantStateOverrides();
        Assert.That(ScenarioSettingsSync.Apply(peer, ScenarioSettingsSync.Serialize(host)!), Is.True);
        Assert.That(peer.HammerBaits, Is.EqualTo(new[] { OffTank, PhysRangedDps }));
    }

    private static IEnumerable<TestCaseData> EveryStratWithPickedBaits()
    {
        var strats = new FruP2LightRampantScenario().AiStrats;
        PartyRole[][] pairs = [[MainTank, OffTank], [RegenHealer, ShieldHealer], [MeleeDpsA, CasterDps], [OffTank, PhysRangedDps]];
        for (var strat = 0; strat < strats.Count; strat++)
            foreach (var pair in pairs)
                yield return new TestCaseData(strat, pair).SetArgDisplayNames(strats[strat].Name, string.Join("+", pair));
    }

    [TestCaseSource(nameof(EveryStratWithPickedBaits))]
    public void EveryStratClearsWithPickedBaits(int strat, PartyRole[] baits)
    {
        foreach (var seed in new[] { 1, 2, 3 })
        {
            var options = new ScenarioRunOptions
            {
                Overrides = o => ((FruP2LightRampantStateOverrides)o).HammerBaits = baits,
            };
            var run = ScenarioRun.Execute(typeof(FruP2LightRampantScenario), strat, seed, options);
            Assert.That(run.Passed, Is.True, run.ToString);
        }
    }
}
