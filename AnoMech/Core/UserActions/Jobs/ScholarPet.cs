using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed class ScholarPet
{
    private SimEnemy? actor;
    private bool placed;
    private Vector3? pendingPlacement;
    private Vector3? placedDestination;
    internal GameObjectId SourceId => actor?.GameObjectId ?? default;

    internal bool IsAvailable => actor is { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false };

    internal bool Spawn(SimWorld world, SimPlayer player, bool seraph, bool replacePet = false)
    {
        var placement = replacePet && IsAvailable ? actor!.Placement() : player.Placement().MoveForward(-2f);
        var keepPlaced = replacePet && placed;
        var destination = keepPlaced ? placedDestination : null;
        Clear();
        placed = keepPlaced;
        placedDestination = pendingPlacement = destination;
        actor = world.SpawnEnemy(new EnemySpawnConfig(seraph ? 10487u : 1008u,
            seraph ? 8227u : 1398u, (byte)PlayerJob.Level, EnemyList: EnemyListMode.Never,
            Placement: placement, Engaged: false, IsHostile: false,
            PetOwnerId: player.EntityId, PetId: seraph ? (byte)15 : (byte)6));
        return actor is { IsActive: true, PacketSpawnFailed: false };
    }

    internal void Clear()
    {
        actor?.Despawn();
        actor = null;
        placed = false;
        pendingPlacement = placedDestination = null;
    }

    internal void Place(Vector3 position)
    {
        placed = true;
        pendingPlacement = placedDestination = position;
    }

    internal void Heel()
    {
        placed = false;
        pendingPlacement = placedDestination = null;
        actor?.StopMoving();
    }

    internal void Command(uint action, SimCharacter? target = null)
    {
        if (IsAvailable) PlayTargeted(action, target);
    }

    internal void Tick(SimPlayer player, SimCharacter? unionTarget)
    {
        if (actor is not { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false }) return;
        if (unionTarget != null) return;

        if (placed)
        {
            if (pendingPlacement is { } position)
            {
                actor.MoveTo(position, speed: 8f);
                pendingPlacement = null;
            }
            return;
        }

        var follow = player;
        if (Vector3.DistanceSquared(actor.Position, follow.Position) > 9f)
            actor.MoveTo(follow.Placement().MoveForward(-2f).Position, speed: 8f);
    }

    internal void SetUnion(SimCharacter? target)
    {
        if (actor == null) return;
        actor.RemoveStatus(1222);
        if (target != null)
        {
            actor.StopMoving();
            actor.AddStatus(1222).ShownAsFrom(target);
            if (placed) pendingPlacement = placedDestination;
        }
    }

    private void PlayTargeted(uint action, SimCharacter? target)
    {
        if (actor == null) return;
        var targetId = target?.GameObjectId ?? actor.GameObjectId;
        actor.Casting.NativeActionEffect(action, 0.6f, (ushort)action, 0, ActionType.Action, 0,
            rotation: target == null ? null : actor.Placement().Face(target.Position).Rotation,
            animationTargetId: targetId, targets: [new ActionEffectTarget(targetId, [ActionEffectEntry.ActionMarker(action)])]);
    }

    internal IReadOnlyList<SimCharacter> ExecuteArea(SimWorld world, uint action)
    {
        var radius = AreaRange(action);
        if (!IsAvailable || actor == null || radius <= 0f) return [];
        var recipients = ActionTargets.FriendlyAt(world, actor.Position, radius);
        actor.Casting.NativeActionEffect(action, 0.6f, (ushort)action, 0, ActionType.Action, 0,
            animationTargetId: actor.GameObjectId,
            targets: recipients.Select(member => new ActionEffectTarget(member.GameObjectId)).ToArray());
        return recipients;
    }

    internal static float AreaRange(uint action) => Natives.Data.Action(action)?.EffectRange ?? 0;

    internal Vector3 Position(SimPlayer player)
        => actor is { IsActive: true, PacketSpawnPending: false } ? actor.Position : player.Position;
}
