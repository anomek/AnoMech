using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

public enum LightRampantDuty { Tether, Bait }

// User-forced rolls for FruP2LightRampantState; null leaves a field randomized.
public sealed class FruP2LightRampantStateOverrides
{
    public bool? NorthOrbsFirst { get; set; }
    public bool? Pairs { get; set; }
    public bool? SupportPairs { get; set; }
    // The four who start with a Lightsteeped stack.
    public IReadOnlyList<PartyRole>? InitiallySteeped { get; set; }
    // Link 0-5 of the chain loop, counted in the order the chains go on, whose two ends take Powerful Light.
    public int? WeightSlot { get; set; }
    // The hammer baiter whose nearest unmarked player the chain loop starts from.
    public PartyRole? ChainStartsBeside { get; set; }

    // Bait = one of the two Luminous Hammer baiters; Tether = one of the six chained.
    public PerRoleSetting<LightRampantDuty> Duty { get; set; } = new();

    // Up to two seats forced onto the Luminous Hammer baits; any left open are rolled. Wins over a
    // solo player's own Duty, whose seat isn't known until the run starts.
    public PartyRole[]? HammerBaits { get; set; }

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        var forced = HammerBaits ?? [];
        if (!PerRole.SeatsActive)
        {
            conflicts.AtMost(2, forced.Distinct().ToList(), "a Luminous Hammer bait");
            return conflicts;
        }
        conflicts.AtMost(2, PerRole.All.Where(r => Duty[r] == LightRampantDuty.Bait || forced.Contains(r)).ToList(), "a Luminous Hammer bait");
        var tetheredButPicked = PerRole.All.Where(r => Duty[r] == LightRampantDuty.Tether && forced.Contains(r)).ToList();
        if (tetheredButPicked.Count > 0)
            conflicts.Add($"{SettingsConflicts.Seats(tetheredButPicked)} set to Tether but picked as a Luminous Hammer bait.");
        conflicts.AtMost(6, PerRole.All.Where(r => Duty[r] == LightRampantDuty.Tether).ToList(), "a tether");
        return conflicts;
    }
}
