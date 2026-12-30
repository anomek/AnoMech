using System;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Multiplayer;

public sealed partial class MultiplayerManager
{
    // ---- A player's own actions ---------------------------------------------

    // Retail's lock for most actions. The seat's character moves by its player's poses, which
    // that player's own lock already holds back.
    private const float ActionAnimationLock = 0.6f;
    private const uint NoTargetId = 0xE0000000;

    // Every client's player shows its own actions itself (UserActions); the rest of the party sees
    // them on that player's seat, as the host shows them there.
    private void OnActed(PlayerAction action)
    {
        if (!running || action.ActionType != ActionType.Action || MyClaimedRole is not { } seat) return;
        if (IsHost)
        {
            if (hostScenarioStarted) ShowAction(seat, action.Step, action.ActionId, ObjectIdOf(action.TargetId), action.CastSeconds);
        }
        else if (peerRunStarted && replay is { } r)
            _ = Send(new ActedMessage(MyPeerId, action.Step, action.ActionType, action.ActionId, r.HostActorOfObject(action.TargetId), action.CastSeconds));
    }

    // Its own seat only, a player's action only.
    private void OnPeerActed(ActedMessage acted)
    {
        if (Session.RoleOf(acted.PeerId) is not { } seat || !running || !hostScenarioStarted) return;
        if (!Enum.IsDefined(acted.Step) || acted.ActionType != ActionType.Action || !SimAssets.AllowAction(acted.ActionId, "a player's action")) return;
        ShowAction(seat, acted.Step, acted.ActionId, HostObjectOf(acted.Target), NetGuard.Clamp(acted.CastSeconds, 0f, NetGuard.MaxPlayerCastSeconds));
        if (acted.Step == PlayerActionStep.Resolved && Plugin.Game.World.Party.Get(seat) is { } member)
            Natives.UserActions.OnPartyAction(member, acted.ActionId);
        // The party has one gauge, the host's, which every client shows: a peer's own client only
        // emptied its copy.
        if (acted.Step == PlayerActionStep.Resolved && LimitBreakHandler.IsLimitBreak(acted.ActionId))
            Plugin.Game.World.Party.LimitBreak.Spend();
        // The peer's copy of the party lacks the run's statuses, so the host's picks what comes off.
        if (acted.Step == PlayerActionStep.Resolved && Plugin.Game.World.Party.Get(seat) is { } caster
            && caster is ISimPartyMember { ClassJob: var job } && Esuna.CanCleanse(job))
            JobActions.ApplyDispel(caster, acted.ActionId, (ulong)(HostObjectOf(acted.Target) ?? caster.GameObjectId));
        // The bosses run on the host only, so only its copy can turn on the provoker.
        if (acted.Step == PlayerActionStep.Resolved && acted.ActionId == JobActions.Provoke
            && Plugin.Game.World.Party.Get(seat) is { } provoker && HostObjectOf(acted.Target) is { } provoked)
            JobActions.ApplyProvoke(provoker, acted.ActionId, (ulong)provoked);
    }

    // As the server shows a seat's own action to the party: its cast bar, the cast's cancel, the
    // action. The seat's own client has shown it already (PacketRecorder.ShownBy).
    private void ShowAction(PartyRole seat, PlayerActionStep step, uint actionId, GameObjectId? target, float castSeconds)
    {
        if (recorder is not { } r || Plugin.Game.World.Party.Get(seat) is not { } member) return;
        r.ShownBy(seat, () =>
        {
            switch (step)
            {
                case PlayerActionStep.CastStarted:
                    member.Casting.NativeCast(actionId, ActionType.Action, 0f, castSeconds, interruptible: true, targetId: target);
                    break;
                case PlayerActionStep.Resolved:
                    var at = target ?? member.GameObjectId;
                    var animationLock = AutoAttackHandler.IsAutoAttack(actionId) ? AutoAttackHandler.SwingLock : ActionAnimationLock;
                    member.Casting.NativeActionEffect(actionId, animationLock, (ushort)actionId, 0, ActionType.Action, 0,
                        animationTargetId: at, targets: [new ActionEffectTarget(at)]);
                    break;
                case PlayerActionStep.Interrupted:
                    member.Casting.Cancel(CastCancelReason.Silent);
                    break;
            }
        });
    }

    // A peer's target, named as the host's packets name actors.
    private static GameObjectId? HostObjectOf(uint actor)
    {
        if (PacketActor.IsSeat(actor, out var role)) return Plugin.Game.World.Party.Get(role)?.GameObjectId;
        if (!PacketActor.IsSpawned(actor)) return null;
        return Plugin.Game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.EntityId == actor)?.GameObjectId;
    }

    private static GameObjectId? ObjectIdOf(ulong id)
        => (uint)id is 0 or NoTargetId ? null : new GameObjectId { ObjectId = (uint)id, Type = (byte)(id >> 32) };
}
