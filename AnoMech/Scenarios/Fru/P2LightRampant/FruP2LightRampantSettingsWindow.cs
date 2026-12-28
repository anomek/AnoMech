using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Windows.ScenarioSettings;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

public sealed class FruP2LightRampantSettingsWindow
{
    public FruP2LightRampantStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own pick sits in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button("Auto")) ResetAll();
        if (SettingsGrid.Begin("##frup2lightrampant"))
        {
            if (solo) DrawDuty();
            DrawHammerBaits();
            DrawOrbs();
            DrawBanish();
            SettingsGrid.End();
        }
        if (solo) SettingsGrid.ConflictRows(Overrides.Validate());
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button("Auto")) Overrides.Duty.Clear();
        if (SettingsGrid.Begin("##frup2lightrampantplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##lrseat", editingSeat);
            DrawDuty();
            SettingsGrid.ForcedRecapRow("Duties set:", Overrides.Duty);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    // Solo's own pick only: a host's seat assignments are kept apart.
    private void ResetAll()
    {
        Overrides.NorthOrbsFirst = null;
        Overrides.Pairs = null;
        Overrides.HammerBaits = null;
        Overrides.Duty.Mine = null;
    }

    private void DrawDuty()
    {
        var v = Overrides.Duty.Effective(editingSeat);
        SettingsGrid.PlayerRow("duty:");
        if (ImGui.RadioButton("Auto##lrduty", v == null)) Overrides.Duty.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton("Tether##lrduty", v == LightRampantDuty.Tether)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Tether);
        ImGui.SameLine();
        if (ImGui.RadioButton("Bait##lrduty", v == LightRampantDuty.Bait)) Overrides.Duty.Set(editingSeat, LightRampantDuty.Bait);
    }

    private void DrawHammerBaits()
    {
        var picked = Overrides.HammerBaits ?? [];
        SettingsGrid.Row("Hammer baits:");
        foreach (var role in PerRole.All)
        {
            var on = picked.Contains(role);
            if (role != PerRole.All[0]) ImGui.SameLine();
            ImGui.BeginDisabled(!on && picked.Length >= 2);
            if (ImGui.Checkbox($"{SettingsGrid.RoleLabel(role)}##lrbait", ref on))
                Overrides.HammerBaits = Toggled(picked, role, on);
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                ImGui.SetTooltip("Up to two seats who get the Luminous Hammer baits; open picks are rolled.");
            ImGui.EndDisabled();
        }
    }

    private static PartyRole[]? Toggled(PartyRole[] picked, PartyRole role, bool on)
    {
        var next = (on ? picked.Append(role) : picked.Where(r => r != role)).OrderBy(r => (int)r).ToArray();
        return next.Length > 0 ? next : null;
    }

    private void DrawOrbs()
    {
        var v = Overrides.NorthOrbsFirst;
        SettingsGrid.Row("First orbs:");
        if (ImGui.RadioButton("Auto##lrorbs", v == null)) Overrides.NorthOrbsFirst = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("North##lrorbs", v == true)) Overrides.NorthOrbsFirst = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("South##lrorbs", v == false)) Overrides.NorthOrbsFirst = false;
    }

    private void DrawBanish()
    {
        var v = Overrides.Pairs;
        SettingsGrid.Row("Banish III:");
        if (ImGui.RadioButton("Auto##lrbanish", v == null)) Overrides.Pairs = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Pairs##lrbanish", v == true)) Overrides.Pairs = true;
        ImGui.SameLine();
        if (ImGui.RadioButton("Spread##lrbanish", v == false)) Overrides.Pairs = false;
    }
}
