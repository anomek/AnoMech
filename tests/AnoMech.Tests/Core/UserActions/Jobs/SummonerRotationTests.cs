using AnoMech.Core.UserActions.Jobs;
using AnoMech.Core.UserActions;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

public class SummonerRotationTests
{
    [TestCase(72)]
    [TestCase(73)]
    [TestCase(74)]
    public void ElementalMpCostsAreSummonerSpecific(int costType)
    {
        Assert.That(ManaHandler.BaseMpCost(costType, 3, JobId.Summoner), Is.EqualTo(300));
        Assert.That(ManaHandler.BaseMpCost(costType, 3, JobId.BlackMage), Is.Zero);
    }

    [TestCase(70, 1)]
    [TestCase(80, 1)]
    [TestCase(90, 2)]
    [TestCase(100, 2)]
    public void CarbuncleDefaultAndAegisChargesFollowLevel(int level, int charges)
    {
        var rules = CombatStartingRules.ForJob(JobId.Summoner)!;
        Assert.That(rules.Resources.Single(rule => rule.Key == StartingResource.SmnCarbuncle).Default, Is.EqualTo(1));
        Assert.That(rules.Recasts.Single(rule => rule.Action == 25799).ChargesAt(level), Is.EqualTo(charges));
    }

    [Test]
    public void EmptyAttunementNeverUnderflows()
    {
        var rotation = new SummonerRotation();
        rotation.Reset(true);
        rotation.SpendAttunement();
        Assert.That(rotation.Stacks, Is.Zero);
    }
    [Test]
    public void PresetCanContinueTheSecondSolarWindowIntoPhoenix()
    {
        var rotation = new SummonerRotation();
        rotation.Seed(new SummonerStartingState
        {
            Opening = SummonerOpening.SecondSolarBahamut, TranceSeconds = 7,
            Element = SummonerElement.Wind, AttunementStacks = 4, AttunementSeconds = 20,
        }, level: 100, aetherflow: 2);

        Assert.That(rotation.ActiveDemi, Is.EqualTo(SummonerDemi.SecondSolar));
        Assert.That(rotation.MainRemaining, Is.EqualTo(7f));
        Assert.That(rotation.MainButton(100), Is.EqualTo(25831u));
        Assert.That(rotation.Aetherflow, Is.EqualTo(2));
        Assert.That(rotation.HasGem(SummonerElement.Wind), Is.True);
        Assert.That(rotation.Element, Is.Null);
        Assert.That(rotation.CarbuncleAvailable, Is.False);
        rotation.Tick(7f);
        Assert.That(rotation.CarbuncleAvailable, Is.True);
    }

    [Test]
    public void ElementalPresetSeedsOnlyTheRemainingArcanumAndAttunement()
    {
        var rotation = new SummonerRotation();
        rotation.Seed(new SummonerStartingState
        {
            Opening = SummonerOpening.Phoenix, RubyArcanum = true, TopazArcanum = true,
            Element = SummonerElement.Earth, AttunementStacks = 3, AttunementSeconds = 12,
        }, level: 90, aetherflow: 1);

        Assert.That(rotation.ActiveDemi, Is.Null);
        Assert.That(rotation.MainButton(90), Is.EqualTo(25831u));
        Assert.That(rotation.CarbuncleAvailable, Is.True);
        Assert.That(rotation.HasGem(SummonerElement.Fire), Is.True);
        Assert.That(rotation.HasGem(SummonerElement.Earth), Is.False);
        Assert.That(rotation.Stacks, Is.EqualTo(3));
        Assert.That(rotation.AttunementRemaining, Is.EqualTo(12f));
        rotation.SpendAttunement();
        Assert.That(rotation.Stacks, Is.EqualTo(2));
    }

    [Test]
    public void PresetDropsLockedStateWhenLevelSynced()
    {
        var rotation = new SummonerRotation();
        rotation.Seed(new SummonerStartingState
        {
            Opening = SummonerOpening.Phoenix, CarbuncleSummoned = false, EmeraldArcanum = true,
            Element = SummonerElement.Wind, AttunementStacks = 4, AttunementSeconds = 30,
        }, level: 8, aetherflow: 2);

        Assert.That(rotation.MainButton(8), Is.EqualTo(25800u));
        Assert.That(rotation.Aetherflow, Is.EqualTo(0));
        Assert.That(rotation.HasGem(SummonerElement.Wind), Is.False);
        Assert.That(rotation.Element, Is.Null);
        Assert.That(rotation.CarbuncleAvailable, Is.False);
    }

    [Test]
    public void Level100DemiCycleRetainsItsPlaceAfterTranceEnds()
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);

        foreach (var (action, demi, phase) in new[]
        {
            (36992u, SummonerDemi.Solar, 8), (7427u, SummonerDemi.Bahamut, 4),
            (36992u, SummonerDemi.SecondSolar, 8), (25831u, SummonerDemi.Phoenix, 6),
        })
        {
            Assert.That(rotation.MainButton(100), Is.EqualTo(action));
            rotation.StartMain(100, action);
            Assert.That(rotation.ActiveDemi, Is.EqualTo(demi));
            Assert.That(rotation.DemiHudPhase, Is.EqualTo(phase));
            Assert.That(rotation.CarbuncleAvailable, Is.False);
            rotation.Tick(15f);
            Assert.That(rotation.ActiveDemi, Is.Null);
            Assert.That(rotation.DemiHudPhase, Is.EqualTo(0));
            Assert.That(rotation.CarbuncleAvailable, Is.True);
        }

        Assert.That(rotation.MainButton(100), Is.EqualTo(36992u));
        Assert.That(rotation.HasGem(SummonerElement.Fire), Is.True);
        Assert.That(rotation.HasGem(SummonerElement.Earth), Is.True);
        Assert.That(rotation.HasGem(SummonerElement.Wind), Is.True);
    }

    [TestCase(6, false, false)]
    [TestCase(15, true, false)]
    [TestCase(22, true, true)]
    public void AetherchargeGrantsOnlyUnlockedGems(int level, bool earth, bool wind)
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);
        Assert.That(rotation.MainButton(level), Is.EqualTo(25800u));
        rotation.StartMain(level, 25800);
        Assert.That(rotation.HasGem(SummonerElement.Fire), Is.True);
        Assert.That(rotation.HasGem(SummonerElement.Earth), Is.EqualTo(earth));
        Assert.That(rotation.HasGem(SummonerElement.Wind), Is.EqualTo(wind));
        Assert.That(rotation.CarbuncleAvailable, Is.True);
    }

    [TestCase(90)]
    [TestCase(100)]
    public void CarbuncleReturnsWhileTitanAttunementIsStillActive(int level)
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);
        rotation.StartMain(level, rotation.MainButton(level));
        Assert.That(rotation.HasGem(SummonerElement.Earth), Is.True);
        Assert.That(rotation.CanSummonElement(SummonerElement.Earth), Is.False);
        rotation.Tick(15f);
        Assert.That(rotation.CanSummonElement(SummonerElement.Earth), Is.True);
        rotation.Aetherflow = 2;
        rotation.SummonElement(SummonerElement.Earth, level);

        Assert.That(rotation.HasGem(SummonerElement.Earth), Is.False);
        Assert.That(rotation.HasGem(SummonerElement.Fire), Is.True);
        rotation.Tick(2.5f);
        rotation.SpendAttunement();
        rotation.Tick(2.5f);
        rotation.SpendAttunement();
        Assert.That(rotation.CarbuncleAvailable, Is.False);
        Assert.That(rotation.CanSummonElement(SummonerElement.Fire), Is.False);
        rotation.Tick(1.5f);
        Assert.That(rotation.CarbuncleAvailable, Is.True);
        Assert.That(rotation.CanSummonElement(SummonerElement.Fire), Is.True);
        Assert.That(rotation.CanSummonElement(SummonerElement.Wind), Is.True);
        Assert.That(rotation.CanSummonElement(SummonerElement.Earth), Is.False);
        Assert.That(rotation.Stacks, Is.EqualTo(2));
        Assert.That(rotation.GaugeFlags(level) & AetherFlags.Aetherflow, Is.EqualTo(AetherFlags.Aetherflow2));
        rotation.Aetherflow--;
        Assert.That(rotation.GaugeFlags(level) & AetherFlags.Aetherflow, Is.EqualTo(AetherFlags.Aetherflow1));
        rotation.Aetherflow--;
        Assert.That(rotation.GaugeFlags(level) & AetherFlags.Aetherflow, Is.EqualTo(AetherFlags.None));
        rotation.Tick(23.5f);
        Assert.That(rotation.Element, Is.Null);
    }

    [Test]
    public void DemiCountdownKeepsTheActiveTranceUntilCarbuncleReturns()
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: false);
        rotation.CarbuncleSummoned = true;
        Assert.That(rotation.CarbuncleAvailable, Is.True);

        rotation.StartMain(100, 36992);
        rotation.Tick(4f);
        Assert.Multiple(() =>
        {
            Assert.That(rotation.MainRemaining, Is.EqualTo(11f));
            Assert.That(rotation.GaugeFlags(100) & AetherFlags.SolarBahamutSecondPrimed,
                Is.EqualTo(AetherFlags.SolarBahamutFirstPrimed));
            Assert.That(rotation.CarbuncleAvailable, Is.False);
        });

        rotation.Tick(11f);
        Assert.That(rotation.MainRemaining, Is.Zero);
        Assert.That(rotation.CarbuncleAvailable, Is.True);
        Assert.That(rotation.GaugeFlags(100) & AetherFlags.SolarBahamutSecondPrimed, Is.EqualTo(AetherFlags.None));
    }

    [Test]
    public void LevelSyncSelectsTheAppropriateDemiCycle()
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: false);
        Assert.That(rotation.CarbuncleAvailable, Is.False);
        Assert.That(rotation.MainButton(69), Is.EqualTo(3581u));
        rotation.StartMain(70, 7427);
        rotation.Tick(15f);
        Assert.That(rotation.MainButton(70), Is.EqualTo(7427u));

        rotation.StartMain(80, 7427);
        rotation.Tick(15f);
        Assert.That(rotation.MainButton(80), Is.EqualTo(25831u));
        rotation.StartMain(80, 25831);
        rotation.Tick(15f);
        Assert.That(rotation.MainButton(80), Is.EqualTo(7427u));
    }
}
