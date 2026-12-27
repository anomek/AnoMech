using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Scenarios.PlaystationMarker;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top;

// Party Synergy's and Sigma's symbol pairs: the two holders of a symbol share a glitch tether.
public sealed class GlitchPairs(SimWorld world, Assigned<PlaystationMarker> symbols, GlitchType glitch)
{
    // Lineup rows, front to back.
    public static readonly PlaystationMarker[] Rows = [Cross, Square, Circle, Triangle];

    // 0-1 cross, 2-3 square, 4-5 circle, 6-7 triangle.
    public static IReadOnlyList<PartyRole> Order(Assigned<PlaystationMarker> symbols) => symbols.HoldersInOrder(Rows);

    public void MarkSymbols()
    {
        foreach (var (role, marker) in symbols)
            world.Party.Living(role)?.AttachLockonVfx(marker.Lockon(LockonId.PlaystationO));
    }

    public void Tether(float duration)
    {
        foreach (var marker in Rows)
            if (symbols.Holders(marker) is [var a, var b])
                world.Tether(world.Party.Living(a), world.Party.Living(b), TetherId.Glitch, duration, debuffStatusId: glitch.StatusId)
                     .SetConditionalStatus(StatusId.VulnerabilityUp, glitch.Condition);
    }
}
