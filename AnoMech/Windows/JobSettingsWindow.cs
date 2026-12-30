using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Lumina.Excel.Sheets;

namespace AnoMech.Windows;

internal sealed class JobSettingsWindow : Window
{
    private readonly MainWindow mainWindow;
    private readonly JobPresetEditor editor = new();

    internal JobSettingsWindow(MainWindow mainWindow) : base("Job Settings###AnoMechJobSettings")
    {
        this.mainWindow = mainWindow;
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
        var scale = ImGuiHelpers.GlobalScale;
        Size = new Vector2(540, 620) * scale;
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(440, 300) * scale,
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public override void OnClose() => editor.Close();

    public override void Draw()
    {
        if (mainWindow.SelectedScenario is not { } scenario || Plugin.ObjectTable.LocalPlayer == null)
        {
            ImGui.TextWrapped("Equip a supported job and select a scenario.");
            return;
        }

        var job = PlayerJob.Current;
        var actualLevel = (int)Plugin.PlayerState.Level;
        var territory = Plugin.DataManager.GetExcelSheet<TerritoryType>();
        var sync = territory.TryGetRow(scenario.Phase.Zone.TerritoryId, out var row)
            && row.ContentFinderCondition.IsValid ? row.ContentFinderCondition.Value.ClassJobLevelSync : 0;
        var level = CombatStartingRules.ScenarioLevel(actualLevel, sync);
        ImGui.TextUnformatted($"{job} (Lv. {level})");
        if (!Natives.UserActions.Enabled)
            ImGui.TextDisabled("Enable Resolve your own actions to apply a preset.");

        if (level is not (70 or 80 or 90 or 100) || CombatStartingRules.ForJob(job) is not { } rules)
        {
            ImGui.TextWrapped("Starting presets are available for Warrior, Paladin, Reaper, Machinist, Viper, Black Mage, White Mage, Sage, Bard, Scholar, Astrologian, Summoner and Dancer at levels 70, 80, 90 and 100.");
            return;
        }

        if (job == JobId.Sage && level >= 66)
        {
            var unlimited = Plugin.Config.UnlimitedToxikon;
            if (ImGui.Checkbox("Unlimited Toxikon", ref unlimited))
            {
                Plugin.Config.UnlimitedToxikon = unlimited;
                Plugin.Config.Save();
            }
            JobPresetHelp.Tooltip("Toxicon does not consume Addersting. This option compensates for incomplete simulation of shield consumption from Eukrasian Diagnosis and Eukrasian Prognosis.");
        }

        var maxMp = (int)Natives.BattleCharas.LocalPlayer.MaxMana;
        if (maxMp <= 0) maxMp = 10000;
        var jobs = Plugin.Config.CombatStartingPresets;
        if (!jobs.TryGetValue(job, out var levels)) jobs[job] = levels = new();
        if (!levels.TryGetValue(level, out var presets)) levels[level] = presets = new();
        editor.Draw(presets, () => new CombatStartingState(), draft => Edit(draft, rules, level, maxMp));
    }

    private static CombatStartingState Edit(CombatStartingState draft, CombatStartingRules rules, int level, int maxMp)
    {
        ImGui.SetNextItemWidth(160 * ImGuiHelpers.GlobalScale);
        foreach (var rule in rules.Resources.Where(rule => rule.Level <= level))
        {
            var value = draft.Resources.GetValueOrDefault(rule.Key, rule.Key == StartingResource.Mp ? maxMp : rule.Default);
            var min = rule.Min;
            var format = rule.Key is StartingResource.ConfiteorTime or StartingResource.MachinistSummonSeconds ? "%d s" : "%d";
            if (rule.Key is StartingResource.FaerieSummoned or StartingResource.SmnCarbuncle or StartingResource.SmnRuby or StartingResource.SmnTopaz or StartingResource.SmnEmerald)
            {
                var summoned = value > 0;
                ImGui.Checkbox(rule.NameAt(level), ref summoned);
                JobPresetHelp.Tooltip(JobPresetHelp.Resource(rule.Key));
                draft.Resources[rule.Key] = summoned ? 1 : 0;
                continue;
            }
            var choices = rule.Key switch
            {
                StartingResource.SmnOpening => new[] { "Default", "Bahamut", "Phoenix", "Solar Bahamut", "Second Solar Bahamut" },
                StartingResource.SmnElement => new[] { "None", "Fire", "Earth", "Wind" },
                StartingResource.DancerPartner => new[] { "None", "Main tank", "Off tank", "Regen healer", "Shield healer", "Melee 1", "Melee 2", "Physical ranged", "Caster" },
                StartingResource.DancerDance => new[] { "None", "Standard Step", "Technical Step" },
                _ => null,
            };
            if (choices != null)
            {
                var max = Math.Min(choices.Length - 1, rule.MaxAt(level, maxMp));
                value = Math.Clamp(value, 0, max);
                if (ImGui.BeginCombo(rule.NameAt(level), choices[value]))
                {
                    for (var i = 0; i <= max; i++)
                        if (ImGui.Selectable(choices[i], value == i)) value = i;
                    ImGui.EndCombo();
                }
                JobPresetHelp.Tooltip(JobPresetHelp.Resource(rule.Key));
                draft.Resources[rule.Key] = value;
                continue;
            }
            draft.Resources[rule.Key] = Slider(rule.NameAt(level), value, rule.MaxAt(level, maxMp),
                JobPresetHelp.Resource(rule.Key), format, min);
        }

        var cooldownsOpen = ImGui.CollapsingHeader("Cooldowns");
        JobPresetHelp.Tooltip("Set which actions are ready and how far along their recasts are at the start.");
        if (cooldownsOpen)
        {
            foreach (var rule in rules.Recasts.Where(rule => rule.Level <= level))
            {
                ImGui.PushID((int)rule.Action);
                var max = rule.ChargesAt(level);
                var recharge = rule.RechargeAt(level);
                var label = rule.NameAt(level);
                var value = rule.Normalize(draft.Recasts.GetValueOrDefault(rule.Action, new(max, 0)), level);
                if (max > 1)
                {
                    var charges = Slider($"{label} charges", value.Available, max,
                        $"Number of {label} charges usable immediately.");
                    var next = charges == max ? 0 : value.Available == max ? recharge : value.SecondsToNext;
                    next = Cooldown($"{label} next charge", next, recharge,
                        "Seconds until another charge becomes available. Zero starts with all charges ready.");
                    draft.Recasts[rule.Action] = next == 0 ? new(max, 0) : new(Math.Min(charges, max - 1), next);
                }
                else
                {
                    var remaining = Cooldown(label, value.SecondsToNext, recharge);
                    draft.Recasts[rule.Action] = new(remaining == 0 ? 1 : 0, remaining);
                }
                ImGui.PopID();
            }
        }

        var buffsOpen = ImGui.CollapsingHeader("Carry-in buffs");
        JobPresetHelp.Tooltip("Start with status effects already active before this part of the fight.");
        if (buffsOpen)
        {
            foreach (var rule in rules.Statuses.Where(rule => rule.Level <= level))
            {
                ImGui.PushID(rule.Id);
                var value = draft.Statuses.GetValueOrDefault(rule.Id);
                if (rule.Duration == 0)
                {
                    var active = value.Stacks > 0;
                    ImGui.Checkbox(rule.Name, ref active);
                    JobPresetHelp.Tooltip(JobPresetHelp.Buff(rule));
                    draft.Statuses[rule.Id] = new(0, active ? 1 : 0);
                }
                else
                {
                    var seconds = Slider(rule.Name, value.Remaining, rule.Duration, JobPresetHelp.Buff(rule),
                        value.Remaining == 0 ? "Inactive" : "%d s");
                    var stacks = rule.MaxStacks == 0 || seconds == 0 ? 0 :
                        Slider($"{rule.Name} stacks", value.Stacks == 0 ? rule.MaxStacks : value.Stacks,
                            rule.MaxStacks, JobPresetHelp.BuffStacks(rule), min: 1);
                    draft.Statuses[rule.Id] = new(seconds, stacks);
                }
                ImGui.PopID();
            }
        }

        var combos = rules.Combos.Where(rule => rule.Level <= level).ToArray();
        if (combos.Length > 0)
        {
            var comboOpen = ImGui.CollapsingHeader("Carry-in combo");
            JobPresetHelp.Tooltip("Start partway through a basic weaponskill combo.");
            if (comboOpen)
            {
                var optionsOpen = ImGui.BeginCombo("While combo is active",
                    combos.FirstOrDefault(rule => rule.Action == draft.ComboAction).Name ?? "None");
                JobPresetHelp.Tooltip("Choose the last completed weaponskill so you can start with its combo follow-up.");
                if (optionsOpen)
                {
                    if (ImGui.Selectable("None", draft.ComboAction == 0)) draft.ComboAction = 0;
                    foreach (var rule in combos)
                        if (ImGui.Selectable(rule.Name, draft.ComboAction == rule.Action)) draft.ComboAction = rule.Action;
                    ImGui.EndCombo();
                }
                draft.ComboTime = draft.ComboAction == 0 ? 0 : Slider("Combo time remaining",
                    draft.ComboTime > 0 ? draft.ComboTime : 30, 30, "Seconds left to continue the basic combo.", "%d s", 1);
            }
        }
        return draft;
    }

    private static int Cooldown(string label, int value, int max, string? tooltip = null)
        => Slider(label, value, max, tooltip ?? $"Seconds until {label} is ready. Zero makes it usable immediately.",
            value == 0 ? "Not on cooldown" : "%d s");

    private static int Slider(string label, int value, int max, string tooltip, string format = "%d", int min = 0)
    {
        value = Math.Clamp(value, min, max);
        ImGui.SetNextItemWidth(160 * ImGuiHelpers.GlobalScale);
        ImGui.SliderInt(label, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp);
        JobPresetHelp.Tooltip(tooltip);
        return value;
    }
}
