using AnoMech.Core.UserActions;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.UserActions.Jobs;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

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

    [Test]
    public void ClemencyConsumesRequiescatButNotDivineMight()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var player = new SimPlayer(world.Coordinates, world.Obstacles);
        player.AddStatus(1368, 30f, 4);
        player.AddStatus(2673, 30f);
        JobActions.ClearStatuses(player, 3541);
        Assert.That(player.FindStatus(1368)?.StatusParam, Is.EqualTo(3));
        Assert.That(player.HasStatus(2673), Is.True);
    }

    [Test]
    public void BloodbathGrantsTwentySecondStatus()
    {
        var fake = FakeGame.Install();
        fake.UserActions.Enable();
        using var world = new SimWorld(new EventScheduler());
        var player = new SimPlayer(world.Coordinates, world.Obstacles);
        JobActions.ApplyEffects(player, 7542, 0, new System.Random(1));
        Assert.That(player.FindStatus(84)?.RemainingTime, Is.EqualTo(20f));
    }

    [TestCase(70, false, 7415u, new string[] { "7416" })]
    [TestCase(80, true, 16502u, new string[] { "16503" })]
    [TestCase(90, true, 16502u, new string[] { "16503", "25787" })]
    [TestCase(100, true, 16502u, new string[] { "16503", "25787" })]
    public void SummonFinishesOnceWithLevelAppropriateActions(int level, bool queen, uint overdrive, string[] expected)
    {
        var fake = FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var actor = world.SpawnEnemy(new EnemySpawnConfig(8722u, IsHostile: false, Targetable: false))!;
        var target = world.SpawnEnemy(new EnemySpawnConfig(8722u, Targetable: true))!;
        var summon = new MachinistSummon(actor, queen, (byte)level);
        Assert.That(MachinistStateHandler.OverdriveAt(level), Is.EqualTo(overdrive));
        Assert.That(summon.CanOrder, Is.True);
        summon.RequestFinisher();
        Assert.That(summon.CanOrder, Is.False);
        var selected = (ulong)target.GameObjectId;
        Assert.That(summon.Tick(world, 0f, selected), Is.True);
        summon.RequestFinisher(); // Repeated expiry ticks must not restart the finisher.
        if (level >= 86) Assert.That(summon.Tick(world, 2.1f, null), Is.True);
        Assert.That(summon.Tick(world, 1.6f, null), Is.False);
        var actions = System.Linq.Enumerable.Where(fake.Timeline.Rows, row => row["kind"] == "ability");
        Assert.That(System.Linq.Enumerable.Select(actions, row => row["id"]), Is.EqualTo(expected));
    }
}
