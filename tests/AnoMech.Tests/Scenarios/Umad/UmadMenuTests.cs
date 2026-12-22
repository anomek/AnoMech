using AnoMech.Core.Game;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadMenuTests
{
    [Test]
    public void JapanMenuContainsOnlyJapaneseStrategies()
    {
        var scenarios = ScenarioCatalog.Create().Scenarios;
        var japan = scenarios.Where(s => UmadMenu.Includes(s, true)).ToArray();
        Assert.That(japan.Select(s => UmadMenu.Label(s, true)), Is.EqualTo(new[]
        {
            "P1 傳送陣", "P2 八連踩踏", "P2 三角陣", "P3 第一次決戰", "P3 黑洞", "P3 暴冰與踩塔",
        }));
        foreach (var s in japan)
        {
            Assert.That(s.AiStrats.Count(ai => ai.Group == "JP"), Is.EqualTo(1));
            Assert.That(UmadMenu.Includes(s, false), Is.EqualTo(s.AiStrats.Any(ai => ai.Group != "JP")));
        }
    }

    [Test]
    public void EveryJapanStrategyHasZenith()
    {
        foreach (var s in ScenarioCatalog.Create().Scenarios.Where(s => s.AiStrats.Any(ai => ai.Group == "JP")))
            Assert.That(s.Phase.Zone.WaymarkPresets.Count(p => p == WaymarkPresets.Zenith), Is.EqualTo(1), s.FullName());
        Assert.That(WaymarkPresets.Zenith.Markers.Select(m => m.Slot), Is.EquivalentTo(Enum.GetValues<WaymarkSlot>()));
    }
}
