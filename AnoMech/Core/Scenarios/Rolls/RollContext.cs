using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// What one roll can see while a run's rolls are drawn, in declaration order.
internal sealed class RollContext(Rng rng, RollPins pins, PartyRole player, IReadOnlyList<Roll> all, IReadOnlyDictionary<Roll, object> drawn)
{
    public Rng Rng => rng;
    public RollPins Pins => pins;
    public PartyRole Player => player;

    // The card `role` holds in an assignment drawn earlier; null for none.
    public object? Held(IAssignment assignment, PartyRole role)
        => drawn.TryGetValue((Roll)assignment, out var value)
               ? ((IAssigned)value).CardOf(role)
               : throw new InvalidOperationException($"{((Roll)assignment).Label ?? "An assignment"} is referred to before it is declared.");

    // What later rolls' pins need from `assignment`: a member pinned to a card there must satisfy,
    // here, the relations of one of that card's copies. A copy with no relation back here asks nothing.
    public IReadOnlyList<(PartyRole Role, IReadOnlyList<IReadOnlyList<Relation>> Copies)> Demands(IAssignment assignment)
        => all.OfType<IAssignment>()
              .SelectMany(later => pins.Seats((Roll)later, player)
                                       .Where(seat => seat.Value != RollPins.NoCard)
                                       .Select(seat => (Role: seat.Key,
                                                        Copies: (IReadOnlyList<IReadOnlyList<Relation>>)later
                                                            .RelationsOf(seat.Value)
                                                            .Select(copy => (IReadOnlyList<Relation>)copy.Where(relation => relation.Other == assignment).ToList())
                                                            .ToList())))
              .Where(demand => demand.Copies.All(copy => copy.Count > 0))
              .ToList();
}
