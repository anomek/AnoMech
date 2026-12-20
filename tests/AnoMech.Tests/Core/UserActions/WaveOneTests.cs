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
}
