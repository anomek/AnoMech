using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// What a SimEnemy.Cast aims at: a character, a party seat, a scenario-local ground location, or
// neither (default, or a null character), which centres the cast on the caster. A cast at a seat
// whose member is dead or absent doesn't happen.
public readonly struct CastTarget
{
    private SimCharacter? Character { get; }
    private PartyRole? Role { get; init; }
    public Vector3? Location { get; }
    // The player the action comes out of (SimEnemy.CastFromHelper's originator). Only the server
    // knows them: the packet aims at the helper standing on them, or at a ground point.
    public SimCharacter? Originator { get; private init; }

    internal CastTarget From(SimCharacter? originator) => this with { Originator = originator };

    // False for a seat with no living member.
    internal bool TryAim(SimParty party, out SimCharacter? character)
    {
        character = Role is { } role ? party.Living(role) : Character;
        return Role is null || character is not null;
    }

    private CastTarget(SimCharacter? character, Vector3? location)
    {
        Character = character;
        Location = location;
    }

    public static implicit operator CastTarget(SimCharacter? character) => new(character, null);
    public static implicit operator CastTarget(PartyRole role) => new(null, null) { Role = role };
    public static implicit operator CastTarget(Vector3 location) => new(null, location);
}
