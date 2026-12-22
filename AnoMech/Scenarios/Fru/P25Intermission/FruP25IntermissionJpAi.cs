using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.P25Intermission.FruP25IntermissionState;

namespace AnoMech.Scenarios.Fru.P25Intermission;

public sealed class FruP25IntermissionJpAi : IScenarioAi<FruP25IntermissionState>
{
    public string Name => "JP 野團 · Yoruha";
    public string Group => "JP";
    private readonly Dictionary<PartyRole, Vector3> goals = [];
    private readonly Dictionary<PartyRole, Queue<Vector3>> routes = [];
    private bool spreadOrdered;

    public static int Octant(PartyRole role) => role switch
    {
        PartyRole.MainTank => 0,
        PartyRole.ShieldHealer => 1,
        PartyRole.MeleeDpsB => 2,
        PartyRole.CasterDps => 3,
        PartyRole.OffTank => 4,
        PartyRole.RegenHealer => 5,
        PartyRole.MeleeDpsA => 6,
        _ => 7,
    };

    public void Run(FruP25IntermissionState state, SimWorld world)
    {
        goals.Clear();
        routes.Clear();
        spreadOrdered = false;
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            var octant = Octant(role);
            goals[role] = At(octant, 1.5f);
            if (world.Party.Get(role) is { } member && world.Party.IsBotDriven(member))
                member.MoveTo(goals[role], speed: 6.5f);
        }
    }

    public void Tick(FruP25IntermissionState state, SimWorld world, float delta)
    {
        if (!state.SpreadReady) return;
        if (!spreadOrdered)
        {
            spreadOrdered = true;
            foreach (var role in Enum.GetValues<PartyRole>())
            {
                var octant = Octant(role);
                goals[role] = At(octant, octant % 2 == 0 ? 18 : 10.5f);
                if (world.Party.Get(role) is { } member && world.Party.IsBotDriven(member)) member.MoveTo(goals[role], speed: 6.5f);
            }
        }
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            var octant = Octant(role);
            var center = state.LightsBroken && octant % 2 == 0;
            var goal = goals[role];
            if (!Safe(goal, state) || center && goal.Length() >= 7)
            {
                var route = FindRoute(member.Position, octant, center, state);
                if (route.Count > 0)
                {
                    goals[role] = route.Last();
                    routes[role] = route;
                    member.MoveTo(route.Peek(), speed: 6.5f);
                }
            }
            if (routes.TryGetValue(role, out var remaining) && remaining.Count > 0 && Vector3.Distance(member.Position, remaining.Peek()) < 0.2f)
            {
                remaining.Dequeue();
                if (remaining.Count > 0) member.MoveTo(remaining.Peek(), speed: 6.5f);
            }
        }
    }

    private static bool Safe(Vector3 point, FruP25IntermissionState state)
        => state.Hazards.All(h => !h.Contains(point, h.Puddle ? 0.15f : 0.4f));

    private static IEnumerable<Vector3> Candidates(int octant)
    {
        if (octant % 2 != 0)
        {
            for (var r = 9.5f; r <= 11.5f; r += 0.5f)
                for (var angle = -0.24f; angle <= 0.24f; angle += 0.06f)
                    yield return At(octant + angle, r);
        }
        else
        {
            for (var r = 5.5f; r <= 19; r += 0.5f)
                for (var angle = -0.65f; angle <= 0.65f; angle += 0.065f)
                    yield return At(octant + angle, r);
        }
    }

    private static Queue<Vector3> FindRoute(Vector3 from, int octant, bool center, FruP25IntermissionState state)
    {
        var keepouts = state.Hazards.Where(h => h.Puddle).ToList();
        if (octant % 2 == 0)
            for (var i = 0; i < 4; i++) keepouts.Add(new(At(i * 2 + 1, 8), 0, 3.8f, 0, float.PositiveInfinity));
        var points = new[] { from }.Concat(Candidates(octant)
            .Where(p => keepouts.All(h => !h.Contains(p, 0.2f)))).ToArray();
        var distances = Enumerable.Repeat(float.PositiveInfinity, points.Length).ToArray();
        var previous = Enumerable.Repeat(-1, points.Length).ToArray();
        var queue = new PriorityQueue<int, float>();
        distances[0] = 0;
        queue.Enqueue(0, 0);
        var best = -1;
        var bestScore = float.PositiveInfinity;
        while (queue.TryDequeue(out var index, out var distance))
        {
            if (distance > distances[index]) continue;
            if (index > 0 && Safe(points[index], state) && (center ? points[index].Length() < 7 : octant % 2 != 0 || points[index].Length() >= 8))
            {
                var score = distance + (!center && octant % 2 == 0 ? 3f * (19f - points[index].Length()) : 0);
                if (score < bestScore) { best = index; bestScore = score; }
            }
            for (var next = 1; next < points.Length; next++)
            {
                var step = Vector3.Distance(points[index], points[next]);
                if (step > (index == 0 ? 5 : 2.5f) || distance + step >= distances[next] || !ClearPath(points[index], points[next], keepouts)) continue;
                distances[next] = distance + step;
                previous[next] = index;
                queue.Enqueue(next, distances[next]);
            }
        }
        var path = new List<Vector3>();
        for (var node = best; node > 0; node = previous[node]) path.Add(points[node]);
        path.Reverse();
        return new(path);
    }

    private static bool ClearPath(Vector3 from, Vector3 to, IEnumerable<Hazard> keepouts)
    {
        var segment = to - from;
        foreach (var puddle in keepouts)
        {
            var initial = Vector3.Distance(from, puddle.Position);
            var t = Math.Clamp(Vector3.Dot(puddle.Position - from, segment) / MathF.Max(segment.LengthSquared(), 0.001f), 0, 1);
            if (Vector3.Distance(from + segment * t, puddle.Position) + 0.001f < MathF.Min(initial, puddle.Radius + 0.15f)) return false;
        }
        return true;
    }
}
