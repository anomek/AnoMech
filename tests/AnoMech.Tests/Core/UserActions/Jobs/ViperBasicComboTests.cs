using AnoMech.Core.UserActions;
using AnoMech.Core.UserActions.Jobs;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Tests;

public sealed class ViperBasicComboTests
{
    [Test]
    public void BothStartersCanReachEveryFinisherInTheirComboFamily()
    {
        foreach (var starter in new uint[] { 34606, 34607, 34614, 34615 })
        {
            Assert.That(ViperBasicCombo.RoleOf(starter, 0, 0f), Is.EqualTo(ComboRole.Starter));
            var middles = starter is 34606 or 34607 ? new uint[] { 34608, 34609 } : [34616, 34617];
            foreach (var middle in middles)
            {
                Assert.That(ViperBasicCombo.RoleOf(middle, starter, 1f), Is.EqualTo(ComboRole.Continuation));
                var finishers = middle switch
                {
                    34608 => new uint[] { 34610, 34611 },
                    34609 => [34612, 34613],
                    _ => [34618, 34619],
                };
                foreach (var finisher in finishers)
                    Assert.That(ViperBasicCombo.RoleOf(finisher, middle, 1f), Is.EqualTo(ComboRole.Continuation));
            }
        }
    }

    [Test]
    public void AFinisherRequiresAnUnexpiredMatchingMiddleHit()
    {
        Assert.That(ViperBasicCombo.RoleOf(34610, 34609, 1f), Is.EqualTo(ComboRole.None));
        Assert.That(ViperBasicCombo.RoleOf(34610, 34608, 0f), Is.EqualTo(ComboRole.None));
        Assert.That(ViperBasicCombo.RoleOf(34608, 34615, 1f), Is.EqualTo(ComboRole.None));
        Assert.That(ViperBasicCombo.RoleOf(34618, 34609, 1f), Is.EqualTo(ComboRole.None));
    }

    [Test]
    public void BasicComboRetainsItsTimerThroughInterleavedActionsAndResetsOnCompletion()
    {
        foreach (var interleaved in new uint[] { 34620, 34623, 34626, 34633, 34632 })
            Assert.That(ViperBasicCombo.NextState(interleaved, ComboRole.None, 34608, 12f), Is.EqualTo((34608u, 12f)));
        Assert.That(ViperBasicCombo.NextState(34610, ComboRole.Continuation, 34608, 12f), Is.EqualTo((0u, 0f)));
        Assert.That(ViperBasicCombo.NextState(34614, ComboRole.Starter, 34608, 12f), Is.EqualTo((34614u, 30f)));
    }

    [TestCase(7, 1)]
    [TestCase(7, 2)]
    [TestCase(8, 1)]
    [TestCase(8, 2)]
    [TestCase(9, 1)]
    [TestCase(9, 2)]
    public void TwinWindowExpiresOnNextGcdButNotAnAbility(int kind, int presses)
    {
        FakeGame.Install();
        var state = (byte)((kind << 2) | presses);
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 7549), Is.EqualTo(state)); // Feint
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 34606), Is.Zero); // Steel Fangs
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 34621), Is.Zero); // Hunter's Coil
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 34627), Is.Zero); // First Generation
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 34633), Is.Zero); // Uncoiled Fury
    }

    [TestCase(SerpentCombo.FirstLegacy, 8)]
    [TestCase(SerpentCombo.SecondLegacy, 9)]
    [TestCase(SerpentCombo.ThirdLegacy, 10)]
    [TestCase(SerpentCombo.FourthLegacy, 0)]
    public void GenerationHighlightDependsOnLastGenerationNotTributeSpent(SerpentCombo last, int expected)
        => Assert.That((int)ViperStateHandler.NextGenerationStep(last), Is.EqualTo(expected));

    [TestCase(SerpentCombo.DeathRattle)]
    [TestCase(SerpentCombo.LastLash)]
    public void BasicTailWindowStillExpiresOnNextGcd(SerpentCombo kind)
    {
        FakeGame.Install();
        var state = (byte)(((int)kind << 2) | 1);
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 7549), Is.EqualTo(state));
        Assert.That(ViperStateHandler.ExpireFollowUp(state, 34606), Is.Zero);
    }
}
