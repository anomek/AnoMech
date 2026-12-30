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

    [TestCase(70, 7427u)]
    [TestCase(80, 25831u)]
    [TestCase(90, 7427u)]
    [TestCase(100, 36992u)]
    public void CarbuncleActionsAreRefusedDuringDemiAndElementalLockout(int level, uint demi)
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);
        rotation.StartMain(level, demi);
        uint[] blocked = [25798, 25799, 25800, 3581, 7427, 25831, 36992, 25802, 25805, 25838,
            25803, 25806, 25839, 25804, 25807, 25840];
        foreach (var action in blocked)
            Assert.That(SummonerStateHandler.ActionReady(rotation, level, action), Is.False, $"Demi: {action}");
        rotation.Tick(15f);
        Assert.That(SummonerStateHandler.ActionReady(rotation, level, 25799), Is.True);
        rotation.SummonElement(SummonerElement.Fire, level);
        foreach (var action in blocked)
            Assert.That(SummonerStateHandler.ActionReady(rotation, level, action), Is.False, $"Primal: {action}");
        rotation.Tick(level >= 90 ? 6.5f : 3f);
        Assert.That(SummonerStateHandler.ActionReady(rotation, level, 25799), Is.True);
        Assert.That(SummonerStateHandler.ActionReady(rotation, level, 25803), Is.True);
        Assert.That(SummonerStateHandler.ActionReady(rotation, level, 25802), Is.False);
        Assert.That(SummonerStateHandler.ActionReady(rotation, level, rotation.MainButton(level)), Is.True);
    }

    [TestCase(70, 7427u, 25820u, 25821u, 3582u, 7429u)]
    [TestCase(80, 25831u, 16514u, 16515u, 25830u, 16516u)]
    [TestCase(90, 25831u, 16514u, 16515u, 25830u, 16516u)]
    [TestCase(100, 36992u, 36994u, 36995u, 36996u, 36998u)]
    public void DemiReplacementsAndEligibilityFollowActivePhase(int level, uint demi, uint single, uint area, uint flow, uint enkindle)
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);
        rotation.StartMain(level, demi);
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 3579), Is.EqualTo(single));
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 25826), Is.EqualTo(area));
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 25822), Is.EqualTo(flow));
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 7429) ?? 7429u, Is.EqualTo(enkindle));
        uint[] actions = [25820, 25821, 3582, 7429, 16514, 16515, 25830, 16516, 36994, 36995, 36996, 36998];
        foreach (var action in actions)
            Assert.That(SummonerStateHandler.ActionReady(rotation, level, action),
                Is.EqualTo(action == single || action == area || action == flow || action == enkindle), $"Action {action}");
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 25883), Is.Null);
        rotation.Tick(15f);
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 3579), Is.Null);
        Assert.That(SummonerStateHandler.DemiReplacement(rotation, level, 25822), Is.Null);
        foreach (var action in actions)
            Assert.That(SummonerStateHandler.ActionReady(rotation, level, action), Is.False);
    }

    [TestCase(70, 7427u)]
    [TestCase(80, 25831u)]
    [TestCase(90, 7427u)]
    [TestCase(100, 36992u)]
    public void ElementHighlightsAreSuppressedOnlyWhileUnavailable(int level, uint demi)
    {
        var rotation = new SummonerRotation();
        rotation.Reset(carbuncleSummoned: true);
        rotation.StartMain(level, demi);
        uint[] summons = [25802, 25805, 25838, 25803, 25806, 25839, 25804, 25807, 25840];
        foreach (var action in summons)
            Assert.That(SummonerStateHandler.ElementHighlight(rotation, action), Is.False);
        rotation.Tick(15f);
        foreach (var action in summons)
            Assert.That(SummonerStateHandler.ElementHighlight(rotation, action), Is.Null);
        rotation.SummonElement(SummonerElement.Fire, level);
        foreach (var action in summons)
            Assert.That(SummonerStateHandler.ElementHighlight(rotation, action), Is.False);
        rotation.Tick(level >= 90 ? 6.5f : 3f);
        Assert.That(SummonerStateHandler.ElementHighlight(rotation, 25803), Is.Null);
        Assert.That(SummonerStateHandler.ElementHighlight(rotation, 25802), Is.False);
        Assert.That(SummonerStateHandler.ElementHighlight(rotation, 25799), Is.Null);
    }
}
