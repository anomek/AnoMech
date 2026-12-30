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
        StartingResource.RattlingCoils => "Coils available for Uncoiled Fury; capacity depends on synced level.",
        StartingResource.SerpentOffering => "Offerings available for Reawaken.",
        StartingResource.AnguineTribute => "Remaining generation steps; pair with Reawakened carry-in duration.",
        StartingResource.ElementStance => "Negative values are Umbral Ice, positive values Astral Fire; zero is neutral.",
        StartingResource.UmbralHearts => "Hearts available to reduce Astral Fire spell costs.",
        StartingResource.AstralSoul => "Astral Soul stacks for Flare Star; cleared outside Astral Fire.",
        StartingResource.Paradox => "1 enables Paradox while in an elemental stance.",
        StartingResource.Polyglot => "Crystals available for Foul or Xenoglossy.",
        StartingResource.EnochianProgress => "Seconds of progress toward the next Polyglot.",
        StartingResource.Lilies => "Lilies for Afflatus healing spells.",
        StartingResource.BloodLily => "Blood Lily nourishment; three enables Afflatus Misery.",
        StartingResource.LilyProgress => "Seconds toward the next Lily; paused outside combat.",
        StartingResource.Addersgall => "Addersgall stacks available for healing abilities.",
        StartingResource.Addersting => "Addersting stacks available for Toxikon.",
        StartingResource.AddersgallProgress => "Seconds toward the next Addersgall.",
        StartingResource.KardiaTarget => "0: none; 1: self; 2-9: MT, OT, H1, H2, M1, M2, R1, R2. Unavailable slots fall back to self.",
        StartingResource.BardSong => "Select the starting song. A positive remaining time is required.",
        StartingResource.BardSongSeconds => "Remaining duration of the selected song.",
        StartingResource.BardRepertoire => "Minuet supports up to three, Paeon up to four; Ballad has no stored repertoire.",
        StartingResource.BardSoulVoice => "Soul Voice available for Apex Arrow.",
        StartingResource.BardCoda => "Add the values of held codas: Ballad 1, Paeon 2, Minuet 4. Zero means none.",
        StartingResource.Aetherflow => "Aetherflow stacks available for healing abilities and Energy Drain.",
        StartingResource.FaerieGauge => "Faerie Gauge available for Fey Union.",
        StartingResource.DancerFeathers => "Starting Fourfold Feathers.",
        StartingResource.DancerEsprit => "Starting Esprit, available from level 76.",
        StartingResource.DancerPartner => "Party role slot to receive Closed Position; zero starts without a partner.",
        StartingResource.DancerDance => "Seed a Standard or Technical dance in progress.",
        StartingResource.DancerProgress => "Correct steps already completed. Capped by the selected dance.",
        StartingResource.DancerDanceSeconds => "Remaining time in the seeded dance.",
        StartingResource.SmnCarbuncle => "Starts with a simulated Carbuncle summoned. Uncheck to practise summoning it yourself.",
        StartingResource.SmnOpening => "Select the next demi-summon, or the active demi if trance time is positive.",
        StartingResource.SmnTranceSeconds => "Positive time starts inside the selected demi phase.",
        StartingResource.SmnAttunement => "Remaining elemental casts; Ifrit is capped at two, Titan and Garuda at four.",
        StartingResource.SmnAttunementSeconds => "Remaining time to use the selected elemental attunement.",
        StartingResource.SmnRuby or StartingResource.SmnTopaz or StartingResource.SmnEmerald => "Available elemental summon. The current attunement consumes its gem.",
        StartingResource.SmnElement => "Choose the current element; positive stacks and remaining time are required.",
        StartingResource.SmnAetherflow => "Starting Aetherflow stacks for Fester, Painflare or Necrotize.",
        StartingResource.FaerieSummoned => "Starts with a simulated Eos summoned. Uncheck to practise summoning it yourself.",
        StartingResource.AstNextDraw => "Select the next draw; any held cards belong to the opposite hand.",
        StartingResource.AstCardMask => "Add the values of held card slots: Play I=1, II=2, III=4, Minor Arcana=8. Zero is empty; fifteen is full.",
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
