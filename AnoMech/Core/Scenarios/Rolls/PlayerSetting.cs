using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Scenarios.Rolls;

// A roll a player sets for themselves (an assignment's card, a player setting); the settings panel
// pins it for "you", whichever seat that turns out to be.
public interface IPerPlayer;

// Something each player may ask for, as many players as like the same; unset is Auto. Nothing is
// drawn: the scenario reads who asked for what when the mechanic resolves.
public sealed class PlayerSetting<T> : Roll<PlayerSettings<T>>, IPerPlayer where T : class
{
    private readonly IReadOnlyList<T> values;
    private readonly IReadOnlyList<string> labels;

    internal PlayerSetting(IReadOnlyList<T> values, string? label = null) : base(label)
    {
        this.values = values;
        labels = values.Select(RollLabels.Of).ToList();
    }

    public PlayerSetting<T> Ui(string label) => new(values, label);

    internal override IReadOnlyList<object> Options => values;
    internal override IReadOnlyList<string> OptionLabels => labels;

    internal override object Draw(RollContext context)
        => new PlayerSettings<T>(context.Pins.Seats(this, context.Player).ToDictionary(seat => seat.Key, seat => (T)seat.Value));
}

public sealed class PlayerSettings<T> where T : class
{
    private readonly IReadOnlyDictionary<PartyRole, T> settings;

    internal PlayerSettings(IReadOnlyDictionary<PartyRole, T> settings) => this.settings = settings;

    // Null: Auto.
    public T? Of(PartyRole role) => settings.GetValueOrDefault(role);

    public override string ToString()
        => settings.Count == 0 ? "all Auto" : string.Join(", ", settings.Select(s => $"{s.Key} {RollLabels.Of(s.Value)}"));
}
