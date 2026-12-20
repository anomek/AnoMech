using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

public unsafe class ResourceGaugeTests
{
    [TestCase(70, 1)]
    [TestCase(80, 2)]
    [TestCase(90, 2)]
    [TestCase(100, 3)]
    public void CapacityFollowsSyncedLevel(int level, int capacity)
    {
        var gauge = new ResourceGauge
        {
            Read = _ => 0,
            Write = (_, _) => { },
            Max = 3,
            CapacityAtLevel = l => l >= 98 ? 3 : l >= 80 ? 2 : 1,
        };
        Assert.That(gauge.Capacity(level), Is.EqualTo(capacity));
        Assert.That(gauge.Clamp(10, level), Is.EqualTo(capacity));
        Assert.That(gauge.Clamp(-1, level), Is.Zero);
    }

    [Test]
    public void FixedGaugeRetainsItsCapacity()
    {
        var gauge = new ResourceGauge { Read = _ => 0, Write = (_, _) => { }, Max = 100 };
        Assert.That(gauge.Clamp(101, 70), Is.EqualTo(100));
        Assert.That(gauge.Clamp(50, 100), Is.EqualTo(50));
    }
}
