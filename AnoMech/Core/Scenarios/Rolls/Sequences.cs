using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Scenarios.Rolls;

// `count` rolls of the same choice, each drawn on its own. Pinned whole, from tests only.
public sealed class Repeated<T> : Roll<IReadOnlyList<T>> where T : notnull
{
    private readonly int count;
    private readonly Choice<T> each;

    internal Repeated(int count, Choice<T> each) : base(null)
    {
        this.count = count;
        this.each = each;
    }

    internal override IReadOnlyList<object> Options => [];
    internal override IReadOnlyList<string> OptionLabels => [];

    internal override bool Accepts(object value)
        => value is IReadOnlyList<T> list && list.Count == count && list.All(each.Values.Contains);

    internal override object Draw(RollContext context)
        => context.Pins.Value(this) ?? Enumerable.Range(0, count).Select(_ => each.Values[context.Rng.Next(each.Values.Count)]).ToList();
}

// The same items every run, in a random order. Pinned whole, from tests only.
public sealed class Shuffled<T> : Roll<IReadOnlyList<T>> where T : notnull
{
    private readonly IReadOnlyList<T> items;

    internal Shuffled(IReadOnlyList<T> items) : base(null) => this.items = items;

    internal override IReadOnlyList<object> Options => [];
    internal override IReadOnlyList<string> OptionLabels => [];

    internal override bool Accepts(object value)
        => value is IReadOnlyList<T> list && list.OrderBy(Key).SequenceEqual(items.OrderBy(Key));

    private static string Key(T item) => item.ToString() ?? "";

    internal override object Draw(RollContext context)
        => context.Pins.Value(this) ?? context.Rng.Shuffle(items);
}
