using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;

namespace AnoMech.Tests;

public class ScholarStateHandlerTests
{
    [TestCase(185u, false, true)]
    [TestCase(186u, false, true)]
    [TestCase(37013u, false, true)]
    [TestCase(185u, true, false)]
    [TestCase(37013u, true, false)]
    [TestCase(37015u, true, false)]
    [TestCase(37016u, true, false)]
    [TestCase(3583u, true, true)]
    [TestCase(7434u, true, true)]
    public void RecitationRespectsSeraphism(uint action, bool seraphism, bool expected)
        => Assert.That(ScholarStateHandler.RecitationApplies(action, seraphism), Is.EqualTo(expected));

    [TestCase(true, true, 20, 30)]
    [TestCase(false, true, 20, 20)]
    [TestCase(true, false, 20, 20)]
    [TestCase(true, true, 100, 100)]
    public void FairyGaugeRequiresPaidFlowWithPet(bool pet, bool spent, int start, int expected)
        => Assert.That(ScholarStateHandler.ResolveFairyGain(start, pet, spent), Is.EqualTo(expected));

    [Test]
    public void DeploymentCopiesPotencyAndTimerButNotCatalyze()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var origin = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var target = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var owner = origin.GameObjectId;
        origin.AddStatus(297, 17.5f, 810, owner);
        origin.AddStatus(1918, 30f, 810, owner);
        ScholarStateHandler.DeployGalvanize(owner, origin, [origin, target]);
        Assert.That(target.FindStatus(297, owner)?.RemainingTime, Is.EqualTo(17.5f));
        Assert.That(target.FindStatus(297, owner)?.StatusParam, Is.EqualTo(810));
        Assert.That(target.FindStatus(1918, owner), Is.Null);
        Assert.That(Mitigation.ShieldFraction(target.ActiveStatuses), Is.EqualTo(810 * Mitigation.ShieldHpPerPotency).Within(1e-6f));
        Mitigation.SpendShields(target);
        Assert.That(target.FindStatus(297, owner), Is.Null);
    }

    [Test]
    public void ShieldNeverReplacesStrongerOwnedOrForeignShield()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var origin = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var target = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var original = target.AddStatus(297, 30f, 810, origin.GameObjectId);
        HealerShield.Apply(target, origin.GameObjectId, 297, 320);
        HealerShield.Apply(target, target.GameObjectId, 297, 900);
        Assert.That(target.FindStatus(297, origin.GameObjectId), Is.SameAs(original));
        Assert.That(target.FindStatus(297, target.GameObjectId), Is.Null);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SoilRegenIsLevelGatedAndMitigationRefreshes(bool regen)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var target = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var source = target.GameObjectId;
        ScholarStateHandler.ApplySoilPulse(target, source, 15f, regen);
        var status = target.FindStatus(299, source)!;
        Assert.That(status.RemainingTime, Is.EqualTo(5f));
        Assert.That(target.FindStatus(1944, source) != null, Is.EqualTo(regen));
        status.Tick(3f);
        ScholarStateHandler.ApplySoilPulse(target, source, 12f, regen);
        Assert.That(target.FindStatus(299, source), Is.SameAs(status));
        Assert.That(status.RemainingTime, Is.EqualTo(5f));
    }

    [TestCase(70)]
    [TestCase(80)]
    [TestCase(90)]
    [TestCase(100)]
    public void FaeriePresetDefaultsToSummoned(int level)
    {
        var rule = CombatStartingRules.ForJob(JobId.Scholar)!.Resources.Single(r => r.Key == StartingResource.FaerieSummoned);
        Assert.That(rule.Level, Is.LessThanOrEqualTo(level));
        Assert.That(rule.Default, Is.EqualTo(1));
    }
}