using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.UserActions;

// The server's ActionEffect for the player's own actions, which the sim firewall eats: replayed so
// the client plays the action landing (the hit on its target) and, for a linear combo step, carries
// the Type-0x1B marker that advances the client's own combo. Combo routes (Gnashing Fang etc.) use
// a separate system. Dedup of queued/re-entrant executions is UserActions' job, so OnAction only
// sees actual, once-per-execution calls.
internal sealed unsafe class ActionEffectHandler : IUserActionHandler
{
    internal Jobs.DancerStateHandler? Dancer { get; set; }

    public void OnAction(ActionType actionType, uint actionId)
    {
        if (actionType != ActionType.Action) return;
        var role = PlayerCombo.RoleOf(actionId);

        var player = BattleCharaProxy.LocalPlayer;
        if (!player.Exists) return;
        var am = ActionManager.Instance();
        if (am == null) return;
        if (Jobs.AstrologianStateHandler.HandlesActionReply(actionId)) return;
        if (actionId == Jobs.DancerStateHandler.Waltz && Dancer != null && Plugin.Game?.Player is { } dancer)
        {
            var targets = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                System.Linq.Enumerable.Distinct(Dancer.WaltzRecipients(dancer)), member => new ActionEffectTarget(member.GameObjectId)));
            player.ReceiveActionEffect(new ActionEffectData(actionId, ActionType.Action, 0f, (ushort)actionId,
                0, 0, player.Rotation, player.Position, player.GameObjectId, targets,
                SourceSequence: am->LastUsedActionSequence));
            return;
        }
        if (actionId == Jobs.AstrologianStateHandler.CollectiveUnconscious && Jobs.AstrologianStateHandler.OwnsWorld)
        {
            player.ReceiveActionEffect(Jobs.AstrologianStateHandler.CollectiveEffect(player.GameObjectId,
                player.Position, player.Rotation, am->LastUsedActionSequence));
            return;
        }
        if (actionId == Jobs.DancerStateHandler.Improvisation)
        {
            player.ReceiveActionEffect(Jobs.DancerStateHandler.ImprovisationEffect(player.GameObjectId,
                player.Position, player.Rotation, am->LastUsedActionSequence));
            return;
        }
        if (actionId == Jobs.PaladinStateHandler.PassageAction)
        {
            player.ReceiveActionEffect(Jobs.PaladinStateHandler.PassageEffect(player.GameObjectId,
                player.Position, player.Rotation, am->LastUsedActionSequence));
            return;
        }
        var previousCombo = am->Combo.Action;
        var comboRemaining = am->Combo.Timer;
        // SourceSequence makes the client treat it as that action resolving.
        var target = DeliveryTarget(player);
        player.ReceiveActionEffect(new ActionEffectData(
            actionId, ActionType.Action, 0f, (ushort)actionId, 0, 0, player.Rotation, player.Position,
            AnimationTarget: target,
            // Every action lands so its hit plays on the target; a combo step also carries its marker.
            Targets: [role == ComboRole.None
                ? new ActionEffectTarget(target)
                : new ActionEffectTarget(target, [ActionEffectEntry.ActionMarker(actionId, role == ComboRole.Continuation)])],
            SourceSequence: am->LastUsedActionSequence));
        if (PlayerJob.Current == JobId.Viper && Jobs.ViperBasicCombo.NextState(actionId, role, previousCombo, comboRemaining) is { } viper)
            PlayerCombo.Seed(viper.Action, viper.Remaining);
        else if (PlayerJob.Current == JobId.Machinist && PlayerCombo.MachinistNextState(actionId, role) is { } shot)
            PlayerCombo.Seed(shot.Action, shot.Remaining);
        else if (PlayerJob.Current == JobId.Dancer && Jobs.DancerStateHandler.PreservesCombo(actionId) && comboRemaining > 0f)
            PlayerCombo.Seed(previousCombo, comboRemaining);
        else if (Jobs.PaladinStateHandler.IsConfiteorCombo(actionId) && comboRemaining > 0f)
            PlayerCombo.Seed(previousCombo, comboRemaining);
    }

    // The player's target, as the server delivers it; the player itself when the target isn't a
    // registered BattleChara the client could deliver to.
    private static GameObjectId DeliveryTarget(BattleCharaProxy player)
    {
        var tgt = (GameObject*)(Plugin.TargetManager.Target?.Address ?? 0);
        if (tgt == null) return player.GameObjectId;
        var cm = CharacterManager.Instance();
        if (cm == null || cm->LookupBattleCharaByEntityId(tgt->EntityId) == null) return player.GameObjectId;
        return tgt->GetGameObjectId();
    }
}
