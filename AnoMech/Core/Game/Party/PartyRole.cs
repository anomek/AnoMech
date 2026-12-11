using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Scenarios.Rolls;

namespace AnoMech.Core.Game.Party;

// Fixed party slot ids. 0,1 = tanks · 2,3 = healers · 4-7 = DPS.
// Slot order matches PartyPresets.Standard so role index == preset array index.
public enum PartyRole
{
    MainTank = 0,       // Warrior slot
    OffTank = 1,        // Paladin slot
    RegenHealer = 2,    // White Mage slot
    ShieldHealer = 3,   // Scholar slot
    MeleeDpsA = 4,      // Dragoon slot
    MeleeDpsB = 5,      // Monk slot
    PhysRangedDps = 6,  // Bard slot
    CasterDps = 7      // Black Mage slot

}

public static class PartyRoleExtensions
{
    public static bool IsTank(this PartyRole role) => role is PartyRole.MainTank or PartyRole.OffTank;
    public static bool IsDps(this PartyRole role) => (int)role >= (int)PartyRole.MeleeDpsA;
}

public sealed record RoleGroup(string Label, IReadOnlyList<PartyRole> Roles) : IRollValue
{
    public static readonly RoleGroup Supports =
        new("Supports", [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer]);

    public static readonly RoleGroup Dps =
        new("DPS", [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps]);

    public bool Contains(PartyRole role) => Roles.Contains(role);
}
