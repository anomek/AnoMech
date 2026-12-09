using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// Twisters a dive leaves where each player stood. The first to walk into a live one sets it off and
// it's gone; bots steer around them until they fade.
public sealed class Twisters(SimWorld world, uint eObjId, uint eventId, float showsAfterSnapshot, float reach, float avoidRadius)
{
    private readonly List<(SimEventObject Twister, IObstacle Obstacle)> live = new();

    public void LeaveWhereEveryoneStands()
    {
        var spots = Alive().Select(m => m.Position).ToList();
        world.Events.Add(showsAfterSnapshot, () =>
        {
            for (var i = 0; i < spots.Count; i++)
                if (world.SpawnEventObject(new EventObjectSpawnConfig
                    {
                        EObjId = eObjId,
                        Placement = new Placement(spots[i], 0f),
                        EventId = eventId,
                        TargetableStatus = 5,
                        TimelineState = 4,
                        Arg2 = (0x40u + (uint)i) << 16 | 3,
                    }) is { } twister)
                    live.Add((twister, world.Obstacles.Add(new CircleObstacle(new Vector2(spots[i].X, spots[i].Z), avoidRadius))));
        });
    }

    // For the scenario's Tick; `setOff` gets whoever walked in and where the twister stood.
    public void SetOffSteppedInto(Action<SimCharacter, Vector3> setOff)
    {
        foreach (var (twister, obstacle) in live.ToList())
        {
            var stepper = Alive().FirstOrDefault(m => Vector3.Distance(m.Position, twister.Position) <= reach);
            if (stepper is null) continue;
            setOff(stepper, twister.Position);
            twister.Despawn();
            world.Obstacles.Remove(obstacle);
            live.Remove((twister, obstacle));
        }
    }

    public void Fade()
    {
        foreach (var (twister, obstacle) in live)
        {
            twister.FadeOut();
            world.Obstacles.Remove(obstacle);
        }
        live.Clear();
    }

    public void Despawn()
    {
        foreach (var twister in world.Children.OfType<SimEventObject>().Where(o => o.EObjRowId == eObjId).ToList())
            twister.Despawn();
    }

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());
}
