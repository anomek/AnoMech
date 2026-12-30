using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed class SummonerPet
{
    private readonly record struct Model(uint Base, uint Name, byte PetId, uint SignatureAction = 0);
    private static readonly Model Carbuncle = new(13498, 10261, 23);
    private static readonly Model[] Carbuncles = [new(13499, 4149, 24, 25843), new(13500, 1400, 25, 25844), new(13501, 1401, 26, 25845)];
    private static readonly Model[] Egis = [new(13502, 1402, 27, 25846), new(13503, 1403, 28, 25847), new(13504, 1404, 29, 25848)];
    private static readonly Model[] Primals = [new(13505, 10262, 30, 25852), new(13507, 10264, 31, 25853), new(13506, 10263, 32, 25854)];

    private SimEnemy? actor;
    private bool showingCarbuncle;
    internal bool IsAvailable => actor is { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false };
    private float remaining, signatureDelay, autoDelay;
    private float carbuncleRetry;
    private uint signature, auto, enkindle;
    private const uint Exodus = 36999;
    private const float ExodusLock = 2.1f, LuxwaveLock = 1.6f;
    private SimEnemy? exodusTarget;
    private float exodusDelay;
    private SimEnemy? target;
    private readonly Queue<(uint Action, SimCharacter Target)> commands = new();

    public void Clear()
    {
        actor?.Despawn();
        actor = null;
        showingCarbuncle = false;
        remaining = signatureDelay = autoDelay = 0f;
        carbuncleRetry = 0f;
        signature = auto = enkindle = 0;
        exodusTarget = null;
        exodusDelay = 0f;
        target = null;
        commands.Clear();
    }

    public void StartDemi(SimWorld world, SimPlayer player, byte level, SummonerDemi demi, SimEnemy? enemy,
        float duration = SummonerRotation.TranceDurationSeconds, bool carryIn = false)
    {
        Clear();
        var model = demi switch
        {
            SummonerDemi.Bahamut => new Model(6982, 6566, 10),
            SummonerDemi.Phoenix => new Model(10488, 8228, 14),
            _ => new Model(16926, 13159, 46),
        };
        (auto, enkindle) = demi switch
        {
            SummonerDemi.Bahamut => (7428u, 7449u),
            SummonerDemi.Phoenix => (16519u, 16518u),
            _ => (36993u, Exodus),
        };
        actor = Spawn(world, player, model, level);
        target = enemy;
        remaining = duration;
        autoDelay = 1.5f;
        if (demi == SummonerDemi.Phoenix && !carryIn)
        {
            signature = 16517;
            signatureDelay = 0.65f;
        }
    }

    public void StartPrimal(SimWorld world, SimPlayer player, byte level, SummonerElement element, float duration, SimEnemy? enemy)
    {
        Clear();
        var index = (int)element;
        var egiLevel = element switch { SummonerElement.Fire => 30, SummonerElement.Earth => 35, _ => 45 };
        var model = level >= 90 ? Primals[index] : level >= egiLevel ? Egis[index] : Carbuncles[index];
        signature = level is >= 50 and < 90 ? 25849u + (uint)index : model.SignatureAction;
        actor = Spawn(world, player, model, level, enemy);
        target = enemy;
        remaining = duration;
        signatureDelay = level >= 90 ? 1.6f : 0.8f;
    }

    public void Tick(SimWorld world, SimPlayer player, byte level, bool carbuncleAvailable, float delta)
    {
        if (showingCarbuncle && actor is not { IsActive: true, PacketSpawnFailed: false })
        {
            Clear();
            carbuncleRetry = 1f;
        }
        if (!showingCarbuncle && remaining > 0f)
        {
            remaining = Math.Max(0f, remaining - delta);
            if (remaining <= 0f) Clear();
        }

        carbuncleRetry -= delta;
        if (carbuncleAvailable && !showingCarbuncle && remaining <= 0f && carbuncleRetry <= 0f)
        {
            actor?.Despawn();
            actor = Spawn(world, player, Carbuncle, level);
            showingCarbuncle = actor is { IsActive: true, PacketSpawnFailed: false };
            carbuncleRetry = 1f;
        }

        if (actor is not { IsActive: true, PacketSpawnPending: false, PacketSpawnFailed: false } summon) return;
        if (showingCarbuncle && Vector3.DistanceSquared(summon.Position, player.Position) > 9f)
            summon.MoveTo(Beside(player), speed: 8f);

        while (commands.TryDequeue(out var command))
            if (command.Target.IsActive && !command.Target.Dead) Play(summon, command.Action, command.Target);

        if (signature != 0 && (signatureDelay -= delta) <= 0f)
        {
            if (signature == 16517)
            {
                foreach (var member in ActionTargets.FriendlyWithin(summon, 30f).Where(m => !m.Dead))
                {
                    member.AddStatus(1868, 21f, sourceObject: summon.GameObjectId);
                }
                Play(summon, signature, summon);
            }
            else if (CanAttack(target)) Play(summon, signature, target!);
            signature = 0;
        }

        autoDelay -= delta;
        if (exodusTarget is { } pending && (exodusDelay -= delta) <= 0f)
        {
            exodusTarget = null;
            if (CanAttack(pending))
            {
                summon.Face(pending);
                summon.PlayAction(Exodus, ExodusLock, pending);
                autoDelay = ExodusLock;
            }
        }
        if (auto != 0 && exodusTarget == null && autoDelay <= 0f && CanAttack(target))
        {
            autoDelay = auto == 36993 ? LuxwaveLock : 1.5f;
            Play(summon, auto, target!, autoDelay);
        }
    }

    public void Attack(SimEnemy enemy) => target = enemy;

    public void CommandEnkindle(SimEnemy enemy)
    {
        if (enkindle == Exodus)
        {
            exodusTarget = enemy;
            exodusDelay = Math.Max(0.1f, autoDelay);
        }
        else if (enkindle != 0) Command(enkindle, enemy);
    }

    public void Command(uint action, SimCharacter recipient)
    {
        if (actor is { IsActive: true, PacketSpawnFailed: false } summon)
        {
            if (summon.PacketSpawnPending) commands.Enqueue((action, recipient));
            else Play(summon, action, recipient);
        }
    }

    private static bool CanAttack(SimEnemy? enemy) =>
        enemy is { IsActive: true, Targetable: true, Dead: false, PacketSpawnPending: false };

    private static Vector3 Beside(SimPlayer player) =>
        player.Placement().MoveForward(-2f).Position;

    private static SimEnemy? Spawn(SimWorld world, SimPlayer player, Model model, byte level, SimEnemy? enemy = null)
    {
        var position = enemy is { } target
            ? target.Placement().Face(player.Position).MoveForward(target.HitboxRadius + 1.5f).Position
            : Beside(player);
        var placement = new Placement(position, player.Rotation);
        if (enemy != null) placement = placement.Face(enemy.Position);
        return world.SpawnEnemy(new EnemySpawnConfig(model.Base, model.Name, level, EnemyList: EnemyListMode.Never,
            Placement: placement, Engaged: false, IsHostile: false, PetOwnerId: player.EntityId, PetId: model.PetId));
    }

    private static void Play(SimEnemy summon, uint action, SimCharacter target, float animationLock = 0.6f)
    {
        if (target != summon) summon.Face(target);
        summon.PlayAction(action, animationLock, target);

    }
}
