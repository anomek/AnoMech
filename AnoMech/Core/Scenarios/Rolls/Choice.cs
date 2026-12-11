using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Scenarios.Rolls;

// One of a fixed set of values, drawn uniformly.
public sealed class Choice<T> : Roll<T> where T : notnull
{
    public IReadOnlyList<T> Values { get; }
    public IReadOnlyList<string> ValueLabels { get; }

    private readonly IReadOnlyList<object> boxedValues;

    internal Choice(IReadOnlyList<T> values, string? label = null, IReadOnlyList<string>? valueLabels = null) : base(label)
    {
        if (values.Count == 0)
            throw new ArgumentException("A roll needs at least one value.");
        if (values.Distinct().Count() != values.Count)
            throw new ArgumentException($"A roll's values must be distinct: {string.Join(", ", values)}.");
        if (valueLabels != null && valueLabels.Count != values.Count)
            throw new ArgumentException($"{label}: {valueLabels.Count} labels for {values.Count} values.");
        Values = values;
        ValueLabels = valueLabels ?? values.Select(RollLabels.Of).ToList();
        boxedValues = values.Cast<object>().ToList();
    }

    // Gives the roll a settings row. Without value labels the roll keeps the ones it has.
    public Choice<T> Ui(string label, params string[] valueLabels)
        => new(Values, label, valueLabels.Length == 0 ? ValueLabels : valueLabels);

    internal override IReadOnlyList<object> Options => boxedValues;
    internal override IReadOnlyList<string> OptionLabels => ValueLabels;

    internal override object Draw(RollContext context)
        => context.Pins.Value(this) ?? boxedValues[context.Rng.Next(boxedValues.Count)];
}
