using System;
using AnoMech.Core.SimObjects;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P1TeleTrouncing;

public sealed class UmadP1TeleTrouncingSettingsWindow
{
    internal bool TraditionalChinese { get; set; }
    private string Ui(string original, string chinese) => TraditionalChinese ? chinese : original;

    public UmadP1TeleTrouncingStateOverrides Overrides { get; } = new();

    // fireAppear/fireWindUp: fire the statue beats right now (null while no run is active), so
    // the props can be exercised without waiting out the timeline each time.
    public void Draw(Action? fireAppear = null, Action? fireWindUp = null)
    {
        if (ImGui.Button(Ui("Auto", "全部隨機"))) ResetAll();
        if (SettingsGrid.Begin("##p1teletrouncing"))
        {
            SettingsGrid.FightOnlyNote();
            DrawDifferentArrows();
            TriStateRow(Ui("Confused:", "混亂"), "confused", "DPS", Ui("Support", "坦補"), Overrides.DpsGetsConfused, v => Overrides.DpsGetsConfused = v);
            TriStateRow(Ui("Gaze:", "視線"), "gaze", Ui("Inverted", "反轉"), Ui("Normal", "正常"), Overrides.GazeInverted, v => Overrides.GazeInverted = v);
            TriStateRow(Ui("Fire:", "火焰"), "fire", Ui("Stack", "分傷"), Ui("Spread", "分散"), Overrides.FireIsStack, v => Overrides.FireIsStack = v);
            TriStateRow(Ui("Fire orb:", "火球"), "firelie", Ui("Lie", "假"), Ui("Truth", "真"), Overrides.FireIsLie, v => Overrides.FireIsLie = v);
            TriStateRow(Ui("Thunder orb:", "雷球"), "thunlie", Ui("Lie", "假"), Ui("Truth", "真"), Overrides.ThunderIsLie, v => Overrides.ThunderIsLie = v);
            TriStateRow(Ui("Thunder flip:", "雷電方向"), "thunflip", Ui("Flipped", "翻轉"), Ui("Normal", "正常"), Overrides.ThunderOrientationFlipped, v => Overrides.ThunderOrientationFlipped = v);
            DrawThunderOffset();
#if DEBUG
            DrawPropKnobs();
            DrawPropBeatRow(fireAppear, fireWindUp);
#endif
            SettingsGrid.End();
        }
    }

#if DEBUG
    private void DrawPropBeatRow(Action? fireAppear, Action? fireWindUp)
    {
        SettingsGrid.Row("Statue beats (debug):");
        ImGui.BeginDisabled(fireAppear == null);
        if (ImGui.Button("Appear now##propappear")) fireAppear?.Invoke();
        ImGui.SameLine();
        if (ImGui.Button("Wind-up now##propwindup")) fireWindUp?.Invoke();
        ImGui.EndDisabled();
    }
#endif

    private void ResetAll()
    {
        Overrides.DpsGetsDifferent = null;
        Overrides.DpsGetsConfused = null;
        Overrides.GazeInverted = null;
        Overrides.FireIsStack = null;
        Overrides.FireIsLie = null;
        Overrides.ThunderIsLie = null;
        Overrides.ThunderOrientationFlipped = null;
        Overrides.ThunderRealOffset = null;
        Overrides.PropsBindDirector = true;
    }

#if DEBUG
    private void DrawPropKnobs()
    {
        SettingsGrid.Row("Statue props (debug):");
        var bind = Overrides.PropsBindDirector;
        if (ImGui.Checkbox("Bind to director##propbind", ref bind)) Overrides.PropsBindDirector = bind;
    }
#endif

    private void DrawDifferentArrows()
    {
        var d = Overrides.DpsGetsDifferent;
        SettingsGrid.Row(Ui("Different arrows:", "異向箭頭"));
        if (ImGui.RadioButton(Ui("Auto##diffarrows", "隨機##diffarrows"), d == null)) Overrides.DpsGetsDifferent = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("DPS##diffarrows", d == true)) Overrides.DpsGetsDifferent = true;
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Support##diffarrows", "坦補##diffarrows"), d == false)) Overrides.DpsGetsDifferent = false;
    }

    // Auto / <trueLabel> / <falseLabel> tri-state row over a nullable-bool override
    // (null = Auto/random). Mirrors UmadP4KefkaSaysSettingsWindow.RealFakeRow.
    private void TriStateRow(string label, string id, string trueLabel, string falseLabel, bool? value, Action<bool?> set)
    {
        SettingsGrid.Row(label);
        if (ImGui.RadioButton(Ui($"Auto##{id}", $"隨機##{id}"), value == null)) set(null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{trueLabel}##{id}", value == true)) set(true);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{falseLabel}##{id}", value == false)) set(false);
    }

    private void DrawThunderOffset()
    {
        var v = Overrides.ThunderRealOffset;
        SettingsGrid.Row(Ui("Thunder reals:", "真雷位置"));
        if (ImGui.RadioButton(Ui("Auto##thunoff", "隨機##thunoff"), v == null)) Overrides.ThunderRealOffset = null;
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Slots 0,2##thunoff", "第 1、3 格##thunoff"), v == 0)) Overrides.ThunderRealOffset = 0;
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Slots 1,3##thunoff", "第 2、4 格##thunoff"), v == 1)) Overrides.ThunderRealOffset = 1;
    }
}
