using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using System.Numerics;

namespace AnoMech.Tests;

public class DancerRotationTests
{
    [TestCase(70)]
    [TestCase(80)]
    [TestCase(90)]
    [TestCase(100)]
    public void DefaultPresetPartnersMeleeOneAndPreservesExplicitChoice(int level)
    {
        var rule = CombatStartingRules.ForJob(JobId.Dancer)!.Resources.Single(r =>
            r.Key == StartingResource.DancerPartner && r.Level <= level);
        var preset = new CombatStartingState();
        Assert.That(preset.Resources.GetValueOrDefault(rule.Key, rule.Default), Is.EqualTo((int)PartyRole.MeleeDpsA + 1));
        preset.Resources[rule.Key] = 0;
        Assert.That(preset.Resources.GetValueOrDefault(rule.Key, rule.Default), Is.Zero);
        preset.Resources[rule.Key] = (int)PartyRole.MeleeDpsB + 1;
        Assert.That(preset.Resources.GetValueOrDefault(rule.Key, rule.Default), Is.EqualTo(6));
    }

    [Test]
    public void ImprovisationVisualStartsOnceAfterCapturedDelay()
    {
        var remaining = DancerStateHandler.ImprovisationVisualDelay;
        Assert.That(DancerStateHandler.AdvanceImprovisationVisualDelay(ref remaining, 0.5f), Is.False);
        Assert.That(DancerStateHandler.AdvanceImprovisationVisualDelay(ref remaining, 0.41f), Is.True);
        Assert.That(DancerStateHandler.AdvanceImprovisationVisualDelay(ref remaining, 0.1f), Is.False);
        remaining = 0f;
        Assert.That(DancerStateHandler.AdvanceImprovisationVisualDelay(ref remaining, 1f), Is.False);
    }

    [Test]
    public void ImprovisationVisualUsesCapturedAreaObject()
    {
        var position = new Vector3(1, 2, 3);
        var packet = AreaObjects.BuildPacket(DancerStateHandler.ImprovisationAreaObject, 0x4000FC00, 123,
            DancerStateHandler.ImprovisationRadius, position);
        Assert.Multiple(() =>
        {
            Assert.That(packet.BaseId, Is.EqualTo(714u));
            Assert.That(packet.OwnerId, Is.EqualTo(123u));
            Assert.That(packet.ObjectKind, Is.EqualTo((byte)ObjectKind.AreaObject));
            Assert.That(packet.Radius, Is.EqualTo(8f));
            Assert.That(new Vector3(packet.PositionX, packet.PositionY, packet.PositionZ), Is.EqualTo(position));
        });
    }

    [Test]
    public void ImprovisationChannelAndRhythmClearWithoutRemovingRegen()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var player = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        DancerStateHandler.StartImprovisationStatuses(player);
        player.AddStatus(2695, 15f);
        Assert.That(player.FindStatus(1827)?.RemainingTime, Is.EqualTo(15f));
        Assert.That(player.FindStatus(1827)?.StatusParam, Is.EqualTo(7001));
        Assert.That(player.HasStatus(2696), Is.True);
        DancerStateHandler.ClearImprovisationStatuses(player);
        Assert.That(player.HasStatus(1827), Is.False);
        Assert.That(player.HasStatus(2696), Is.False);
        Assert.That(player.HasStatus(2695), Is.True);
    }

    [Test]
    public void ImprovisationReplyStartsTheSelfTargetedChannelLoop()
    {
        var self = new GameObjectId { ObjectId = 123 };
        var position = new Vector3(1, 2, 3);
        var reply = DancerStateHandler.ImprovisationEffect(self, position, 0.5f, 42);
        Assert.Multiple(() =>
        {
            Assert.That(reply.ActionId, Is.EqualTo(16014u));
            Assert.That(reply.SpellId, Is.EqualTo(16014));
            Assert.That(reply.AnimationLock, Is.EqualTo(0.6f));
            Assert.That(reply.AnimationTarget, Is.EqualTo(self));
            Assert.That(reply.Position, Is.EqualTo(position));
            Assert.That(reply.Rotation, Is.EqualTo(0.5f));
            Assert.That(reply.SourceSequence, Is.EqualTo(42));
            Assert.That(reply.Targets, Has.Count.EqualTo(1));
            Assert.That(reply.Targets![0].Id, Is.EqualTo(self));
            Assert.That(reply.Targets[0].Effects, Is.EqualTo(new[]
            {
                new ActionEffectEntry(0x0F, 0, 0, 0x59, 0, 0x80, 1827),
            }));
        });
    }

    [TestCase(2693, 3017)]
    [TestCase(2694, 3018)]
    public void SilkenProcIsConsumedBeforeFlourishing(int silken, int flourishing)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var player = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        player.AddStatus((ushort)silken, 30f);
        player.AddStatus((ushort)flourishing, 30f);
        DancerStateHandler.ConsumeProc(player, (ushort)silken, (ushort)flourishing);
        Assert.That(player.HasStatus((ushort)silken), Is.False);
        Assert.That(player.HasStatus((ushort)flourishing), Is.True);
        DancerStateHandler.ConsumeProc(player, (ushort)silken, (ushort)flourishing);
        Assert.That(player.HasStatus((ushort)flourishing), Is.False);
    }

    [TestCase(5)]
    [TestCase(10)]
    public void ImprovisedFinishUsesExistingShieldThreshold(int percent)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var player = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        HealerShield.Apply(player, default, 2697, (ushort)percent);
        Assert.That(Mitigation.ShieldFraction(player.ActiveStatuses), Is.EqualTo(percent / 100f).Within(1e-6f));
    }
    [TestCase(2)]
    [TestCase(4)]
    public void DanceUsesDistinctStepsAndOnlyAdvancesOnTheExpectedStep(int count)
    {
        var steps = new byte[4];
        DancerStateHandler.SeedSteps(steps, count, new Random(42));
        Assert.That(steps.Take(count).Distinct().Count(), Is.EqualTo(count));
        Assert.That(steps.Skip(count).All(step => step == 0), Is.True);

        var progress = 0;
        var sequence = steps.AsSpan(0, count);
        for (var index = 0; index < count; index++)
        {
            var correct = DancerStateHandler.FirstStep + steps[index] - 1;
            var wrong = correct == DancerStateHandler.FirstStep ? correct + 1 : correct - 1;
            Assert.That(DancerStateHandler.AdvanceStep(sequence, progress, wrong), Is.EqualTo(progress));
            progress = DancerStateHandler.AdvanceStep(sequence, progress, correct);
        }
        Assert.That(progress, Is.EqualTo(count));
        Assert.That(DancerStateHandler.AdvanceStep(sequence, progress, DancerStateHandler.FirstStep), Is.EqualTo(count));
    }

    [TestCase(false, 0, 16003u, 0)]
    [TestCase(false, 1, 16191u, 2)]
    [TestCase(false, 2, 16192u, 5)]
    [TestCase(true, 0, 16004u, 0)]
    [TestCase(true, 1, 16193u, 1)]
    [TestCase(true, 2, 16194u, 2)]
    [TestCase(true, 3, 16195u, 3)]
    [TestCase(true, 4, 16196u, 5)]
    public void FinishUsesItsStepCountForActionAndBuff(bool technical, int steps, uint action, int bonus)
    {
        Assert.That(DancerStateHandler.FinishAction(technical, steps), Is.EqualTo(action));
        Assert.That(technical ? DancerStateHandler.TechnicalBonus(steps) : DancerStateHandler.StandardBonus(steps),
            Is.EqualTo(bonus));
        Assert.That(DancerStateHandler.DanceGcd(action), Is.EqualTo(1.5f));
    }

    [TestCase(15997u, 1.5f)]
    [TestCase(15998u, 1.5f)]
    [TestCase(15999u, 1f)]
    [TestCase(16002u, 1f)]
    [TestCase(36984u, 0f)]
    public void DanceGcdExpectedTimingAppliesOnlyToStartStepsAndFinish(uint action, float recast)
        => Assert.That(DancerStateHandler.DanceGcd(action), Is.EqualTo(recast));

    [TestCase(15989u, 75, 0)]
    [TestCase(15989u, 76, 5)]
    [TestCase(15991u, 83, 5)]
    [TestCase(15991u, 84, 10)]
    [TestCase(15996u, 100, 10)]
    [TestCase(36983u, 100, 0)]
    [TestCase(25790u, 100, 0)]
    public void PersonalEspritDependsOnTheWeaponskillAndTrait(uint action, int level, int gain)
        => Assert.That(DancerStateHandler.PersonalEsprit(action, level), Is.EqualTo(gain));

    [TestCase(15997u, 3u, false, 0, 0, false)]
    [TestCase(16196u, 3u, false, 15, -1, true)]
    [TestCase(16007u, 4u, true, 0, -1, false)]
    [TestCase(7427u, 2u, true, 0, 5, false)]
    [TestCase(16560u, 2u, true, 0, 5, true)]
    [TestCase(25860u, 2u, false, 8, 5, true)]
    [TestCase(124u, 2u, false, 15, 5, false)]
    public void PartyEspritChecksOffensiveGcdEligibility(uint id, uint category, bool hostile, int radius, int attack, bool eligible)
    {
        var row = new ActionRow(id, "", 0f, CastType.Circle, (byte)radius, 0, null, null, category,
            true, false, (sbyte)attack, 0, false, true, 1, 150) { CanTargetHostile = hostile };
        Assert.That(DancerStateHandler.CanGeneratePartyEsprit(row), Is.EqualTo(eligible));
    }

    [TestCase(0, 5)]
    [TestCase(1, 6)]
    [TestCase(2, 7)]
    [TestCase(3, 8)]
    [TestCase(4, 10)]
    public void ImprovisedFinishUsesTheShieldForTheCurrentRhythm(int stacks, int percent)
        => Assert.That(DancerStateHandler.BarrierPercent(stacks), Is.EqualTo(percent));

    [TestCase(50, 1)]
    [TestCase(68, 2)]
    [TestCase(77, 2)]
    [TestCase(78, 3)]
    public void EnAvantPresetFollowsLevelSync(int level, int charges)
    {
        var rule = CombatStartingRules.ForJob(JobId.Dancer)!.Recasts.Single(r => r.Action == 16010);
        Assert.That(rule.ChargesAt(level), Is.EqualTo(charges));
    }
}
