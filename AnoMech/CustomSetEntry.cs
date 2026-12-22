using System;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Umad;

namespace AnoMech;

[Serializable]
public sealed record CustomSetEntry(string Scenario, string? Region, string? Strategy, string? Layout, PartyRole? Role)
{
    public static CustomSetEntry Capture(ScenarioSelection selection)
    {
        var s = selection.Scenario;
        var ai = selection.Strat is int i ? s.AiStrats.ElementAtOrDefault(i) : null;
        var layout = s.Phase.Zone.WaymarkPresets.ElementAtOrDefault(selection.Waymark);
        return new(s.FullName(), ai?.Group, ai?.Name, layout?.Name, selection.RoleOverride);
    }

    public RunScenarioParams? Resolve(ScenarioCatalog catalog)
    {
        var s = catalog.Scenarios.FirstOrDefault(x => x.FullName() == Scenario);
        if (s == null || (Role is { } r && !Enum.IsDefined(r))) return null;
        var ai = s.AiStrats.ToList().FindIndex(a => a.Group == Region && a.Name == Strategy);
        if (ai < 0 && (Strategy != null || s.AiStrats.Count != 0)) return null;
        var layouts = s.Phase.Zone.WaymarkPresets;
        var index = layouts.ToList().FindIndex(x => x.Name == (Region == "JP" ? WaymarkPresets.Zenith.Name : Layout));
        if (index < 0 && layouts.Count > 0) return null;
        return new(s, new LocalPartyProvider { RoleOverride = Role }, ai < 0 ? null : ai, Math.Max(0, index));
    }

    public string Label(IScenario s) => UmadMenu.Label(s, Region == "JP" && s.Phase.Zone is UmadZone);
}
