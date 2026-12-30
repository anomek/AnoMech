using AnoMech.Core.UserActions.Jobs;

namespace AnoMech.Tests;

public sealed class WhiteMageStateHandlerTests
{
    [TestCase(25862u, true, 28509u)]
    [TestCase(28509u, true, 28509u)]
    [TestCase(25862u, false, null)]
    [TestCase(28509u, false, null)]
    [TestCase(3569u, true, null)]
    public void OnlyAnActiveBellProvidesDetonation(uint actionId, bool active, uint? expected)
        => Assert.That(WhiteMageStateHandler.BellDetonationAction(actionId, active), Is.EqualTo(expected));
}
