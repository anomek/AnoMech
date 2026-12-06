namespace AnoMech.Core.Game;

// Something the server has decided about a character but doesn't show (whom Deathstorm dooms). A
// scenario sets it from a State roll or its own decision (SimCharacter.Designate); boss actions
// filter by it (Targets.Designated) and the AI may read it. Anything retail shows, a status, head
// marker or tether, is that instead. Each is a static readonly field in its family's
// <Family>Constants.Designations, compared by reference.
public sealed class Designation(string name)
{
    public override string ToString() => name;
}
