using System.Numerics;
using AnoMech.Core.Game.Party;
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

    [Test]
    public void SoilReentryRefreshesImmediatelyAndExitRegenWaitsForPulse()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var member = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var source = world.SpawnEnemy(new EnemySpawnConfig(8722u))!.GameObjectId;
        var foreign = member.GameObjectId;
        var handler = new ScholarStateHandler();
        handler.UpdateSoilMembers([member], source, true, true, 15f);
        member.AddStatus(1944, 15f, sourceObject: foreign);
        var mitigation = member.FindStatus(299, source)!;
        mitigation.Tick(1f);
        handler.UpdateSoilMembers([], source, false, true, 14f);
        Assert.That(member.FindStatus(1944, source), Is.Not.Null);
        handler.UpdateSoilMembers([member], source, false, true, 14f);
        Assert.That(mitigation.RemainingTime, Is.EqualTo(5f));
        handler.UpdateSoilMembers([], source, false, true, 13f);
        Assert.That(member.FindStatus(1944, source), Is.Not.Null);
        handler.UpdateSoilMembers([], source, true, true, 12f);
        Assert.That(member.FindStatus(1944, source), Is.Null);
        Assert.That(member.FindStatus(1944, foreign), Is.Not.Null);
        Assert.That(member.FindStatus(299, source), Is.SameAs(mitigation));
        handler.UpdateSoilMembers([member], source, true, true, 9f);
        Assert.That(member.FindStatus(1944, source), Is.Not.Null);
    }

    [TestCase(803u, 20)]
    [TestCase(16550u, 20)]
    [TestCase(805u, 30)]
    [TestCase(16551u, 30)]
    [TestCase(16544u, 20)]
    [TestCase(16547u, 30)]
    public void FairyAreaUsesPetActionSheet(uint action, int range)
    {
        FakeGame.Install();
        Assert.That(ScholarPet.AreaRange(action), Is.EqualTo(range));
    }

    [Test]
    public void SeraphAndReturningEosKeepPlacedFairyPositionAndRange()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        world.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        var player = world.Party.Player!;
        var pet = new ScholarPet();
        Assert.That(pet.Spawn(world, player, false), Is.True);
        var position = player.Position + new Vector3(25, 0, 0);
        pet.Place(position);
        var eos = world.Children.OfType<SimEnemy>().Single(a => a.IsActive);
        eos.SetPosition(position);
        Assert.That(pet.ExecuteArea(world, 803u), Is.Empty);
        Assert.That(pet.ExecuteArea(world, 805u), Does.Contain(player));
        Assert.That(pet.Spawn(world, player, true, replacePet: true), Is.True);
        Assert.That(pet.Position(player), Is.EqualTo(position));
        Assert.That(pet.ExecuteArea(world, 16550u), Is.Empty);
        Assert.That(pet.ExecuteArea(world, 16547u), Does.Contain(player));
        Assert.That(pet.Spawn(world, player, false, replacePet: true), Is.True);
        Assert.That(pet.Position(player), Is.EqualTo(position));
        pet.Clear();
    }

    [Test]
    public void UnionReplyTargetsRecipientWithoutMovingFairyToRecipient()
    {
        var game = FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        world.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        var player = world.Party.Player!;
        var pet = new ScholarPet();
        Assert.That(pet.Spawn(world, player, false), Is.True);
        var actor = world.Children.OfType<SimEnemy>().Single(a => a.IsActive);
        var target = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        target.SetPosition(player.Position + new Vector3(20, 0, 0));
        var origin = actor.Position;
        pet.SetUnion(target);
        pet.Command(7438u, target);
        pet.Tick(player, target);
        actor.Tick(3f);
        Assert.That(actor.Position, Is.EqualTo(origin));
        Assert.That(actor.FindStatus(1222)?.ShownSource, Is.EqualTo(target.GameObjectId));
        var reply = game.Timeline.Rows.Last(row => row["kind"] == "ability" && row["id"] == "7438");
        Assert.That(reply["actor"], Is.EqualTo(actor.EntityId.ToString("X8")));
        Assert.That(reply["target"], Is.EqualTo(target.EntityId.ToString("X8")));
        Assert.That(reply["ae_pos"], Is.EqualTo("0.00,0.00,0.00"));
        pet.SetUnion(null);
        Assert.That(actor.FindStatus(1222), Is.Null);
    }
}