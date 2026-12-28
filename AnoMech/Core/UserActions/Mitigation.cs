using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

// What one status contributes to surviving a hit. Everything is a fraction (0.20f = 20%)
// except ShieldPotency; a status sets only what it grants. ShieldHp and MaxHp are fractions
// of the target's max HP.
public readonly record struct Mitigation(
    float Damage = 0f, float Magic = 0f, float Physical = 0f,
    float ShieldHp = 0f, float ShieldPotency = 0f, float MaxHp = 0f)
{
    // Rough: fitted to a tank's own shields. A healer's potency is worth more HP per point.
    public const float ShieldHpPerPotency = 0.00015f;

    private const float Invulnerable = 1f;

    // Off, no hit checks mitigation, so nothing a bot could press would change the outcome.
    public static bool Required => Plugin.Config.EnableTankMitigation && Natives.UserActions.Enabled;

    public bool IsShield => ShieldHp > 0f || ShieldPotency > 0f;

    private float ShieldFractionOfMaxHp => ShieldHp + ShieldPotency * ShieldHpPerPotency;

    public static readonly IReadOnlyDictionary<ushort, Mitigation> ByStatusId = new Dictionary<ushort, Mitigation>
    {
        // Tank role
        [1191] = new(Damage: 0.20f),   // Rampart
        [1193] = new(Damage: 0.10f),   // Reprisal (on the enemy)
        [1934] = new(Damage: 0.10f), // Troubadour
        [1951] = new(Damage: 0.15f), // Tactician

        // PLD
        [74] = new(Damage: 0.30f), // Sentinel
        [1856] = new(Damage: 0.15f), // Sheltron
        [1175] = new(Damage: 0.15f), // Passage of Arms
        [1176] = new(Damage: 0.15f), // Arms Up
        [82]   = new(Damage: Invulnerable),                   // Hallowed Ground
        [3829] = new(Damage: 0.40f),   // Guardian
        [3830] = new(ShieldPotency: 1000f),   // Guardian's Will
        [77]   = new(Damage: 0.20f),   // Bulwark (guaranteed block; the real reduction scales with the shield)
        [2674] = new(Damage: 0.15f),   // Holy Sheltron
        [2675] = new(Damage: 0.15f),   // Knight's Resolve
        [1174] = new(Damage: 0.10f),   // Intervention
        [1362] = new(ShieldHp: 0.10f), // Divine Veil
        [196]  = new(Damage: 0.80f),   // Last Bastion

        // WAR
        [89]   = new(Damage: 0.30f), // Vengeance
        [735]  = new(Damage: 0.10f), // Raw Intuition
        [409]  = new(Damage: Invulnerable),   // Holmgang
        [3832] = new(Damage: 0.40f),   // Damnation
        [87]   = new(MaxHp: 0.20f),    // Thrill of Battle
        [2678] = new(Damage: 0.10f),   // Bloodwhetting
        [2679] = new(Damage: 0.10f),   // Stem the Flow
        [2680] = new(ShieldPotency: 400f),    // Stem the Tide
        [1858] = new(Damage: 0.10f),   // Nascent Glint
        [1457] = new(ShieldHp: 0.15f), // Shake It Off
        [863]  = new(Damage: 0.80f),   // Land Waker

        [1218] = new(ShieldPotency: 500f),
        [1219] = new(Damage: 0.10f),
        [1873] = new(Damage: 0.10f),
        [2708] = new(Damage: 0.15f),
        [3903] = new(ShieldPotency: 400f),
        [2607] = new(ShieldPotency: 540f),
        [2609] = new(ShieldPotency: 320f),
        [2612] = new(ShieldPotency: 300f),
        [2613] = new(ShieldPotency: 200f),
        [2618] = new(Damage: 0.10f),
        [2619] = new(Damage: 0.10f),
        [3003] = new(Damage: 0.10f),
        [3365] = new(ShieldPotency: 300f),
        [849] = new(Damage: 0.10f), // Collective Unconscious
        [3890] = new(Damage: 0.10f), // The Bole
        [2717] = new(Damage: 0.10f), // Exaltation
        [3896] = new(Damage: 0.10f), // Sun Sign
        [3892] = new(ShieldPotency: 400f), // The Spire
        [1889] = new(ShieldPotency: 400f), // Celestial Intersection
        [1921] = new(ShieldPotency: 375f), // Neutral Sect
        [297] = new(ShieldPotency: 540f), // Galvanize
        [1918] = new(ShieldPotency: 540f), // Catalyze
        [1826] = new(Damage: 0.10f), // Shield Samba
        [2697] = new(ShieldHp: 0.05f), // Improvised Finish
        [2702] = new(ShieldHp: 0.20f), // Radiant Aegis
        [1917] = new(ShieldPotency: 250f), // Consolation
        [299] = new(Damage: 0.10f), // Sacred Soil
        [317] = new(Magic: 0.05f), // Fey Illumination
        [1875] = new(Magic: 0.05f), // Seraphic Illumination
        [2711] = new(Damage: 0.10f), // Desperate Measures
        [2710] = new(MaxHp: 0.10f), // Protraction
        [168] = new(ShieldHp: 0.30f), // Manaward
        [2596] = new(ShieldHp: 0.10f), // Crest of Time Borrowed

        // DRK
        [810]  = new(Damage: Invulnerable),   // Living Dead
        [3835] = new(Damage: 0.40f),   // Shadowed Vigil
        [746]  = new(Magic: 0.20f, Physical: 0.10f),   // Dark Mind
        [2682] = new(Damage: 0.10f),   // Oblation
        [1178] = new(ShieldHp: 0.25f), // The Blackest Night
        [1894] = new(Magic: 0.10f, Physical: 0.05f),   // Dark Missionary
        [864]  = new(Damage: 0.80f),   // Dark Force

        // GNB
        [1836] = new(Damage: Invulnerable),   // Superbolide
        [3838] = new(Damage: 0.40f, MaxHp: 0.20f),     // Great Nebula
        [1832] = new(Damage: 0.10f),   // Camouflage
        [2683] = new(Damage: 0.15f),   // Heart of Corundum
        [2684] = new(Damage: 0.15f),   // Clarity of Corundum
        [1839] = new(Magic: 0.10f, Physical: 0.05f),   // Heart of Light
        [1931] = new(Damage: 0.80f),   // Gunmetal Soul
    };

    // The single damage reduction that would let a full-HP target survive the same hit, 0..1:
    // 0.5 means a hit of twice its max HP is survivable. Percentage reductions stack
    // multiplicatively and shrink the hit; shields and bonus max HP add to the pool it lands on.
    public static float Effective(IEnumerable<ushort> statusIds, DamageType type)
        => EffectiveValues(statusIds.Select(id => ByStatusId.GetValueOrDefault(id)), type);

    internal const ushort DismantleStatusId = 860;

    internal static float OutgoingReduction(SimCharacter caster, DamageType type)
    {
        var taken = 1f;
        if (caster.HasStatus(1193)) taken *= 0.90f;
        if (caster.HasStatus(DismantleStatusId)) taken *= 0.90f;
        if (caster.HasStatus(1203)) taken *= type.IsMagic ? 0.90f : type.IsPhysical ? 0.95f : 1f;
        if (caster.HasStatus(1195)) taken *= type.IsPhysical ? 0.90f : type.IsMagic ? 0.95f : 1f;
        return 1f - taken;
    }

    internal static float EffectiveFor(IEnumerable<SimStatus> statuses, DamageType type, float outgoingReduction = 0f)
        => EffectiveValues(statuses.Where(status => status.StatusId != 1193)
            .Select(status => ForStatus(status.StatusId, status.StatusParam)), type, outgoingReduction);

    internal static Mitigation ForStatus(ushort id, ushort param)
        => id switch
        {
            297 or 1918 or 1917 or 3892 or 1889 or 1921 when param > 0 => new(ShieldPotency: param),
            2697 when param is >= 5 and <= 10 => new(ShieldHp: param / 100f),
            1826 when param == 15 => new(Damage: 0.15f),
            1934 when param == 15 => new(Damage: 0.15f),
            1457 when param is 17 or 19 or 21 => new(ShieldHp: param / 100f),
            1174 when param == 20 => new(Damage: 0.20f),
            2675 when param == 10 => new(Damage: 0.10f),
            _ => ByStatusId.GetValueOrDefault(id),
        };

    private static float EffectiveValues(IEnumerable<Mitigation> values, DamageType type, float outgoingReduction = 0f)
    {
        var taken = 1f - outgoingReduction;
        var pool = 1f;
        foreach (var m in values)
        {
            taken *= (1f - m.Damage) * (1f - (type.IsMagic ? m.Magic : type.IsPhysical ? m.Physical : 0f));
            pool += m.ShieldFractionOfMaxHp + m.MaxHp;
        }
        return 1f - taken / pool;
    }

    // Banked shield as a fraction of max HP: what the gold overlay on the HP bar shows.
    public static float ShieldFraction(IEnumerable<ushort> statusIds)
    {
        var shield = 0f;
        foreach (var id in statusIds)
            if (ByStatusId.TryGetValue(id, out var m))
                shield += m.ShieldFractionOfMaxHp;
        return shield;
    }

    internal static float ShieldFraction(IEnumerable<SimStatus> statuses)
        => statuses.Sum(status => ForStatus(status.StatusId, status.StatusParam).ShieldFractionOfMaxHp);

    // A shield is used up by the hit it was counted against. A status carries either a
    // shield or a reduction, never both, so dropping the whole status loses nothing else.
    public static void SpendShields(SimCharacter target)
    {
        foreach (var status in target.ActiveStatuses)
            if (ByStatusId.TryGetValue(status.StatusId, out var m) && m.IsShield)
            {
                status.End(AnoMech.Core.Game.StatusLossReason.Absorbed);
                if (status.StatusId is 2612 or 2613)
                {
                    var layerId = (ushort)(status.StatusId == 2612 ? 2642 : 2643);
                    if (target.FindStatus(layerId, status.SourceObject) is { RemainingTime: > 0f, Stacks: > 0 } layer)
                    {
                        var remaining = layer.RemainingTime;
                        target.RemoveStatus(layerId, stacks: 1, sourceObject: status.SourceObject);
                        target.AddStatus(status.StatusId, remaining, sourceObject: status.SourceObject);
                    }
                }
                if (status.StatusId == 2596 && target is SimPlayer && PlayerJob.Level >= 84)
                    foreach (var member in ActionTargets.FriendlyWithin(target, 15f))
                        member.AddStatus(2598, 15f);
            }
    }
}
