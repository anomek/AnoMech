using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

public class BardStateHandlerTests
{
    [TestCase(79, 100, false)]
    [TestCase(80, 85, false)]
    [TestCase(80, 86, true)]
    [TestCase(100, 100, true)]
    public void BlastArrowRequiresBothSoulVoiceAndTheTrait(int soulVoice, int level, bool expected)
        => Assert.That(BardStateHandler.GrantsBlastArrow(soulVoice, level), Is.EqualTo(expected));

    [TestCase(0x0F, 0)]
    [TestCase(0x4F, 1)]
    [TestCase(0x7F, 3)]
    public void FinaleConsumesOnlyCodaBits(int initialFlags, int codas)
    {
        var flags = (SongFlags)initialFlags;
        Assert.That(BardStateHandler.ConsumeCodas(ref flags), Is.EqualTo(codas));
        Assert.That(flags, Is.EqualTo((SongFlags)0x0F));
    }

    [TestCase(61, 0)]
    [TestCase(62, 10)]
    [TestCase(70, 10)]
    [TestCase(80, 10)]
    [TestCase(90, 10)]
    [TestCase(97, 10)]
    [TestCase(98, 15)]
    [TestCase(100, 15)]
    public void TroubadourAppliesTheLevelAppropriateMitigation(int level, int percent)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var member = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;

        BardTroubadourEffect.ApplyTo(member, level);

        var status = member.FindStatus(BardStateHandler.TroubadourBuff);
        if (percent == 0)
        {
            Assert.That(status, Is.Null);
            return;
        }
        Assert.That(status!.StatusParam, Is.EqualTo(percent));
        Assert.That(status.RemainingTime, Is.EqualTo(15f));
        Assert.That(Mitigation.EffectiveFor([status], new DamageType(5, 0), 0f), Is.EqualTo(percent / 100f).Within(1e-5f));
        Assert.That(Mitigation.EffectiveFor([status], new DamageType(1, 0), 0f), Is.EqualTo(percent / 100f).Within(1e-5f));
    }

    [TestCase(1951)]
    [TestCase(1826)]
    public void TroubadourDoesNotStackWithOtherRangedMitigation(int incompatible)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var member = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        member.AddStatus((ushort)incompatible, 15f, 15);

        BardTroubadourEffect.ApplyTo(member, 100);

        Assert.That(member.HasStatus(BardStateHandler.TroubadourBuff), Is.False);
        Assert.That(member.HasStatus((ushort)incompatible), Is.True);
    }

    [TestCase(0)]
    [TestCase(3)]
    public void RadiantEncoreClearsReadyInOneUseRegardlessOfItsParameter(int readyParam)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        world.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        var player = world.Party.Player!;
        player.AddStatus(3863, 30f, (ushort)readyParam);
        var finale = player.AddStatus(2722, 20f, 3);

        JobActions.ClearStatuses(player, 16495);
        Assert.That(player.HasStatus(3863), Is.True);

        JobActions.ClearStatuses(player, 36977);
        Assert.That(player.HasStatus(3863), Is.False);
        Assert.That(player.FindStatus(2722), Is.SameAs(finale));
    }

    [TestCase(7409u, true, 3)]
    [TestCase(16494u, true, 0)]
    [TestCase(36974u, true, 0)]
    [TestCase(7409u, false, 0)]
    [TestCase(36976u, true, 0)]
    public void BarrageOnlyTriplesRefulgent(uint action, bool empowered, int hits)
        => Assert.That(BardStateHandler.BarrageHits(action, empowered)?.Length ?? 0, Is.EqualTo(hits));

    [TestCase(7409u)]
    [TestCase(16494u)]
    [TestCase(36974u)]
    public void BarrageIsConsumedBeforeAnExistingHawksEye(uint action)
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        world.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        var player = world.Party.Player!;
        player.AddStatus(1407, 10f);
        player.AddStatus(3861, 30f);
        player.AddStatus(3862, 30f);
        JobActions.ClearStatuses(player, action);
        Assert.That(player.HasStatus(1407), Is.False);
        Assert.That(player.HasStatus(3861), Is.True);
        Assert.That(player.HasStatus(3862), Is.True);
        JobActions.ClearStatuses(player, action);
        Assert.That(player.HasStatus(3861), Is.False);
    }

    [TestCase(97u, 70, 7409u)]
    [TestCase(16495u, 100, 7409u)]
    [TestCase(106u, 70, 36974u)]
    [TestCase(106u, 80, 16494u)]
    [TestCase(25783u, 100, 16494u)]
    public void BarrageEnablesTheSyncedProcAction(uint button, int level, uint expected)
        => Assert.That(BardStateHandler.BarrageButton(button, level), Is.EqualTo(expected));
}
