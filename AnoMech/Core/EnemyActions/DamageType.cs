using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.EnemyActions;

// A hit's AttackType and Aspect as the Action sheet has them, which is what retail's damage entry
// carries. Anything but physical (1-4) and magic (5) is cut only by mitigation that reduces all damage.
public readonly record struct DamageType(byte AttackType, byte Aspect)
{
    public static readonly DamageType Typeless = default;

    public static DamageType Of(ActionRow? row) => row is { AttackType: > 0 } ? new((byte)row.AttackType, row.Aspect) : Typeless;

    // Retail sends a hit whose amount the server sets itself (Severity.SetsAmount) typeless.
    public static DamageType Of(uint actionId, Severity severity) => severity.SetsAmount ? Typeless : Of(Natives.Data.Action(actionId));

    public bool IsPhysical => AttackType is >= 1 and <= 4;
    public bool IsMagic => AttackType == 5;
}
