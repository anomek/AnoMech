using System;
using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Scenarios.Fru.P25Intermission;

public sealed class FruP25IntermissionSettings
{
    public int CrystalBreakSpeed { get; set; } = 1;
}

public sealed class FruP25IntermissionState(FruP25IntermissionSettings settings)
{
    public float BreakAt { get; } = FruP25IntermissionTimeline.FirstBlizzardAt + (settings.CrystalBreakSpeed switch { 0 => 6f, 2 => 14f, _ => 10f });
    public bool SpreadReady { get; set; }
    public bool LightsBroken { get; set; }
    public List<Hazard> Hazards { get; } = [];

    public static Vector3 At(float octant, float radius)
        => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

    public sealed record Hazard(Vector3 Position, float Rotation, float Radius, float ActiveAt, float EndsAt, bool Cone = false, bool Puddle = false)
    {
        public bool Contains(Vector3 point, float margin = 0f)
        {
            var offset = point - Position;
            if (!Cone) return offset.Length() <= Radius + margin;
            var forward = offset.X * MathF.Sin(Rotation) + offset.Z * MathF.Cos(Rotation);
            var side = MathF.Abs(offset.X * MathF.Cos(Rotation) - offset.Z * MathF.Sin(Rotation));
            return forward >= -margin && forward <= 50f + margin && side <= MathF.Max(0, forward) * MathF.Tan(MathF.PI / 18) + margin;
        }
    }
}
