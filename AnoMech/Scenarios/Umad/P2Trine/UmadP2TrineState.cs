using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad.P2Trine;

public sealed class UmadP2TrineStateOverrides
{
    public int? Pattern { get; set; }
    public bool? LeftWing { get; set; }
    public bool? CenterPointsRight { get; set; }
}

public sealed record TrineTriangle(Vector2 Center, bool PointsRight)
{
    public const float Circumradius = 5.7735027f;
    internal Placement PreviewPlacement => new(new(Center.X, 0, Center.Y), PointsRight ? MathF.PI / 2 : -MathF.PI / 2);
    private SimEventObject? preview;
    internal void BindPreview(SimEventObject? value) => preview = value;
    public IReadOnlyList<Vector2> Vertices => preview is { IsAlive: true }
        ? VerticesOf(preview)
        : VerticesAt(PreviewPlacement);

    public static IReadOnlyList<Vector2> VerticesOf(SimEventObject triangle)
        => triangle.VisualTransform is { } transform
            ? TipsAt(transform).Select(tip => new Vector2(tip.X, tip.Z)).ToArray()
            : [];

    internal static IReadOnlyList<Vector2> VerticesAt(Placement placement)
        => TipsAt(Matrix4x4.CreateRotationY(placement.Rotation) * Matrix4x4.CreateTranslation(placement.Position))
            .Select(tip => new Vector2(tip.X, tip.Z)).ToArray();

    // Both falling previews point south at zero yaw. The shared transform supplies the turn exactly once.
    private static readonly Vector3[] LocalTips =
        [new(0, 0, Circumradius), new(-5, 0, -Circumradius / 2), new(5, 0, -Circumradius / 2)];

    internal static IReadOnlyList<Vector3> TipsAt(Matrix4x4 transform)
        => LocalTips.Select(tip => Vector3.Transform(tip, transform)).ToArray();

    public uint ObjectId => PointsRight ? 0x1EBFB2u : 0x1EBFB3u;
}

public sealed class UmadP2TrineState
{
    public const int PatternCount = 3;
    private static readonly int[][] Waves =
    [
        [0, 2, 1, 0, 0, 2],
        [0, 0, 0, 2, 1, 2],
        [2, 2, 0, 0, 0, 1],
    ];
    public int Pattern { get; }
    public bool LeftWing { get; }
    public bool CenterPointsRight { get; }
    public IReadOnlyList<TrineTriangle> Triangles { get; }
    private static readonly IReadOnlyList<TrineTriangle> OuterTriangles =
    [
        new(new(-11.547005f, -10), true),
        new(new(2.8867513f, -15), true),
        new(new(14.433757f, -5), false),
        new(new(11.547005f, 10), true),
        new(new(-2.8867513f, 15), false),
        new(new(-14.433757f, 5), true),
    ];

    public UmadP2TrineState(Rng rng, UmadP2TrineStateOverrides settings)
    {
        Pattern = settings.Pattern ?? rng.NextInt(PatternCount);
        LeftWing = settings.LeftWing ?? rng.NextBool();
        CenterPointsRight = settings.CenterPointsRight ?? rng.NextBool();
        if (Pattern is < 0 or >= PatternCount) throw new ArgumentOutOfRangeException(nameof(settings.Pattern));
        Triangles = [.. OuterTriangles.Select(t => new TrineTriangle(t.Center, t.PointsRight)), new(Vector2.Zero, CenterPointsRight)];
    }

    public int WaveOf(int triangle)
    {
        if (triangle is < 0 or > 6) throw new ArgumentOutOfRangeException(nameof(triangle));
        if (triangle == 6) return 2;
        return Waves[Pattern][triangle];
    }

    public IReadOnlyList<Vector2> WaveVertices(int wave)
        => Triangles.Where((_, i) => WaveOf(i) == wave).SelectMany(t => t.Vertices).ToArray();
}
