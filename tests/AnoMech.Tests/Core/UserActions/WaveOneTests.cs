using AnoMech.Core.UserActions;
using AnoMech.Core.Native.Implementations;

namespace AnoMech.Tests;

public class WaveOneTests
{
    [TestCase(15, 0.15f)]
    [TestCase(17, 0.17f)]
    [TestCase(19, 0.19f)]
    [TestCase(21, 0.21f)]
    public void ShakeItOffUsesActualStatusParam(int param, float expected)
        => Assert.That(Mitigation.ForStatus(1457, (ushort)param).ShieldHp, Is.EqualTo(expected));

    [TestCase(0, 0.10f)]
    [TestCase(20, 0.20f)]
    public void InterventionUsesActualStatusParam(int param, float expected)
        => Assert.That(Mitigation.ForStatus(1174, (ushort)param).Damage, Is.EqualTo(expected));

    [TestCase(70, 2)]
    [TestCase(80, 3)]
    [TestCase(90, 3)]
    [TestCase(100, 3)]
    public void ChargeNormalizationFollowsTrait(int level, int max)
    {
        var rule = new StartingCooldownRule(2874, "Gauss Round", 15, 30, 2, Trait: 74, TraitCharges: 3);
        Assert.That(rule.Normalize(new(5, 20), level), Is.EqualTo(new StartingCharges(max, 0)));
        Assert.That(rule.Normalize(new(0, 99), level), Is.EqualTo(new StartingCharges(0, 30)));
    }

    [Test]
    public void PresetCopyDoesNotChangeSavedResources()
    {
        var saved = new CombatStartingState { Resources = { [StartingResource.Beast] = 50 } };
        var draft = saved.Copy();
        draft.Resources[StartingResource.Beast] = 90;
        Assert.That(saved.Resources[StartingResource.Beast], Is.EqualTo(50));
    }

    [TestCase(0, 30, 0f)]
    [TestCase(1, 5, 55f)]
    public void RecastSeedRetainsPartialProgress(int charges, int next, float elapsed)
    {
        var seed = new RecastSeed(52, 2, charges, 30, next);
        Assert.That(seed.IsActive, Is.True);
        Assert.That(seed.Total, Is.EqualTo(60f));
        Assert.That(seed.Elapsed, Is.EqualTo(elapsed));
    }

    [TestCase(100, 70, 70)]
    [TestCase(100, 80, 80)]
    [TestCase(100, 90, 90)]
    [TestCase(90, 100, 90)]
    [TestCase(100, 0, 100)]
    public void PresetLevelMatchesNativeSync(int actual, int sync, int expected)
        => Assert.That(CombatStartingRules.ScenarioLevel(actual, sync), Is.EqualTo(expected));

    [TestCase(70, false)]
    [TestCase(80, false)]
    [TestCase(83, false)]
    [TestCase(84, true)]
    [TestCase(90, true)]
    [TestCase(100, true)]
    public void EquilibriumPresetFollowsEnhancedTrait(int level, bool available)
    {
        var rule = System.Linq.Enumerable.Single(CombatStartingRules.ForJob(JobId.Warrior)!.Statuses, rule => rule.Id == 2681);
        Assert.That(level >= rule.Level, Is.EqualTo(available));
        Assert.That(rule.Duration, Is.EqualTo(15));
    }

    [TestCase(70, "Vengeance", "Rook Autoturret", 10)]
    [TestCase(80, "Vengeance", "Automaton Queen", 12)]
    [TestCase(90, "Vengeance", "Automaton Queen", 12)]
    [TestCase(100, "Damnation", "Automaton Queen", 12)]
    public void PresetLabelsAndSummonCapFollowSync(int level, string war, string mch, int seconds)
    {
        var vengeance = System.Linq.Enumerable.Single(CombatStartingRules.ForJob(JobId.Warrior)!.Recasts, rule => rule.Action == 44);
        var rook = System.Linq.Enumerable.Single(CombatStartingRules.ForJob(JobId.Machinist)!.Recasts, rule => rule.Action == 2864);
        var timer = System.Linq.Enumerable.Single(CombatStartingRules.ForJob(JobId.Machinist)!.Resources,
            rule => rule.Key == StartingResource.MachinistSummonSeconds);
        Assert.That(vengeance.NameAt(level), Is.EqualTo(war));
        Assert.That(rook.NameAt(level), Is.EqualTo(mch));
        Assert.That(timer.MaxAt(level, 10000), Is.EqualTo(seconds));
    }
}
