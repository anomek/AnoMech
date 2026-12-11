using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// A scenario's rolls, declared as its public static readonly Roll fields. Derive as
// `sealed class XRolls : RollsDefinition<XRolls>`; the class is never
// instantiated, it only names the scenario's Rolls<> type.
public abstract class RollsDefinition<TSelf> where TSelf : RollsDefinition<TSelf>
{
    // In declaration order, which is also the order they are drawn in.
    public static readonly IReadOnlyList<Roll> All =
        typeof(TSelf).GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => f.IsInitOnly && typeof(Roll).IsAssignableFrom(f.FieldType))
                     .OrderBy(f => f.MetadataToken)
                     .Select(f => (Roll)f.GetValue(null)!)
                     .ToList();

    public static Rolls<TSelf> Draw(Rng rng, RollPins pins, PartyRole player) => new(Roll.DrawAll(All, rng, pins, player));
}
