using System;
using AnoMech.Windows.ScenarioSettings;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

public sealed class DsrP7ExaflaresEdgeSettingsWindow
{
    public DsrP7ExaflaresEdgeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) Overrides.FlamesOfAscalon = null;
        if (SettingsGrid.Begin("##dsrp7exaflares"))
        {
            SettingsGrid.Row("Sword:");
            DrawChoices("ascalon", ["Flames (out)", "Ice (in)"], [true, false], Overrides.FlamesOfAscalon, v => Overrides.FlamesOfAscalon = v);
            SettingsGrid.End();
        }
    }

    private static void DrawChoices<T>(string id, string[] labels, T[] values, T? current, Action<T?> set) where T : struct
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{labels[i]}##{id}{i}", current is { } c && c.Equals(values[i]))) set(values[i]);
        }
    }
}
