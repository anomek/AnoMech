using System.Linq;

namespace AnoMech.Scenarios.Umad;

internal interface IUmadMenuLanguage
{
    bool TraditionalChinese { set; }
}

internal static class UmadMenu
{
    public const string JapanTitle = "妖星亂舞";

    public static bool Includes(IScenario scenario, bool japan)
    {
        if (scenario.Phase.Zone is not UmadZone) return !japan;
        var strats = scenario.AiStrats;
        return strats.Count == 0 ? !japan : strats.Any(ai => (ai.Group == "JP") == japan);
    }

    public static string Label(IScenario scenario, bool japan) => !japan ? scenario.DisplayName() : scenario.Name switch
    {
        "Tele-trouncing" => "P1 傳送陣",
        "Forsaken" => "P2 八連踩踏",
        "Trine" => "P2 三角陣",
        "First Decisive Battle" => "P3 第一次決戰",
        "Black Hole" => "P3 黑洞",
        "Blizzard III" => "P3 暴冰與踩塔",
        _ => scenario.DisplayName(),
    };
}
