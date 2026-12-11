using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Scenarios;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// One line of eruptions rolling out of an exaflare, Rotation its heading.
public sealed record ExaflareLine(float Rotation, IReadOnlyList<Vector3> Steps);

// Erupts once where it starts, then rolls out forward and to both sides, never back.
public sealed record Exaflare(Placement Start, IReadOnlyList<ExaflareLine> Lines);

// Thordan's sword glows red (Flames of Ascalon, get out) or blue (Ice of Ascalon, get in). Three
// exaflares sit on an 8y triangle with one corner behind Thordan, each heading one of the eight
// ways, and their lines roll 7y a step until they're past the arena. Exactly one start is never
// reached by another exaflare's lines, and that exaflare's own lines reach one of the other
// starts; every layout that does so is equally likely.
public sealed class DsrP7ExaflaresEdgeState
{
    private const float StartRadius = 8f;
    private const float StepLength = 7f;
    private const float LastStepRadius = 33f;
    private const float SafeClearance = 7f;

    public static readonly Direction ThordanFacing = Direction.N;

    private static readonly IReadOnlyList<IReadOnlyList<Exaflare>> Layouts =
        [.. Direction.All.SelectMany(a => Direction.All.SelectMany(b => Direction.All.Select(c => BuildLayout([a, b, c]))))
            .Where(IsValid)];

    public bool FlamesOfAscalon { get; }
    public IReadOnlyList<Exaflare> Exaflares { get; }
    public Exaflare SafeExaflare => Exaflares.Single(e => IsSafe(Exaflares, e));

    public DsrP7ExaflaresEdgeState(Rng rng, DsrP7ExaflaresEdgeStateOverrides overrides)
    {
        FlamesOfAscalon = overrides.FlamesOfAscalon ?? rng.NextBool();
        Exaflares = Layouts[rng.Next(Layouts.Count)];
    }

    private static IReadOnlyList<Exaflare> BuildLayout(Direction[] headings)
    {
        var behind = ThordanFacing.Flip();
        return [.. headings.Select((heading, i) => BuildExaflare(behind.RotateRad(i * 2f * MathF.PI / 3f), heading))];
    }

    private static bool IsValid(IReadOnlyList<Exaflare> layout) =>
        layout.Where(e => IsSafe(layout, e)).ToList() is [var safe] && layout.Any(other => other != safe && Reaches(safe, other));

    private static bool IsSafe(IReadOnlyList<Exaflare> layout, Exaflare exaflare) =>
        !layout.Any(other => other != exaflare && Reaches(other, exaflare));

    private static bool Reaches(Exaflare from, Exaflare to) =>
        from.Lines.SelectMany(line => line.Steps).Any(step => Vector3.Distance(step, to.Start.Position) <= SafeClearance);

    private static Exaflare BuildExaflare(Direction corner, Direction heading)
    {
        var start = corner.Apply(new Vector3(0f, 0f, -StartRadius));
        var lines = new[] { heading, heading.Rotate(-2), heading.Rotate(2) }.Select(line => BuildLine(start, line));
        return new Exaflare(new Placement(start, RotationOf(heading)), [.. lines]);
    }

    private static ExaflareLine BuildLine(Vector3 start, Direction heading)
    {
        var step = heading.Apply(new Vector3(0f, 0f, -StepLength));
        var steps = new List<Vector3>();
        for (var at = start + step; at.Length() <= LastStepRadius; at += step) steps.Add(at);
        return new ExaflareLine(RotationOf(heading), steps);
    }

    public static float RotationOf(Direction heading) => MathF.PI - heading.RadiansFromNorth;
}
