using System;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// Applies a player action's client-side effects from the JobActions table: first clears
// any statuses the action ends (StatusClearedOnAction), then applies its effects — gauge
// writes and status grants, gated by Combo(...) / Random(...) wrappers. Replaces the old
// resource-generation and Continuation handlers. MUST run before ActionEffectHandler: combo-gated
// effects read the PRE-advance combo state, which ActionEffectHandler advances.
internal sealed class JobActionHandler : IUserActionHandler
{
    private readonly Random rng = new();

    // ApplyEffects decides which actions resolve with the module off.
    public bool RunsWhenDisabled => true;

    public void OnAction(ActionType actionType, uint actionId, ulong targetId)
    {
        if (actionType != ActionType.Action) return;
        var player = Plugin.Game?.Player;
        if (player == null) return;

        var earnsFury = Natives.UserActions.Enabled && PlayerJob.Level >= 96 && actionId is 3549 or 3550 && player.HasStatus(1177);
        if (Natives.UserActions.Enabled)
        {
            var free = JobActions.IsFree(player, actionId);
            var perfectio = actionId == 24398 && player.HasStatus(3859) && PlayerJob.Level >= 100;
            if (actionId == 24386 && player.HasStatus(2845)) RecastTimes.Advance(24401, 5f);
            // Clear first so a line action can re-grant after its own weaponskill clear.
            JobActions.ClearStatuses(player, actionId);
            if (perfectio) player.AddStatus(3860, 30f);
            if (!free) JobActions.ApplyCost(actionId);   // generic spender pass (sheet PrimaryCost)
        }

        JobActions.ApplyEffects(player, actionId, targetId, rng);
        if (earnsFury && ActionTargets.Hostile(new ActionContext(actionId, targetId, player, rng)).Count > 0)
        {
            const ushort fury = 3833, wrathful = 3901;
            var stacks = (player.FindStatus(fury)?.Stacks ?? 0) + 1;
            player.RemoveStatus(fury);
            if (stacks < 3) player.AddStatus(fury, 30f, (ushort)stacks);
            else player.AddStatus(wrathful, 30f);
        }
    }
}
