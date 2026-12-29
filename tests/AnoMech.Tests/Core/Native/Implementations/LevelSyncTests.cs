using AnoMech.Core.Native.Implementations;

namespace AnoMech.Tests;

public class LevelSyncTests
{
    [TestCase(0, 108, 140, 108)]
    [TestCase(0, 108, 108, 108)]
    [TestCase(0, 108, 90, 90)]
    [TestCase(0, 447, 200, 200)]
    [TestCase(80, 30, 100, 100)]
    [TestCase(125, 0, 100, 100)]
    [TestCase(0, 0, 100, 0)]
    public void SyncedSpeedIncludesAllocatedRelicStatsEvenWithoutBaseSpeed(int baseValue, int relicValue, int cap, int expected)
    {
        Assert.That(LevelSync.SyncedItemSpeed(baseValue, relicValue, cap), Is.EqualTo(expected));
    }
}
