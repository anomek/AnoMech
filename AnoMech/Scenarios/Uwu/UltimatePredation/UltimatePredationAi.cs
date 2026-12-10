using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu.UltimatePredation;

public class UltimatePredationAi : IScenarioAi<UltimatePredationState>
{
    public string Name => "NAUR";

    private UltimatePredationState state = null!;
    private SimWorld world = null!;

    // Resolves this run's three safe-spot tie-breaks unconditionally, so LastState always has
    // them ready to broadcast even when the host runs no bots itself. Idempotent: the three
    // GetSafe* methods short-circuit once their Resolved* field is set, so calling this before
    // a real bot's own Run never re-rolls.
    public void ResolveSafeSpots(UltimatePredationState state)
    {
        // Mirrors Run's own first line -- DeleteUnsafeFirstSet/DeleteUnsafeSecondSet read the
        // instance field (not a parameter), and this is called on a fresh, throwaway
        // UltimatePredationAi() instance whose field was never otherwise set.
        this.state = state;
        var safeCardinal = GetSafeCardinal(state);
        GetSafeForFirstSet(state, safeCardinal);
        GetSafeForSecondSet(state, safeCardinal);
    }

    public void Run(UltimatePredationState state, SimWorld world)
    {
        this.state = state;
        this.world = world;

        var ai = new AiManager(world);
        var safeCardinal = GetSafeCardinal(state);

#if DEBUG
        Plugin.Log.Debug($"[UltimatePredationAi] safeCardinal = {safeCardinal.Position2}");
#endif

        var safeFirstSet = GetSafeForFirstSet(state, safeCardinal);
        var safeSecondSet = GetSafeForSecondSet(state, safeCardinal);

        ai.Move(15f, () => AiMove.All(safeCardinal.Position2), jitter: 0.25f);
        ai.Move(19f, () => AiMove.All(safeFirstSet.Position2), jitter: 0.125f);
        ai.Move(21f, () => AiMove.All(safeSecondSet.Position2), jitter: 0);
        ai.Move(26f, PostDodges, jitter: 0.25f);
        ai.Move(37.5f, EruptionBaits1, jitter: 0.25f);
        ai.Move(39.25f, EruptionBaits2, jitter: 0.25f);
        ai.Move(41.45f, EruptionBaits3, jitter: 0.25f);
        ai.Move(43.25f, EruptionBaits4, jitter: 0.25f);
        ai.Move(45.35f, () => AiMove.All(new(0, -8.9f)), jitter: 0.25f);
        ai.Move(54f, () => AiMove.All(new(0, -18)), jitter: 0.25f);
        ai.Move(55.2f, LandslidesDodge, jitter: 0.125f);
        ai.Move(58.4f, () => AiMove.All(new(0, -18)), jitter: 0.25f);
        ai.Move(60f, PartySplit, jitter: 0.25f);
        ai.Move(73.5f, PartySplitFeatherRain, jitter: 0.5f);
        ai.Move(77f, PartySplit, jitter: 0.25f);
    }

    // Resolved once on the real run and cached on `state`; a peer's replayed Run reads the
    // cached value instead of rolling, landing on the same spot as the host's real bots.
    private Placement GetSafeCardinal(UltimatePredationState state)
    {
        if (state.ResolvedSafeCardinal is { } resolved) return resolved;

        var cardinals = new List<SafePosition>
        {
            new(new(0, 0, -18), Geometry.LookAtCenterRotation[DirectionEnum.N]),
            new(new(0, 0, 18), Geometry.LookAtCenterRotation[DirectionEnum.S]),
            new(new(-18, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.W]),
            new(new(18, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.E]),
        };

        var finder = new CharacterFind<SafePosition>(cardinals);

        var unsafeGaruda = finder.InsideCircle(state.GarudaPlacement.Position, Geometry.WickedTornadoOuterRadius);
        var unsafeTitan = finder.InsideCircle(state.TitanPlacement.Position, 10); // Arbitrary value, just to be sure we're not next to Titan

        cardinals.RemoveAll(x => unsafeGaruda.Contains(x) || unsafeTitan.Contains(x));
        var chosen = state.Rng.NextObj(cardinals.ToArray()).Placement();
        state.ResolvedSafeCardinal = chosen;
        return chosen;
    }

    private Placement GetSafeForFirstSet(UltimatePredationState state, Placement safeCardinal)
    {
        if (state.ResolvedSafeFirstSet is { } resolved) return resolved;

        var left = GetSafeInSide(safeCardinal, 4, true, DeleteUnsafeFirstSet);
        var right = GetSafeInSide(safeCardinal, 4, false, DeleteUnsafeFirstSet);

        SafePosition position;

        if (left != null && right != null)
        {
            position = state.Rng.NextBool() ? left : right;
        }
        else if (left != null && right == null)
        {
            position = left;
        }
        else if (left == null && right != null)
        {
            position = right;
        }
        else
        {
            throw new Exception("[UltimatePredationAi.GetSafeForFirstSet] Was not able to find a safe position.");
        }

        var chosen = position.Placement();
        state.ResolvedSafeFirstSet = chosen;
        return chosen;
    }

    private Placement GetSafeForSecondSet(UltimatePredationState state, Placement safeCardinal)
    {
        if (state.ResolvedSafeSecondSet is { } resolved) return resolved;

        var left = GetSafeInSide(safeCardinal, 6, true, DeleteUnsafeSecondSet);
        var right = GetSafeInSide(safeCardinal, 6, false, DeleteUnsafeSecondSet);

        SafePosition position;

        if (left != null && right != null)
        {
            position = state.Rng.NextBool() ? left : right;
        }
        else if (left != null && right == null)
        {
            position = left;
        }
        else if (left == null && right != null)
        {
            position = right;
        }
        else
        {
            throw new Exception("[UltimatePredationAi.GetSafeForSecondSet] Was not able to find a safe position.");
        }

        var chosen = position.Placement();
        state.ResolvedSafeSecondSet = chosen;
        return chosen;
    }

    private SafePosition? GetSafeInSide(Placement placement, float finalOffset, bool negative, Action<List<SafePosition>> deleteUnsafe)
    {
        const int Steps = 10;
        var stepDistance = finalOffset / Steps;

        if (negative)
        {
            stepDistance *= -1;
        }

        var positions = Enumerable.Range(1, Steps + 1)
            .Select(x => SafePosition.FromPlacement(placement.MoveRight(x * stepDistance)))
            .ToList();

        deleteUnsafe(positions);

        if (positions.Count == 0)
        {
            return null;
        }

        var index = int.Clamp(positions.Count / 2, 0, positions.Count - 1);

#if DEBUG
        var str = string.Join('\n', positions);

        Plugin.Log.Debug($"[UltimatePredationAi.GetSafeInSide]\n" +
            $"{str}\n" +
            $"Chosen: {positions[index]} (Index {index})");
#endif

        return positions[index];
    }

    private void DeleteUnsafeFirstSet(List<SafePosition> list)
    {
        var finder = new CharacterFind<SafePosition>(list);

        var unsafeIfrit = finder.InsideActionAoe(ActionId.CrimsonCyclone, state.IfritPlacement);

        var unsafeLandslides = new List<IReadOnlyList<SafePosition>>();

        foreach (var rotation in Geometry.TitanLandslideOffsets)
        {
            var landslide = finder.InsideActionAoe(ActionId.LandslideLine, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation));
            unsafeLandslides.Add(landslide);
        }

        var unsafeTitan = unsafeLandslides.SelectMany(x => x);

        list.RemoveAll(x => unsafeIfrit.Contains(x) || unsafeTitan.Contains(x));
    }

    private void DeleteUnsafeSecondSet(List<SafePosition> list)
    {
        var finder = new CharacterFind<SafePosition>(list);

        var unsafeUltima = finder.InsideCircle(state.UltimaPlacement.Position, 10); // ActionId.CeruleumVent has a 8 EffectRange, but for safety we do 10 here

        var unsafeIfrit = new List<IReadOnlyList<SafePosition>>
            {
                finder.InsideActionAoe(ActionId.CrimsonCycloneAwaken, Geometry.CrimsonCycloneAwakenPlacements[0]),
                finder.InsideActionAoe(ActionId.CrimsonCycloneAwaken, Geometry.CrimsonCycloneAwakenPlacements[1])
            }.SelectMany(x => x);

        var unsafeLandslides = new List<IReadOnlyList<SafePosition>>();

        foreach (var rotation in Geometry.TitanLandslideAwakenOffsets)
        {
            var landslide = finder.InsideActionAoe(ActionId.LandslideAwaken, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation));
            unsafeLandslides.Add(landslide);
        }

        var unsafeTitan = unsafeLandslides.SelectMany(x => x);

        list.RemoveAll(x => unsafeUltima.Contains(x) || unsafeIfrit.Contains(x) || unsafeTitan.Contains(x));
    }

    private IAiMove PostDodges()
    {
        return AiMove.Create(
            new(-1.5f, -10),  // MT
            new(0, -8), // OT
            new(0, -8),   // H1
            new(0, -8),  // H2
            new(0, -8),   // M1
            new(0, -8), // M2
            new(0, 8),  // R1
            new(0, 8) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits1()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-4, 15),  // R1
            new(4, 15) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits2()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-10.5f, 8.5f),  // R1
            new(10.5f, 8.5f) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits3()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-15, -1),  // R1
            new(15, -1) // R2
            ).NaturalOrder();
    }

    private IAiMove EruptionBaits4()
    {
        return AiMove.Create(
            null, null, null, null, null, null,
            new(-13, -8.5f),  // R1
            new(13, -8.5f) // R2
            ).NaturalOrder();
    }

    private IAiMove LandslidesDodge()
    {
        const float Step = 0.25f;
        const float SearchRadius = 9f;
        const float WantedMargin = 1f;
        var stack = new Vector2(0, -18);

        var grid = new List<SafePosition>();
        for (var x = -SearchRadius - WantedMargin; x <= SearchRadius + WantedMargin; x += Step)
            for (var z = -SearchRadius - WantedMargin; z <= SearchRadius + WantedMargin; z += Step)
                grid.Add(new(new(stack.X + x, 0, stack.Y + z), 0));

        var hits = LandslideHits(grid);
        var unsafeSpots = hits.Select(x => x.Position2).ToList();

        float Margin(SafePosition spot)
            => unsafeSpots.Select(u => Vector2.Distance(u, spot.Position2)).DefaultIfEmpty(WantedMargin).Min();

        var best = grid
            .Where(x => !hits.Contains(x))
            .Where(x => Vector2.Distance(x.Position2, stack) <= SearchRadius)
            .Where(x => x.Position2.Length() <= Geometry.ArenaRadius - 1)
            .OrderByDescending(x => MathF.Min(Margin(x), WantedMargin))
            .ThenBy(x => Vector2.DistanceSquared(x.Position2, stack))
            .FirstOrDefault();

        return AiMove.All(best?.Position2 ?? stack);
    }

    private HashSet<SafePosition> LandslideHits(List<SafePosition> spots)
    {
        var finder = new CharacterFind<SafePosition>(spots);
        var hits = new HashSet<SafePosition>();

        if (state.ScenarioObjects.Titan is { } titan)
        {
            foreach (var offset in Geometry.TitanLandslideOffsets)
                hits.UnionWith(finder.InsideActionAoe(ActionId.LandslideLine, new(titan.Position, titan.Rotation + offset)));
            foreach (var offset in Geometry.TitanLandslideAwakenOffsets)
                hits.UnionWith(finder.InsideActionAoe(ActionId.LandslideAwaken, new(titan.Position, titan.Rotation + offset)));
        }

        var ultimaLines = world.Children.OfType<SimEnemy>()
            .Where(e => e.IsCasting && e.CastActionId == ActionId.LandslideLineUltima);
        foreach (var line in ultimaLines)
            hits.UnionWith(finder.InsideActionAoe(ActionId.LandslideLineUltima, line.Placement()));

        return hits;
    }

    private IAiMove PartySplit()
    {
        return AiMove.Create(
            new(5, -12f), // MT
            new(-5, -14f), // OT
            new(-5, -14f),   // H1
            new(-5, -14f),  // H2
            new(-5, -14f),   // M1
            new(-5, -14f), // M2
            new(-5, -14f),  // R1
            new(-5, -14f) // R2
            ).NaturalOrder();
    }

    private IAiMove PartySplitFeatherRain()
    {
        return AiMove.Create(
            new(5, -7.5f), // MT
            new(-5, -7.5f), // OT
            new(-5, -7.5f),   // H1
            new(-5, -7.5f),  // H2
            new(-5, -7.5f),   // M1
            new(-5, -7.5f), // M2
            new(-5, -7.5f),  // R1
            new(-5, -7.5f) // R2
            ).NaturalOrder();
    }

    private class SafePosition(Vector3 Position, float Rotation) : IPositioned
    {
        public Vector3 Position { get; } = Position;

        public float Rotation { get; } = Rotation;

        public Vector2 Position2 => new(Position.X, Position.Z);

        public static SafePosition FromPlacement(Placement placement)
        {
            return new(placement.Position, placement.Rotation);
        }

        public override string ToString()
        {
            return $"Position = {Position}; Rotation = {Rotation}";
        }
    }
}
