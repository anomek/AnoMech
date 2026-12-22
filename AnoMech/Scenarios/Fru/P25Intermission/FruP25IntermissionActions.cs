using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;

namespace AnoMech.Scenarios.Fru.P25Intermission;

public static class FruP25IntermissionActions
{
    public const uint StormId = 40256;
    public const uint RayId = 40257;
    public const uint BlizzardId = 40262;
    public const uint EndlessIceAgeId = 40259;
    public const uint AbsoluteZeroCastId = 40224;
    public const uint SwellingFrostId = 40225;
    // UNVERIFIED retail status row: this Deep Freeze supplies the matching ice visual and action/movement lock.
    public const ushort DeepFreezeId = 2252;

    public static readonly EnemyAction AbsoluteZero = new(40333)
    {
        Effects = [Damage()],
    };
    public static readonly EnemyAction SwellingFrost = new(SwellingFrostId)
    {
        // UNVERIFIED slide speed; the observed displacement is ten yalms.
        Effects = [Damage(), Push(10f, 20f, pushDelay: 0f), ApplyStatus(DeepFreezeId, FruP25IntermissionTimeline.FreezeDuration)],
        Timing = new() { DamageDelay = 0.3f },
    };

    public static readonly EnemyAction Storm = new(StormId)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.3f },
        DeathExplanation = "did not leave the Hiemal Storm bait",
    };
    public static readonly EnemyAction Blizzard = new(BlizzardId)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = MathF.PI / 18 },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.3f },
        DeathExplanation = "stood in a dark crystal's Sinbound Blizzard cone",
    };
    public static readonly EnemyAction Ray = new(RayId)
    {
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.3f },
        DeathExplanation = "did not move away from a Hiemal Ray drop",
    };
    public static readonly EnemyAction EndlessIceAge = new(EndlessIceAgeId)
    {
        Effects = [Damage(Lethal)],
        DeathExplanation = "the crystals were not broken before Endless Ice Age",
    };
}
