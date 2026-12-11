using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows.ScenarioSettings;

// A scenario's settings panel, generated from its rolls: one row of radio buttons per roll with a
// label, wrapping onto more lines when it doesn't fit. A card the player's other picks rule out is
// greyed out.
internal static class RollsPanel
{
    // Where a row of options wraps, from where the options start. Fixed rather than the window's
    // width, which follows whatever else the window shows (the scenario's name, for one).
    private const float RowWidth = 480f;

    // Until every scenario declares its rolls, the rest draw their own panel. `roleOverride` is the
    // seat the run will put the player in, when it isn't the one their job gives.
    public static void Draw(IScenario scenario, PartyRole? roleOverride = null)
    {
        if (scenario is { Rolls: { } rolls, Pins: { } pins })
            Draw(scenario.GetType().Name, rolls, pins, roleOverride ?? JobRole());
        else
            scenario.DrawSettings();
    }

    private static PartyRole JobRole()
        => Natives.BattleCharas.LocalPlayer is { Exists: true } player ? PartyPresets.SkipRoleForJob(player.ClassJob) : PartyRole.MainTank;

    private static void Draw(string id, IReadOnlyList<Roll> rolls, RollPins pins, PartyRole player)
    {
        if (ImGui.Button($"Auto##{id}")) pins.Clear();
        if (!SettingsGrid.Begin($"##{id}")) return;
        var shown = rolls.Select((roll, index) => (Roll: roll, Id: $"{id}{index}")).Where(r => r.Roll.Label != null).ToList();
        var fight = shown.Where(r => r.Roll is not IPerPlayer).ToList();
        var mine = shown.Where(r => r.Roll is IPerPlayer).ToList();

        foreach (var (roll, rowId) in fight) DrawRow(rowId, roll, rolls, pins, player);
        if (fight.Count > 0 && mine.Count > 0) Divider();
        foreach (var (roll, rowId) in mine) DrawRow(rowId, roll, rolls, pins, player);
        SettingsGrid.End();
    }

    // Fight-wide rolls above, the player's own cards below.
    private static void Divider()
    {
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.Separator();
        ImGui.TableSetColumnIndex(1);
        ImGui.Separator();
    }

    private static void DrawRow(string id, Roll roll, IReadOnlyList<Roll> rolls, RollPins pins, PartyRole player)
    {
        SettingsGrid.Row($"{roll.Label}:");
        var options = roll.Options;
        var pinned = pins.UiPin(roll);
        var selected = pinned == null ? -1 : options.ToList().IndexOf(pinned);
        var right = ImGui.GetCursorScreenPos().X + RowWidth * SettingsGrid.WidthScale * ImGuiHelpers.GlobalScale;

        if (ImGui.RadioButton($"Auto##{id}", selected < 0)) pins.SetUiPin(roll, null);
        for (var i = 0; i < options.Count; i++)
        {
            var label = roll.OptionLabels[i];
            if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + RadioWidth(label) <= right)
                ImGui.SameLine();
            ImGui.BeginDisabled(!Possible(rolls, pins, player, roll, i));
            if (ImGui.RadioButton($"{label}##{id}{i}", selected == i)) pins.SetUiPin(roll, options[i]);
            ImGui.EndDisabled();
        }
    }

    private static float RadioWidth(string label)
        => ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X + ImGui.CalcTextSize(label).X;

    // Trying an option means dealing every roll, so the answers are kept until the pins change.
    private static RollPins? checkedPins;
    private static int checkedVersion;
    private static PartyRole checkedPlayer;
    private static readonly Dictionary<(Roll Roll, int Option), bool> possible = new();

    private static bool Possible(IReadOnlyList<Roll> rolls, RollPins pins, PartyRole player, Roll roll, int option)
    {
        if (roll is not IAssignment) return true;
        if (!ReferenceEquals(checkedPins, pins) || checkedVersion != pins.Version || checkedPlayer != player)
        {
            possible.Clear();
            checkedPins = pins;
            checkedVersion = pins.Version;
            checkedPlayer = player;
        }
        if (!possible.TryGetValue((roll, option), out var answer))
            possible[(roll, option)] = answer = Roll.CanDraw(rolls, pins.WithUiPin(roll, roll.Options[option]), player);
        return answer;
    }
}
