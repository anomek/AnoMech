using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed class DsrP5WrathOfTheHeavensSettingsWindow
{
    public DsrP5WrathOfTheHeavensStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##dsrp5woth"))
        {
            SettingsGrid.Row("Vedrfolnir:");
            DrawDirections("vedrfolnir", Direction.Cardinal, Overrides.Vedrfolnir, v => Overrides.Vedrfolnir = v);
            SettingsGrid.Row("Ser Grinnaux:");
            DrawChoices("grinnaux", ["Vedrfolnir's side", "Across"], [true, false], Overrides.GrinnauxNearVedrfolnir, v => Overrides.GrinnauxNearVedrfolnir = v);
            SettingsGrid.Row("Altar Flare chases:");
            DrawChoices("altar", ["Ignasse's tether", "Vellguine's tether", "Blue marker"],
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap], Overrides.AltarFlareOn, v => Overrides.AltarFlareOn = v);
            SettingsGrid.PlayerRow("You get:");
            DrawChoices("pick", ["Ignasse's tether", "Vellguine's tether", "Blue marker", "Thunderstruck", "Cauterize marker", "Liquid Heaven", "Nothing"],
                [WrathPick.IgnasseTether, WrathPick.VellguineTether, WrathPick.SkywardLeap, WrathPick.Thunderstruck, WrathPick.Cauterize, WrathPick.LiquidHeaven, WrathPick.Nothing],
                Overrides.Pick.Mine, v => Overrides.Pick.Mine = v);
            SettingsGrid.End();
        }
    }

    private void ResetAll()
    {
        Overrides.Vedrfolnir = null;
        Overrides.GrinnauxNearVedrfolnir = null;
        Overrides.AltarFlareOn = null;
        Overrides.Pick.Clear();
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
