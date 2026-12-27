using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// One random choice a scenario makes when a run starts. Immutable; what is forced for a run lives
// in RollPins.
public abstract class Roll
{
    // Null: no settings row, pinnable from tests only.
    public string? Label { get; }

    private protected Roll(string? label) => Label = label;

    // What the settings row offers; picking one pins it (for an assignment: the player's own card).
    internal abstract IReadOnlyList<object> Options { get; }
    internal abstract IReadOnlyList<string> OptionLabels { get; }

    internal abstract object Draw(RollContext context);

    // Whether a pin may force `value`.
    internal virtual bool Accepts(object value) => Options.Contains(value);

    internal static IReadOnlyDictionary<Roll, object> DrawAll(IReadOnlyList<Roll> all, Rng rng, RollPins pins, PartyRole player)
    {
        var drawn = new Dictionary<Roll, object>();
        var context = new RollContext(rng, pins, player, all, drawn);
        foreach (var roll in all) drawn[roll] = roll.Draw(context);
        return drawn;
    }

    // Whether the pins leave any deal. Dealing is random and a pinned seat can still corner a later
    // card by chance, so a few deals are tried before calling it impossible.
    internal static bool CanDraw(IReadOnlyList<Roll> all, RollPins pins, PartyRole player)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            try
            {
                DrawAll(all, new Rng(seed), pins, player);
                return true;
            }
            catch (InvalidOperationException) { }
        }
        return false;
    }

    public static Choice<T> OneOf<T>(params T[] values) where T : notnull => new(values);

    // Every member of an enum, or every public static readonly instance a type declares
    // (DiamondDustKick.Axe, .Scythe), in declaration order.
    public static Choice<T> AnyOf<T>() where T : notnull
    {
        if (typeof(T).IsEnum) return new(Enum.GetValues(typeof(T)).Cast<T>().ToList());
        return new(typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static)
                            .Where(f => f.IsInitOnly && f.FieldType == typeof(T))
                            .OrderBy(f => f.MetadataToken)
                            .Select(f => (T)f.GetValue(null)!)
                            .ToList());
    }

    public static Choice<RoleGroup> SupportsOrDps() => new([RoleGroup.Supports, RoleGroup.Dps]);

    public static Choice<bool> Bool() => new([true, false], valueLabels: ["Yes", "No"]);

    public static Choice<Direction> AnyDirection() => new(Direction.All);

    public static Choice<Direction> AnyCardinal() => new(Direction.Cardinal);

    public static Choice<Direction> AnyIntercardinal() => new(Direction.Intercardinal);

    // A direction and the one across from it, as the first of the two clockwise from north.
    public static Choice<Direction> AnyDirectionPair()
        => new([Direction.N, Direction.NE, Direction.E, Direction.SE], valueLabels: ["N/S", "NE/SW", "E/W", "SE/NW"]);

    // Deals one card each to as many party members as there are cards; the rest get none.
    public static Assignment<TCard> Assign<TCard>(params TCard[] cards) where TCard : notnull
        => new(cards.Select(card => (card, (Relation?)null)).ToList());

    // Cards whose holders each answer to their own relation; null leaves a card free. Put the
    // constrained copies first: dealt after the free ones, they can find their holders taken.
    public static Assignment<TCard> Assign<TCard>(params (TCard Card, Relation? Relation)[] cards) where TCard : notnull
        => new(cards.ToList());

    public static Repeated<T> Repeat<T>(int count, Choice<T> each) where T : notnull => new(count, each);

    public static Shuffled<T> Shuffle<T>(params T[] items) where T : notnull => new(items);

    // Every public static readonly instance T declares is something a player can ask for.
    public static PlayerSetting<T> PlayerSetting<T>() where T : class => new(AnyOf<T>().Values);

    // `count` party members, none of them told apart.
    public static Assignment<Picked> PickRoles(int count) => new(Enumerable.Repeat((Picked.Yes, (Relation?)null), count).ToList(), noCardLabel: "No");
}

public abstract class Roll<T> : Roll where T : notnull
{
    private protected Roll(string? label) : base(label) { }
}

// The card PickRoles deals.
public sealed record Picked : IRollValue
{
    public static readonly Picked Yes = new();

    private Picked() { }

    public string Label => "Yes";
}

// A rolled value that names itself in the settings panel.
public interface IRollValue
{
    string Label { get; }
}

internal static class RollLabels
{
    // An IRollValue by its own label, an enum by its member, a value its type exposes as a static
    // field (Direction.N, Side.Left) by that field's name.
    public static string Of<T>(T value) where T : notnull
    {
        if (value is IRollValue labelled) return labelled.Label;
        if (value is Enum e) return e.ToString();
        var type = value.GetType();
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            if (field.FieldType == type && Equals(field.GetValue(null), value))
                return field.Name;
        return value.ToString() ?? "";
    }
}
