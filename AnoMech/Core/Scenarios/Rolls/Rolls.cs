using System;
using System.Collections.Generic;

namespace AnoMech.Core.Scenarios.Rolls;

// A run's drawn values without knowing whose, for diagnostics.
internal interface IDrawnRolls
{
    object Value(Roll roll);
}

// One run's rolled values, read by the roll that produced them.
public sealed class Rolls<TDefinition> : IDrawnRolls
{
    private readonly IReadOnlyDictionary<Roll, object> values;

    internal Rolls(IReadOnlyDictionary<Roll, object> values) => this.values = values;

    public T Get<T>(Roll<T> roll) where T : notnull
        => values.TryGetValue(roll, out var value)
               ? (T)value
               : throw new ArgumentException($"{roll.Label ?? "This roll"} is not one of {typeof(TDefinition).Name}'s.");

    object IDrawnRolls.Value(Roll roll) => values[roll];
}
