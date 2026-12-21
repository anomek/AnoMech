using System.Linq;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

public class WaveTwoTests
{
    [TestCase(70, 1, false, false)]
    [TestCase(80, 2, false, true)]
    [TestCase(90, 2, true, true)]
    [TestCase(100, 3, true, true)]
    public void PresetsRespectSyncedLevels(int level, int polyglot, bool offering, bool blood)
    {
        var blm = CombatStartingRules.ForJob(JobId.BlackMage)!;
        var vpr = CombatStartingRules.ForJob(JobId.Viper)!;
        var whm = CombatStartingRules.ForJob(JobId.WhiteMage)!;
        var sge = CombatStartingRules.ForJob(JobId.Sage)!;
        Assert.That(blm.Resources.Single(r => r.Key == StartingResource.Polyglot).MaxAt(level,10000), Is.EqualTo(polyglot));
        Assert.That(vpr.Resources.Any(r => r.Key == StartingResource.SerpentOffering && r.Level <= level), Is.EqualTo(offering));
        Assert.That(whm.Resources.Any(r => r.Key == StartingResource.BloodLily && r.Level <= level), Is.EqualTo(blood));
        Assert.That(sge.Resources.Any(r => r.Key == StartingResource.Addersting && r.Level <= level), Is.True);
        Assert.That(blm.Resources.Single(r => r.Key == StartingResource.ElementStance).Min, Is.EqualTo(-3));
    }

    [TestCase(52)]
    [TestCase(70)]
    [TestCase(80)]
    [TestCase(90)]
    [TestCase(96)]
    [TestCase(100)]
    public void LeyLinesPresetRetainsOneAvailableCharge(int level)
    {
        var rule = CombatStartingRules.ForJob(JobId.BlackMage)!.Recasts.Single(r => r.Action == 3573);
        Assert.That(rule.Level, Is.EqualTo(52));
        Assert.That(rule.ChargesAt(level), Is.EqualTo(2));
        var state = rule.Normalize(new(1, 60), level);
        Assert.That(state, Is.EqualTo(new StartingCharges(1, 60)));
        var seed = new RecastSeed(rule.Action, rule.ChargesAt(level), state.Available, rule.RechargeAt(level), state.SecondsToNext);
        Assert.That(seed.IsActive, Is.True);
        Assert.That(seed.Total, Is.EqualTo(240f));
        Assert.That(seed.Elapsed, Is.EqualTo(180f));
    }

    [Test]
    public void HasteBaselineSurvivesGearAndSyncReplacements()
    {
        var baseline = new AttackTiming(100, 2800);
        var applied = HasteHandler.Scale(baseline, new(85, 85));
        Assert.That(applied, Is.EqualTo(new AttackTiming(85,2380)));
        Assert.That(HasteHandler.ResolveBaseline(applied, baseline, applied), Is.EqualTo(baseline));
        Assert.That(HasteHandler.ResolveBaseline(new(85,3000), baseline, applied), Is.EqualTo(new AttackTiming(100,3000)));
    }

    [Test]
    public void LayeredShieldReappliesOncePerThresholdHit()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var player = new SimPlayer(world.Coordinates, world.Obstacles);
        player.AddStatus(2612,15);
        player.AddStatus(2642,15,2);
        Mitigation.SpendShields(player);
        Assert.That(player.HasStatus(2612), Is.True);
        Assert.That(player.FindStatus(2642)?.Stacks, Is.EqualTo(1));
        Mitigation.SpendShields(player);
        Assert.That(player.HasStatus(2612), Is.True);
        Assert.That(player.HasStatus(2642), Is.False);
        Mitigation.SpendShields(player);
        Assert.That(player.HasStatus(2612), Is.False);
    }

    [TestCase(24304u)]
    [TestCase(24316u)]
    public void BothToxikonActionsRecognized(uint action) => Assert.That(SageStateHandler.IsToxikon(action), Is.True);
}
