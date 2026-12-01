using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Fru.P2LightRampant;

// The ring a strat pre-positions for the chains, when it isn't the NA conga: clockwise, from the seat
// it counts towers from. The state numbers the loop slots in that order; the chains themselves follow
// wherever the players stand.
public interface IFruP2LightRampantChainRing
{
    IReadOnlyList<PartyRole> ClockwiseRing { get; }
}
