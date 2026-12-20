using AnoMech.Core.UserActions;

namespace AnoMech.Tests;

public class ResourceGaugeTests
{
    [TestCase(70, 1)]
    [TestCase(80, 2)]
    [TestCase(90, 2)]
    [TestCase(100, 3)]
    public void CapacityFollowsSyncedLevel(int level, int capacity)
    {
        var effective = ResourceGauge.CapacityFor(3, l => l >= 98 ? 3 : l >= 80 ? 2 : 1, level);
        Assert.That(effective, Is.EqualTo(capacity));
        Assert.That(ResourceGauge.ClampToCapacity(10, effective), Is.EqualTo(capacity));
        Assert.That(ResourceGauge.ClampToCapacity(-1, effective), Is.Zero);
    }

    [Test]
    public void FixedGaugeRetainsItsCapacity()
    {
        var effective = ResourceGauge.CapacityFor(100, null, 70);
        Assert.That(ResourceGauge.ClampToCapacity(101, effective), Is.EqualTo(100));
        Assert.That(ResourceGauge.ClampToCapacity(50, effective), Is.EqualTo(50));
    }
}
