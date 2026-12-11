using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

public sealed class DsrP5WrathOfTheHeavensAi : IScenarioAi<Rolls<DsrP5WrathOfTheHeavensRolls>>
{
    public string Name => "Stack on Vidofnir's side, blue NW, Altar Flare kited south";

    private static readonly float[] PartyProteanBearings = [70f, 100f, 125f, 150f];
    private const float ThordanHitboxRadius = 5f;
    private const float PartyProteanRadius = 12f;
    private const float OuterProteanRadius = 18f;
    private const float WallRadius = 20f;
    private const float PuddleLaneRadius = 17f;
    private static readonly Vector2 EmptyDimensionGroup = new(2f, -5f);

    private Rolls<DsrP5WrathOfTheHeavensRolls> rolls = null!;

    public void Run(Rolls<DsrP5WrathOfTheHeavensRolls> rollsParam, SimWorld world)
    {
        rolls = rollsParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(TankInFrontPartyBehindThordan));
        ai.Move(12.75f, () => ByRole(WrathSpot));
        ai.Move(18.5f, () => ByRole(ProteanSpot), jitter: 0.1f);
        ai.Move(24.3f, () => ByRole(role => role == rolls.AltarFlare.Holder() ? RelTowardGrinnaux(new Vector2(-4f, 6f)) : null), jitter: 0.1f, arrivalTime: 28.0f);
        ai.Move(24.3f, () => ByRole(EmptyDimensionSpotUnlessBusy));
        ai.Move(24.3f, () => ByRole(role => role == rolls.Cauterize ? EmptyDimensionSpot(role) : null), arrivalTime: 29.5f);
        ai.Move(25.5f, () => ByRole(role => role == rolls.LiquidHeaven ? FirstPuddleLaneSpot() : null), jitter: 0.1f);
        ai.Move(26.7f, () => ByRole(role => role == rolls.LiquidHeaven ? SecondPuddleLaneSpot() : null), jitter: 0.1f);
        ai.Move(27.8f, () => ByRole(role => role == rolls.LiquidHeaven ? LastPuddleSpot() : null), jitter: 0.1f);
        ai.Move(28.7f, () => ByRole(role => role == rolls.AltarFlare.Holder() ? EmptyDimensionSpot(role) : null));
        ai.Move(28.95f, () => ByRole(role => role == rolls.LiquidHeaven ? EmptyDimensionSpot(role) : null));
    }

    private Vector3 Rel(float east, float south) => rolls.Vedrfolnir.Apply(new Vector3(east, 0f, south));

    private Vector3 RelTowardGrinnaux(Vector2 spot) => Rel(spot.X, rolls.GrinnauxSide.WithVedrfolnir ? spot.Y : -spot.Y);

    private Vector3 Rel(Vector2 spot) => Rel(spot.X, spot.Y);

    private static Vector2 AtBearing(float degrees, float radius)
    {
        var p = Compass.AtBearing(degrees * MathF.PI / 180f, radius);
        return new Vector2(p.X, p.Z);
    }

    private static IEnumerable<PartyRole> Lineup => Enum.GetValues<PartyRole>();

    private List<PartyRole> StackedOnVidofnirsSide() => Lineup.Where(r => !rolls.IsOuter(r)).ToList();

    private List<PartyRole> ProteansOnVidofnirsSide() => StackedOnVidofnirsSide().Where(r => r != rolls.Cauterize).ToList();

    private static Vector3? TankInFrontPartyBehindThordan(PartyRole role)
    {
        if (role == PartyRole.MainTank) return new Vector3(0f, 0f, ThordanHitboxRadius);
        var p = AtBearing(((int)role - 4) * 15f, ThordanHitboxRadius);
        return new Vector3(p.X, 0f, p.Y);
    }

    private Vector3? WrathSpot(PartyRole role)
    {
        if (role == rolls.IgnasseTether) return Rel(AtBearing(210f, WallRadius));
        if (role == rolls.VellguineTether) return Rel(AtBearing(150f, WallRadius));
        if (role == rolls.SkywardLeap) return Rel(AtBearing(295f, WallRadius));
        return Rel(19f, -3f + 1.5f * StackedOnVidofnirsSide().IndexOf(role));
    }

    private Vector3? ProteanSpot(PartyRole role)
    {
        if (role == rolls.IgnasseTether) return Rel(AtBearing(270f, OuterProteanRadius));
        if (role == rolls.VellguineTether) return Rel(AtBearing(225f, OuterProteanRadius));
        if (role == rolls.SkywardLeap) return Rel(AtBearing(300f, OuterProteanRadius));
        if (role == rolls.Cauterize) return RelTowardGrinnaux(new Vector2(0f, 19.5f));
        return RelTowardGrinnaux(AtBearing(ProteanBearing(role), PartyProteanRadius));
    }

    private float ProteanBearing(PartyRole role) => PartyProteanBearings[ProteansOnVidofnirsSide().IndexOf(role)];

    private Vector3 FirstPuddleLaneSpot() => RelTowardGrinnaux(AtBearing(ProteanBearing(rolls.LiquidHeaven), PuddleLaneRadius));

    private Vector3 SecondPuddleLaneSpot() => RelTowardGrinnaux(SecondPuddleLanePoint());

    private Vector2 SecondPuddleLanePoint() => AtBearing(ProteanBearing(rolls.LiquidHeaven) - 25f, PuddleLaneRadius);

    private Vector3 LastPuddleSpot() =>
        RelTowardGrinnaux(EmptyDimensionGroup + Vector2.Normalize(SecondPuddleLanePoint() - EmptyDimensionGroup) * 8f);

    private Vector3? EmptyDimensionSpotUnlessBusy(PartyRole role) =>
        role == rolls.AltarFlare.Holder() || role == rolls.LiquidHeaven || role == rolls.Cauterize ? null : EmptyDimensionSpot(role);

    private Vector3? EmptyDimensionSpot(PartyRole role)
    {
        if (!rolls.IsThunderstruck(role)) return RelTowardGrinnaux(EmptyDimensionGroup);
        var west = Lineup.First(rolls.IsThunderstruck) == role;
        return RelTowardGrinnaux(west ? new Vector2(-3f, -12.5f) : new Vector2(4.5f, -11.5f));
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
