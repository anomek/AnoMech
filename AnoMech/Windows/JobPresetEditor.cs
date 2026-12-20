using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.UserActions;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Windows;

internal sealed class JobPresetEditor
{
    private static readonly JobId[] Jobs = [JobId.Warrior, JobId.Paladin, JobId.Reaper, JobId.Machinist];
    private static readonly int[] Levels = [70, 80, 90, 100];
    private JobId job = JobId.Warrior;
    private int level = 100;
    private string name = "";
    private CombatStartingState draft = new();
    private StartingStatePresets<CombatStartingState>? current;

    internal void Draw()
    {
        if (!ImGui.CollapsingHeader("Job starting presets")) return;
        if (ImGui.BeginCombo("Job", job.ToString()))
        {
            foreach (var candidate in Jobs) if (ImGui.Selectable(candidate.ToString(), job == candidate)) job = candidate;
            ImGui.EndCombo();
        }
        if (ImGui.BeginCombo("Synced level", level.ToString()))
        {
            foreach (var candidate in Levels) if (ImGui.Selectable(candidate.ToString(), level == candidate)) level = candidate;
            ImGui.EndCombo();
        }
        var config = Plugin.Config;
        if (!config.CombatStartingPresets.TryGetValue(job, out var byLevel))
            config.CombatStartingPresets[job] = byLevel = [];
        if (!byLevel.TryGetValue(level, out var presets)) byLevel[level] = presets = new();
        void Load()
        {
            draft = presets.Active?.Copy() ?? new();
            name = presets.Active == null ? "" : presets.Selected;
        }
        if (!ReferenceEquals(current, presets)) { current = presets; Load(); }
        if (ImGui.BeginCombo("Preset", presets.Active == null ? "Default" : presets.Selected))
        {
            if (ImGui.Selectable("Default", presets.Active == null)) { presets.Selected = ""; Load(); config.Save(); }
            foreach (var key in presets.Presets.Keys.OrderBy(k => k))
                if (ImGui.Selectable(key, key == presets.Selected)) { presets.Selected = key; Load(); config.Save(); }
            ImGui.EndCombo();
        }
        ImGui.InputText("Preset name", ref name, 65);
        var keyName = name.Trim();
        ImGui.BeginDisabled(keyName.Length == 0 || keyName.Equals("Default", StringComparison.OrdinalIgnoreCase));
        if (ImGui.Button("Save preset"))
        {
            presets.Presets[keyName] = draft.Copy(); presets.Selected = keyName; config.Save();
        }
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Reset edits")) Load();
        ImGui.SameLine();
        ImGui.BeginDisabled(presets.Active == null);
        if (ImGui.Button("Delete selected preset")) ImGui.OpenPopup("Confirm deletion");
        ImGui.EndDisabled();
        if (ImGui.BeginPopup("Confirm deletion"))
        {
            ImGui.TextUnformatted($"Delete {presets.Selected}?");
            if (ImGui.Button("Delete"))
            {
                presets.Presets.Remove(presets.Selected); presets.Selected = ""; Load(); config.Save();
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel")) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }
        ImGui.TextWrapped("Saved settings apply on the next pull at the selected job and level.");
        if (CombatStartingRules.ForJob(job) is not { } rules) return;
        if (ImGui.BeginChild("Job preset fields", new Vector2(0, 320)))
        {
            foreach (var rule in rules.Resources.Where(x => x.Level <= level))
            {
                var max = rule.Key == StartingResource.MachinistSummonSeconds && level < 80 ? 10 : rule.Max;
                var value = draft.Resources.GetValueOrDefault(rule.Key, rule.Key == StartingResource.Mp ? 10000 : rule.Default);
                if (ImGui.InputInt(rule.Name, ref value))
                    draft.Resources[rule.Key] = Math.Clamp(value, 0, max);
            }
            foreach (var rule in rules.Statuses.Where(x => x.Level <= level))
            {
                ImGui.PushID(rule.Id);
                var value = draft.Statuses.GetValueOrDefault(rule.Id);
                if (rule.Duration == 0)
                {
                    var enabled = value.Stacks > 0;
                    if (ImGui.Checkbox(rule.Name, ref enabled)) draft.Statuses[rule.Id] = new(0, enabled ? 1 : 0);
                }
                else
                {
                    var seconds = value.Remaining;
                    var stacks = value.Stacks;
                    if (ImGui.InputInt(rule.Name + " (s)", ref seconds))
                        draft.Statuses[rule.Id] = new(Math.Clamp(seconds, 0, rule.Duration), rule.MaxStacks > 0 ? Math.Max(1, stacks) : 0);
                    if (rule.MaxStacks > 0 && ImGui.InputInt("Stacks", ref stacks))
                        draft.Statuses[rule.Id] = new(Math.Clamp(seconds, 0, rule.Duration), Math.Clamp(stacks, 0, rule.MaxStacks));
                }
                ImGui.PopID();
            }
            foreach (var rule in rules.Recasts.Where(x => x.Level <= level))
            {
                ImGui.PushID((int)rule.Action);
                ImGui.TextUnformatted(rule.Name);
                var value = draft.Recasts.GetValueOrDefault(rule.Action, new(rule.ChargesAt(level), 0));
                var available = value.Available; var seconds = value.SecondsToNext;
                var changed = ImGui.InputInt("Available charges", ref available);
                changed |= ImGui.InputInt("Seconds to next charge", ref seconds);
                if (changed) draft.Recasts[rule.Action] = rule.Normalize(new(available, seconds), level);
                ImGui.PopID();
            }
            if (ImGui.BeginCombo("Combo", rules.Combos.FirstOrDefault(x => x.Action == draft.ComboAction).Name ?? "None"))
            {
                if (ImGui.Selectable("None", draft.ComboAction == 0)) { draft.ComboAction = 0; draft.ComboTime = 0; }
                foreach (var rule in rules.Combos.Where(x => x.Level <= level))
                    if (ImGui.Selectable(rule.Name, draft.ComboAction == rule.Action)) { draft.ComboAction = rule.Action; draft.ComboTime = 30; }
                ImGui.EndCombo();
            }
            if (draft.ComboAction != 0)
            {
                var time = draft.ComboTime;
                if (ImGui.InputInt("Combo remaining (s)", ref time)) draft.ComboTime = Math.Clamp(time, 1, 30);
            }
        }
        ImGui.EndChild();
    }
}
