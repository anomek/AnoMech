using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad.P2Trine;

public sealed class UmadP2TrineAi : IScenarioAi<UmadP2TrineState>
{
    public string Name => "Yoruha";
    public string Group => "JP";

    public void Run(UmadP2TrineState state, SimWorld world)
    {
        var ai = new AiManager(world);
        ai.Move(0.1f, () => AiMove.All(new(state.LeftWing ? -5f : 5f, 0f)), jitter: 0f);
        ai.Move(10.6f, () => AiMove.All(WaitingPosition(state)), jitter: 0f, sprint: true);
        ai.Move(16.0f, () =>
        {
            var (mt, st, party) = FinalPositions(state);
            return AiMove.Create(mt, st, party, party, party, party, party, party).NaturalOrder();
        }, jitter: 0f, sprint: true);
    }

    private static Vector2 WaitingPosition(UmadP2TrineState state)
    {
        var (_, _, party) = FinalPositions(state);
        var first = state.WaveVertices(0);
        return (from x in Enumerable.Range(-18, 37)
                       from z in Enumerable.Range(-18, 37)
                       let p = new Vector2(x, z)
                       where p.LengthSquared() <= 18.5f * 18.5f && Clear(p, first)
                       orderby Vector2.DistanceSquared(p, party)
                       select p).First();
    }

    internal static (Vector2 Mt, Vector2 St, Vector2 Party) FinalPositions(UmadP2TrineState state)
    {
        var pending = state.WaveVertices(1).Concat(state.WaveVertices(2)).ToArray();
        var tankTriangle = Enumerable.Range(0, 6).Select(i => (6 - i) % 6).First(i => state.WaveOf(i) == 0);
        var partyTriangle = Enumerable.Range(1, 6).Select(i => i % 6).First(i => state.WaveOf(i) == 0);
        var tankDirection = Vector2.Normalize(state.Triangles[tankTriangle].Center);
        var partyDirection = Vector2.Normalize(state.Triangles[partyTriangle].Center);
        var outer = Ring(19.4f).Where(p => Clear(p, pending) && InSector(p, tankDirection)).OrderBy(p => Priority(p, tankDirection)).ToArray();
        var group = Ring(16.2f).Where(p => Clear(p, pending) && InSector(p, partyDirection)).OrderBy(p => Priority(p, partyDirection)).ToArray();
        var inner = Enumerable.Range(0, 11).SelectMany(i => Ring(8f + i * 0.5f))
            .Where(p => Clear(p, pending)).OrderBy(p => Priority(p, tankDirection)).ThenBy(p => p.LengthSquared()).ToArray();
        foreach (var st in outer)
        foreach (var party in group)
        {
            if (Vector2.DistanceSquared(st, party) < 7.8f * 7.8f) continue;
            foreach (var mt in inner)
                if (Vector2.DistanceSquared(mt, st) >= 7.8f * 7.8f
                    && Vector2.DistanceSquared(mt, party) >= 7.8f * 7.8f)
                    return (mt, st, party);
        }
        throw new InvalidOperationException("Trine layout has no separated safe tank and party formation.");
    }

    private static IEnumerable<Vector2> Ring(float radius)
        => Enumerable.Range(0, 72).Select(i => new Vector2(MathF.Sin(i * MathF.PI / 36), MathF.Cos(i * MathF.PI / 36)) * radius);
    private static bool Clear(Vector2 p, IReadOnlyList<Vector2> blasts)
        => blasts.All(b => Vector2.DistanceSquared(p, b) >= 6.7f * 6.7f);
    private static bool InSector(Vector2 point, Vector2 direction) => Vector2.Dot(Vector2.Normalize(point), direction) > 0.866f;
    private static float Priority(Vector2 point, Vector2 direction) => -Vector2.Dot(Vector2.Normalize(point), direction);
}

