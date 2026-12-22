using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.UserActions;

internal static class HealerShield
{
    // Shield amounts are an approximation for the existing survival threshold, not HP healing.
    internal static void Apply(SimCharacter target, GameObjectId source, ushort id, ushort potency, float duration = 30f)
    {
        if (target.Dead || potency == 0 || duration <= 0f) return;
        var group = Natives.Data.Status(id)?.ExclusionGroup ?? 0;
        foreach (var current in target.ActiveStatuses.Where(s => s.StatusId == id ||
            group != 0 && Natives.Data.Status(s.StatusId)?.ExclusionGroup == group))
        {
            if (current.SourceObject != source) return;
            if (Mitigation.ForStatus(current.StatusId, current.StatusParam).ShieldPotency > potency) return;
        }
        target.RemoveStatus(id, sourceObject: source);
        target.AddStatus(id, duration, potency, source);
    }
}