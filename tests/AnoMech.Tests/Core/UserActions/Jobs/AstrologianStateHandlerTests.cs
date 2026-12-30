using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;

namespace AnoMech.Tests;

public class AstrologianStateHandlerTests
{
    [TestCase(true, 0x7631, 0x0631)]
    [TestCase(false, 0x8524, 0x0524)]
    public void AlternatingDeckMatchesCapture(bool astral, int hand, int after)
    {
        var cards = AstrologianStateHandler.DrawCards(astral, true);
        Assert.That(unchecked((ushort)cards), Is.EqualTo(hand));
        Assert.That(unchecked((ushort)AstrologianStateHandler.ClearSlot(cards, 3)), Is.EqualTo(after));
        Assert.That(unchecked((ushort)AstrologianStateHandler.DrawCards(astral, false)), Is.EqualTo(after));
    }

    [TestCase(9.99f, 7440u)]
    [TestCase(10f, 7441u)]
    [TestCase(20f, 7441u)]
    public void EarthlyStarBurstDependsOnMaturation(float elapsed, uint expected)
        => Assert.That(AstrologianStateHandler.StarEffect(elapsed), Is.EqualTo(expected));

    [Test]
    public void CollectiveReplyCarriesCapturedMitigationAndChannel()
    {
        var reply = AstrologianStateHandler.CollectiveEffect(default, default, 0f, 42);
        Assert.That(reply.SourceSequence, Is.EqualTo(42));
        Assert.That(reply.Targets![0].Effects, Is.EqualTo(new[]
        {
            new ActionEffectEntry(0x0E, 246, 0, 0, 0, 0, 849),
            new ActionEffectEntry(0x0F, 0, 0, 0x3A, 0, 0x80, 848),
        }));
        Assert.That(Mitigation.ByStatusId[849].Damage, Is.EqualTo(0.1f));
        Assert.That(Mitigation.ByStatusId.ContainsKey(848), Is.False);
    }

    [Test]
    public void CollectiveRegenRefreshDoesNotRefreshMitigation()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        world.SeatParty([new PlayerSlot(), null, null, null, null, null, null, null]);
        var player = world.Party.Player!;
        var mitigation = player.AddStatus(849, 10f);
        AstrologianStateHandler.RefreshCollectiveRegen(player, player);
        var regen = player.FindStatus(956)!;
        mitigation.Tick(3f);
        regen.Tick(3f);
        AstrologianStateHandler.RefreshCollectiveRegen(player, player);
        Assert.That(player.FindStatus(956), Is.SameAs(regen));
        Assert.That(regen.RemainingTime, Is.EqualTo(15f));
        Assert.That(mitigation.RemainingTime, Is.EqualTo(7f));
    }

    [Test]
    public void MacrocosmosRoutingOnlyReplacesOwnButton()
    {
        FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var actor = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        var status = actor.AddStatus(2718, 15f, 252);
        Assert.That(AstrologianStateHandler.AdjustMacrocosmosButton(25874, actor), Is.EqualTo(25875u));
        Assert.That(AstrologianStateHandler.AdjustMacrocosmosButton(25875, actor), Is.Null);
        status.Tick(15f);
        Assert.That(AstrologianStateHandler.AdjustMacrocosmosButton(25874, actor), Is.EqualTo(25874u));
    }

    [Test]
    public void LightspeedCarriesSignedCastOffset()
    {
        var game = FakeGame.Install();
        game.UserActions.Enable();
        using var world = new SimWorld(new EventScheduler());
        var actor = world.SpawnEnemy(new EnemySpawnConfig(8722u))!;
        JobActions.ApplyEffects(actor, 3606, 0, Random.Shared);
        Assert.That(unchecked((short)actor.FindStatus(841)!.StatusParam), Is.EqualTo(-25));
    }

    [TestCase(70, 1)]
    [TestCase(80, 2)]
    [TestCase(90, 2)]
    [TestCase(100, 3)]
    public void EssentialDignityChargesAreSynced(int level, int count)
        => Assert.That(CombatStartingRules.ForJob(JobId.Astrologian)!.Recasts.Single(r => r.Action == 3614).ChargesAt(level), Is.EqualTo(count));

    [TestCase(70)]
    [TestCase(80)]
    [TestCase(90)]
    [TestCase(100)]
    public void DefaultPresetOpensWithAstralHandAndUmbralDrawReady(int level)
    {
        var rules = CombatStartingRules.ForJob(JobId.Astrologian)!;
        var next = rules.Resources.Single(r => r.Key == StartingResource.AstNextDraw).Default;
        var mask = rules.Resources.Single(r => r.Key == StartingResource.AstCardMask).Default;
        Assert.That(next, Is.EqualTo(1));
        Assert.That(AstrologianStateHandler.StartingCards(next == 0, mask, level), Is.EqualTo((short)0x7631));
        Assert.That(AstrologianStateHandler.StartingCards(false, 0, level), Is.Zero);
        var draw = rules.Recasts.Single(r => r.Action == 37017);
        Assert.That(draw.Normalize(new(1, 0), level), Is.EqualTo(new StartingCharges(1, 0)));
    }
}