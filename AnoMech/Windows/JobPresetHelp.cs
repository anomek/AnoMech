using AnoMech.Core.UserActions;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

internal static class JobPresetHelp
{
    internal static void Tooltip(string text)
    {
        if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) return;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 360f * ImGuiHelpers.GlobalScale);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    internal static string Resource(StartingResource key) => key switch
    {
        StartingResource.Mp => "MP available when the scenario starts.",
        StartingResource.Beast => "Beast Gauge available for Warrior gauge spenders.",
        StartingResource.Oath => "Oath Gauge available for Sheltron, Intervention or Cover.",
        StartingResource.ConfiteorStep => "0: no chain. 1: next is Blade of Faith. 2: next is Blade of Truth. 3: next is Blade of Valor. Steps 1-3 require a positive chain time and clear Confiteor Ready. Set Requiescat separately.",
        StartingResource.ConfiteorTime => "Seconds left to press the next blade. Zero clears the chain. Requiescat and the basic weaponskill combo have separate timers.",
        StartingResource.Soul => "Soul Gauge available for Blood Stalk or Gluttony.",
        StartingResource.Shroud => "Shroud Gauge available for Enshroud.",
        StartingResource.LemureShroud => "Remaining Lemure Shroud stacks. Set Enshrouded under Carry-in buffs as well.",
        StartingResource.VoidShroud => "Void Shroud for Lemure's Slice or Scythe. Capped at five minus remaining Lemure Shroud; cleared outside Enshroud.",
        StartingResource.Heat => "Heat Gauge available to spend on Hypercharge.",
        StartingResource.Battery => "Battery Gauge available for a new Rook or Queen deployment.",
        StartingResource.MachinistSummonSeconds => "Seconds left on a previously deployed Rook or Queen. Zero starts without a summon.",
        StartingResource.MachinistSummonBattery => "Battery spent deploying the active summon, separate from the current Battery Gauge. Applies only if summon time is positive.",
        _ => "Amount available when the scenario starts.",
    };

    internal static string Buff(StartingStatusRule rule)
    {
        var effect = rule.Id switch
        {
            91 or 79 => "Starts with tank stance on.",
            2677 => "Carries in Warrior's damage buff.",
            1897 => "Enables the upgraded Beast Gauge spender.",
            1177 => "Remaining free Beast Gauge spender stacks.",
            2663 => "Control and forced-movement immunity from Inner Release.",
            3833 => "Progress toward Wrathful; Wrathful takes precedence.",
            3901 => "Enables Primal Wrath; takes precedence over Burgeoning Fury.",
            2624 => "Enables Primal Rend.",
            3834 => "Enables Primal Ruination after Primal Rend.",
            2681 => "Carries in Equilibrium's regeneration status (unlocked at level 84).",
            2673 => "Empowers the next Holy Spirit or Holy Circle and makes it instant.",
            76 => "Carries in Fight or Flight.",
            3847 => "Enables Goring Blade.",
            1902 or 3827 or 3828 => "Enables the corresponding Atonement chain follow-up. The furthest selected step takes precedence.",
            1368 => "Unspent Requiescat stacks. Divine Might is consumed first by Holy Spirit or Holy Circle.",
            3019 => "Enables Confiteor when no blade chain is active.",
            3831 => "Enables Blade of Honor after Blade of Valor.",
            2594 => "Starts with Soulsow prepared for Harvest Moon.",
            2587 => "Soul Reaver stacks for its follow-up weaponskills; Executioner takes precedence.",
            3858 => "Executioner stacks for its follow-ups; takes precedence over Soul Reaver.",
            2588 => "Carries in Enhanced Gibbet.",
            2589 => "Carries in Enhanced Gallows.",
            2592 => "Immortal Sacrifice stacks for Plentiful Harvest.",
            2601 => "Waiting period before Plentiful Harvest.",
            3905 => "Allows Enshroud without spending Shroud Gauge.",
            3859 => "Communio converts Perfectio Occulta into Perfectio Parata.",
            3860 => "Enables Perfectio after Communio; cleared when starting inside Enshroud.",
            2845 => "Makes the next Harpe instant and refunds shared dash recast.",
            2593 => "Starts inside Enshroud when at least one Lemure Shroud stack is selected.",
            2590 => "Carries in Enhanced Void Reaping during Enshroud.",
            2591 => "Carries in Enhanced Cross Reaping during Enshroud.",
            3857 => "Enables Sacrificium during Enshroud.",
            851 => "Guaranteed critical direct hit for the next eligible weaponskill.",
            3864 => "Allows Hypercharge without spending Heat.",
            2688 => "Remaining Overheated stacks for eligible weaponskills.",
            3865 => "Enables Excavator after Chain Saw.",
            3866 => "Enables Full Metal Field.",
            1205 => "Starts with Flamethrower channeling. Movement or another action ends it.",
            _ => rule.Name,
        };
        return effect + (rule.Duration == 0 ? "\nEnable to start with this effect active."
            : "\nSet seconds remaining at the start; zero is inactive.");
    }

    internal static string BuffStacks(StartingStatusRule rule) => rule.Id == 1368
        ? "Requiescat stacks left: typically 4 before Confiteor, 3 after Confiteor, 2 after Faith, 1 after Truth."
        : $"Number of {rule.Name} stacks remaining when the scenario begins.";
}
