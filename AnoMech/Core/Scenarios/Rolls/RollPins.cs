using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// The values forced for the next run, from the settings panel or a test; anything unpinned is rolled.
// Methods only: ScenarioSettingsSummary and ScenarioSettingsSync reflect over public properties.
// Only a value the roll offers pins: a test turns its spots with a real value, never widens the roll.
public sealed class RollPins
{
    // An assignment pinned to give a party member no card.
    internal static readonly object NoCard = new();

    private readonly Dictionary<Roll, object> values = new();
    private readonly Dictionary<(Roll Roll, PartyRole Role), object> seats = new();
    // Which copy of its card a seat holds, counted in the card's Holders order.
    private readonly Dictionary<(Roll Roll, PartyRole Role), int> copies = new();
    // The local player's own card, whichever seat they turn out to sit in.
    private readonly Dictionary<Roll, object> mine = new();

    public void Pin<T>(Roll<T> roll, T value) where T : notnull
    {
        if (roll is IPerPlayer)
            throw new ArgumentException($"{roll.Label}: pin it one party member at a time.");
        values[roll] = Checked(roll, value);
        Version++;
    }

    public void Pin<TCard>(Assignment<TCard> roll, PartyRole role, TCard card) where TCard : notnull
    {
        seats[(roll, role)] = Checked(roll, card);
        Version++;
    }

    public void Pin<T>(PlayerSetting<T> roll, PartyRole role, T value) where T : class
    {
        seats[(roll, role)] = Checked(roll, value);
        Version++;
    }

    public void Unpin(Roll roll, PartyRole role)
    {
        seats.Remove((roll, role));
        copies.Remove((roll, role));
        Version++;
    }

    // `index`: which of the card's copies, counted in Holders(card) order.
    public void Pin<TCard>(Assignment<TCard> roll, PartyRole role, TCard card, int index) where TCard : notnull
    {
        seats[(roll, role)] = Checked(roll, card);
        copies[(roll, role)] = index;
        Version++;
    }

    public void Pin(Assignment<Picked> roll, PartyRole role, bool picked)
    {
        seats[(roll, role)] = Checked(roll, picked ? Picked.Yes : NoCard);
        Version++;
    }

    public void PinNoCard<TCard>(Assignment<TCard> roll, PartyRole role) where TCard : notnull
    {
        seats[(roll, role)] = Checked(roll, NoCard);
        Version++;
    }

    // Bumped on every change, so a settings panel can tell when what it worked out is stale.
    internal int Version { get; private set; }

    // A copy with the settings row's pin for `roll` set to `option`, to try it without committing.
    internal RollPins WithUiPin(Roll roll, object? option)
    {
        var copy = new RollPins();
        foreach (var (key, value) in values) copy.values[key] = value;
        foreach (var (key, value) in seats) copy.seats[key] = value;
        foreach (var (key, value) in copies) copy.copies[key] = value;
        foreach (var (key, value) in mine) copy.mine[key] = value;
        copy.SetUiPin(roll, option);
        return copy;
    }

    public void Clear()
    {
        Version++;
        values.Clear();
        seats.Clear();
        copies.Clear();
        mine.Clear();
    }

    internal object? Value(Roll roll) => values.GetValueOrDefault(roll);

    // An assignment's pinned cards by seat, the player's own pin in their seat unless a seat pin
    // already covers it.
    internal IReadOnlyDictionary<PartyRole, int> Copies(Roll roll)
        => copies.Where(c => c.Key.Roll == roll).ToDictionary(c => c.Key.Role, c => c.Value);

    internal IReadOnlyDictionary<PartyRole, object> Seats(Roll roll, PartyRole player)
    {
        var pinned = seats.Where(s => s.Key.Roll == roll).ToDictionary(s => s.Key.Role, s => s.Value);
        if (mine.TryGetValue(roll, out var own)) pinned.TryAdd(player, own);
        return pinned;
    }

    // What the settings row shows: a value, or the player's own card in an assignment.
    internal object? UiPin(Roll roll) => (roll is IPerPlayer ? mine : values).GetValueOrDefault(roll);

    internal void SetUiPin(Roll roll, object? option)
    {
        var target = roll is IPerPlayer ? mine : values;
        if (option == null) target.Remove(roll);
        else target[roll] = Checked(roll, option);
        Version++;
    }

    private static object Checked(Roll roll, object option)
        => roll.Accepts(option)
               ? option
               : throw new ArgumentException($"{option} is not something {roll.Label ?? "this roll"} can give.");
}
