using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed class DsrP5DeathOfTheHeavensSettingsWindow
{
    public DsrP5DeathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp5doth"))
        {
            SettingsGrid.Row("Darkscale lands:");
            DrawDirections("darkscale", Direction.Cardinal, Overrides.Darkscale, v => Overrides.Darkscale = v);
            SettingsGrid.Row("Guerrique lands:");
            DrawChoices("guerrique", ["Far side", "Darkscale's side"], [false, true], Overrides.GuerriqueNearDarkscale, v => Overrides.GuerriqueNearDarkscale = v);
            SettingsGrid.Row("Thordan lands:");
            DrawDirections("thordan", Direction.All, Overrides.Thordan, v => Overrides.Thordan = v);
            SettingsGrid.Row("Eye:");
            DrawChoices("eye", ["Across Thordan", "45° counterclockwise", "45° clockwise"], [0, -1, 1], Overrides.EyeOffset, v => Overrides.EyeOffset = v);
            SettingsGrid.PlayerRow("Doom:");
            DrawChoices("doom", ["Doom", "No Doom"], [true, false], Overrides.Doomed.Mine, v => Overrides.Doomed.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Darkscale = null;
        Overrides.GuerriqueNearDarkscale = null;
        Overrides.Thordan = null;
        Overrides.EyeOffset = null;
        Overrides.Doomed.Clear();
    }

    private static void DrawDirections(string id, IReadOnlyList<Direction> directions, Direction? current, Action<Direction?> set)
    {
        if (ImGui.RadioButton($"Auto##{id}", current == null)) set(null);
        foreach (var direction in directions)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{direction.Name()}##{id}{direction.Index()}", current == direction)) set(direction);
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
