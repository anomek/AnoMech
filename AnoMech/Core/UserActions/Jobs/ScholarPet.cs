using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed class ScholarPet
{
    private SimEnemy? actor;
    private readonly Queue<(uint Action, SimCharacter? Target)> commands = new();
    private bool placed;
    private Vector3? pendingPlacement;

    internal bool IsAvailable => actor is { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false };

    internal bool Spawn(SimWorld world, SimPlayer player, bool seraph)
    {
        Clear();
        actor = world.SpawnEnemy(new EnemySpawnConfig(seraph ? 10487u : 1008u,
            seraph ? 8227u : 1398u, (byte)PlayerJob.Level, EnemyList: EnemyListMode.Never,
            Placement: player.Placement().MoveForward(-2f), Engaged: false, IsHostile: false,
            PetOwnerId: player.EntityId, PetId: seraph ? (byte)15 : (byte)6));
        return actor is { IsActive: true, PacketSpawnFailed: false };
    }

    internal void Clear()
    {
        commands.Clear();
        actor?.Despawn();
        actor = null;
        placed = false;
        pendingPlacement = null;
    }

    internal void Place(Vector3 position)
    {
        placed = true;
        pendingPlacement = position;
    }

    internal void Heel()
    {
        placed = false;
        pendingPlacement = null;
        actor?.StopMoving();
    }

    internal void Command(uint action, SimCharacter? target = null)
    {
        if (actor is { PacketSpawnPending: true }) commands.Enqueue((action, target));
        else if (actor is { IsActive: true, PacketSpawnFailed: false }) actor.PlayAction(action, target: target);
    }

    internal void Tick(SimPlayer player, SimCharacter? unionTarget)
    {
        if (actor is not { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false }) return;
        while (commands.TryDequeue(out var command))
            if (command.Target is not { Dead: true }) actor.PlayAction(command.Action, target: command.Target);

        if (placed)
        {
            if (pendingPlacement is { } position)
            {
                actor.MoveTo(position, speed: 8f);
                pendingPlacement = null;
            }
            return;
        }

        var follow = unionTarget ?? player;
        if (Vector3.DistanceSquared(actor.Position, follow.Position) > 9f)
            actor.MoveTo(follow.Placement().MoveForward(-2f).Position, speed: 8f);
    }

    internal void SetUnion(SimCharacter? target)
    {
        if (actor == null) return;
        actor.RemoveStatus(1222);
        if (target != null) actor.AddStatus(1222).ShownAsFrom(target);
    }

    internal Vector3 Position(SimPlayer player)
        => actor is { IsActive: true, PacketSpawnPending: false } ? actor.Position : player.Position;
}
