namespace AnoMech.Scenarios.Fru.P25Intermission;

public static class FruP25IntermissionTimeline
{
    public const float AbsoluteZeroAt = 10.9f;
    public const float KnockbackAt = 13.2f;
    public const float FreezeDuration = 4f;
    public const float ThawAt = KnockbackAt + FreezeDuration;
    public const float CrystalsAt = ThawAt + 3.9f;
    public const float EndlessIceAgeAt = CrystalsAt + 4.7f;
    // UNVERIFIED subsecond alignment: video-measured first telegraphs after the crystal-spawn transition.
    public const float FirstBlizzardAt = CrystalsAt + 9f;
    public const float FirstStormAt = FirstBlizzardAt + 1f;
    public const float RayTethersAt = FirstBlizzardAt + 7.8f;
    public const float FirstRayAt = FirstBlizzardAt + 8.8f;
    public const float FinishAt = EndlessIceAgeAt + 38.5f;
}
