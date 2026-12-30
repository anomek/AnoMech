using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using AnoMech.Core.Native.Implementations.Pointers;

namespace AnoMech.Core.Native.Implementations;

// The local player's recast groups, set the way the server does: its full recast-times packet.
internal readonly record struct RecastSeed(uint ActionId, int MaxCharges, int Available, int RechargeSeconds, int SecondsToNext)
{
    internal bool IsActive => MaxCharges > 0 && RechargeSeconds > 0 && Available >= 0 &&
        Available < MaxCharges && SecondsToNext > 0 && SecondsToNext <= RechargeSeconds;
    internal float Total => MaxCharges * RechargeSeconds;
    internal float Elapsed => (Available + 1) * RechargeSeconds - SecondsToNext;
}

internal static unsafe class RecastTimes
{
    // What the server sends at zone-in: every group 0 / 0.
    public static void ClearAll()
    {
        if (Plugin.ObjectTable.LocalPlayer is not { } player) return;
        var packet = new UpdateRecastTimesPacket();
        PacketDispatcherPointers.HandleUpdateRecastTimesPacket(player.EntityId, &packet);
    }

    internal static void Advance(uint actionId, float seconds)
    {
        if (seconds <= 0f) return;
        var manager = ActionManager.Instance();
        if (manager == null) return;
        var group = manager->GetRecastGroup((int)ActionType.Action, actionId);
        if ((uint)group >= UpdateRecastTimesPacket.Capacity) return;
        var recast = manager->GetRecastGroupDetail(group);
        if (recast == null || !recast->IsActive) return;
        recast->Elapsed = Math.Min(recast->Total, recast->Elapsed + seconds);
        if (recast->Elapsed >= recast->Total) recast->IsActive = false;
    }

    internal static void SeedAfterReset(ReadOnlySpan<RecastSeed> seeds)
    {
        var manager = ActionManager.Instance();
        if (manager == null || Plugin.ObjectTable.LocalPlayer is not { } player) return;
        var packet = new UpdateRecastTimesPacket();
        foreach (var seed in seeds)
        {
            if (!seed.IsActive) continue;
            var actionId = manager->GetAdjustedActionId(seed.ActionId);
            var group = manager->GetRecastGroup((int)ActionType.Action, actionId);
            if ((uint)group >= UpdateRecastTimesPacket.Capacity) continue;
            packet.Total[group] = seed.Total;
            packet.Elapsed[group] = seed.Elapsed;
        }
        PacketDispatcherPointers.HandleUpdateRecastTimesPacket(player.EntityId, &packet);
        foreach (var seed in seeds)
        {
            if (!seed.IsActive) continue;
            var actionId = manager->GetAdjustedActionId(seed.ActionId);
            var group = manager->GetRecastGroup((int)ActionType.Action, actionId);
            if ((uint)group >= UpdateRecastTimesPacket.Capacity) continue;
            var detail = manager->GetRecastGroupDetail(group);
            if (detail == null) continue;
            detail->ActionId = actionId;
            detail->Elapsed = packet.Elapsed[group];
            detail->Total = packet.Total[group];
            detail->IsActive = true;
        }
    }
}
