using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed class DsrP5DeathOfTheHeavensAi : IScenarioAi<Rolls<DsrP5DeathOfTheHeavensRolls>>
{
    public string Name => "NAUR: HRMTTMRH lineup, Dooms north, Dooms plant";

    private static readonly PartyRole[] Lineup =
    [
        PartyRole.RegenHealer, PartyRole.PhysRangedDps, PartyRole.MeleeDpsA, PartyRole.MainTank,
        PartyRole.OffTank, PartyRole.MeleeDpsB, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private const float ThordanHitboxRadius = 5f;
    private const float KnockbackStartRadius = 2.5f;
    private const float AfterKnockbackRadius = 18.5f;
    private const float MeteorStackRadius = 4f;

    private static readonly Vector2 SouthWestPuddle = new(-12.2f, 14.6f);

    private Rolls<DsrP5DeathOfTheHeavensRolls> rolls = null!;
    private SimWorld world = null!;
    private IReadOnlyDictionary<PartyRole, PlaystationMarker> markers = new Dictionary<PartyRole, PlaystationMarker>();

    public void Run(Rolls<DsrP5DeathOfTheHeavensRolls> rollsParam, SimWorld worldParam)
    {
        rolls = rollsParam;
        world = worldParam;
        markers = new Dictionary<PartyRole, PlaystationMarker>();
        var ai = new AiManager(world);

        ai.Move(0.5f, () => ByRole(TankInFrontPartyBehindThordan));
        ai.Move(10.8f, () => ByRole(LineupSpot), arrivalTime: 13.0f);
        ai.Move(14.1f, () => ByRole(DoomsStepNorth), arrivalTime: 15.0f);
        ai.Move(15.3f, () => ByRole(LightningStormSpot), arrivalTime: 20.5f);
        ai.Move(23.3f, () => ByRole(StepBehindTheSecondRing), jitter: 0.1f);
        ai.Move(25.1f, () => ByRole(WaitForMarkersSpot));
        world.Events.Add(31.23f, ReadMarkers);
        ai.Move(31.75f, () => ByRole(DoomAnchorSpot), jitter: 0f);
        ai.Move(31.75f, () => ByRole(NonDoomSpotAcrossPartner), jitter: 0f);
        world.Events.Add(35.9f, FaceAwayFromBothGazes);
        ai.Move(37.5f, () => ByRole(PuddleOrOwnSpokeAfterKnockback), jitter: 0f);
        ai.Move(39.4f, () => ByRole(MeteorStackSpot));
    }

    private Vector3 Rel(float east, float south)
    {
        return rolls.Guerrique.Apply(new Vector3(east, 0f, south));
    }

    private Vector3 Rel(Vector2 spot) => Rel(spot.X, spot.Y);

    private void ReadMarkers() => markers = rolls.Markers(DsrP5DeathOfTheHeavensScenario.Circles(world, rolls));

    private SimEnemy? Enemy(uint bnpcBaseId) =>
        world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == bnpcBaseId);

    private static int LineupIndex(PartyRole role) => Array.IndexOf(Lineup, role);

    private bool IsDoomed(PartyRole role) => rolls.Doom.Holds(role);

    private int LineNumber(PartyRole role) =>
        Lineup.Where(r => IsDoomed(r) == IsDoomed(role)).ToList().IndexOf(role);

    private static Vector3? TankInFrontPartyBehindThordan(PartyRole role) =>
        role == PartyRole.MainTank
            ? new Vector3(0f, 0f, ThordanHitboxRadius)
            : Compass.AtBearing(((int)role - 4) * 15f * MathF.PI / 180f, ThordanHitboxRadius);

    private Vector3? LineupSpot(PartyRole role) => Rel((LineupIndex(role) - 3.5f) * 2.4f, 0f);

    private Vector3? DoomsStepNorth(PartyRole role) => Rel((LineupIndex(role) - 3.5f) * 2.4f, IsDoomed(role) ? -2f : 2f);

    private Vector3? LightningStormSpot(PartyRole role) => (IsDoomed(role), LineNumber(role)) switch
    {
        (true, 0) => Rel(-12.5f, 0f),
        (true, 1) => Rel(-11.5f, -15.5f),
        (true, 2) => Rel(11.5f, -15.5f),
        (true, _) => Rel(12.5f, 0f),
        (false, 0) => Rel(-19f, 0f),
        (false, 1) => Rel(-12.2f, 14.6f),
        (false, 2) => Rel(12.2f, 14.6f),
        (false, _) => Rel(19f, 0f),
    };

    private Vector3? StepBehindTheSecondRing(PartyRole role) => (IsDoomed(role), LineNumber(role)) switch
    {
        (true, 0) => Rel(-6f, 0f),
        (true, 1) => Rel(-6f, -9.5f),
        (true, 2) => Rel(6f, -9.5f),
        (true, _) => Rel(6f, 0f),
        (false, 0) => Rel(-15.5f, 6f),
        (false, 1) => Rel(-8f, 10f),
        (false, 2) => Rel(8f, 10f),
        (false, _) => Rel(15.5f, 6f),
    };

    private Vector3? WaitForMarkersSpot(PartyRole role) => (IsDoomed(role), LineNumber(role)) switch
    {
        (true, 0) => Rel(-5f, 0f),
        (true, 1) => Rel(-1.5f, 1.5f),
        (true, 2) => Rel(1.5f, 1.5f),
        (true, _) => Rel(5f, 0f),
        (false, var n) => Rel(-1.5f + n, -2.5f),
    };

    private List<PartyRole> MarkedInLineup(PlaystationMarker marker, bool doomed) =>
        Lineup.Where(r => IsDoomed(r) == doomed && markers.TryGetValue(r, out var m) && m == marker).ToList();

    private Vector2 DoomAnchorDirection(PartyRole role)
    {
        var circles = MarkedInLineup(PlaystationMarker.Circle, doomed: true);
        if (circles.Contains(role)) return circles.IndexOf(role) == 0 ? new Vector2(-1f, 0f) : new Vector2(1f, 0f);
        var anchors = Lineup.Where(r => IsDoomed(r) && !circles.Contains(r)).ToList();
        var southWest = Vector2.Normalize(SouthWestPuddle);
        return anchors.IndexOf(role) == 0 ? southWest : southWest with { X = -southWest.X };
    }

    private Vector3? DoomAnchorSpot(PartyRole role) =>
        IsDoomed(role) ? Rel(DoomAnchorDirection(role) * KnockbackStartRadius) : null;

    private Vector3? NonDoomSpotAcrossPartner(PartyRole role)
    {
        if (IsDoomed(role) || !markers.TryGetValue(role, out var marker)) return null;
        if (marker == PlaystationMarker.Cross)
            return MarkedInLineup(PlaystationMarker.Cross, doomed: false).IndexOf(role) == 0 ? Rel(0f, -KnockbackStartRadius) : Rel(0f, KnockbackStartRadius);
        if (MarkedInLineup(marker, doomed: true) is not [var partner]) return null;
        return -Vector3.Normalize(Rel(DoomAnchorDirection(partner))) * KnockbackStartRadius;
    }

    private void FaceAwayFromBothGazes()
    {
        var thordan = Enemy(DsrConstants.BNpcBaseId.KingThordanP5)?.Position ?? Vector3.Zero;
        var gazes = new[] { thordan, rolls.Eye.Apply(new Vector3(0f, 0f, -DsrConstants.Geometry.P5EyeRadius)) };
        foreach (var bot in world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList())
        {
            bot.StopMoving();
            var facing = Enumerable.Range(0, 72).Select(step => step * MathF.PI / 36f)
                .MaxBy(angle => gazes.Min(gaze => AngleFrom(bot.Position, angle, gaze)));
            bot.Face(bot.Position + new Vector3(MathF.Sin(facing), 0f, MathF.Cos(facing)));
        }
    }

    private static float AngleFrom(Vector3 from, float facing, Vector3 target)
    {
        var toTarget = MathF.Atan2(target.X - from.X, target.Z - from.Z);
        var delta = MathF.Abs(toTarget - facing) % (2f * MathF.PI);
        return delta > MathF.PI ? 2f * MathF.PI - delta : delta;
    }

    private Vector3? PuddleOrOwnSpokeAfterKnockback(PartyRole role)
    {
        if (world.Party.Get(role) is not { } member || member.Position.LengthSquared() < 1f) return null;
        var spoke = Vector3.Normalize(member.Position with { Y = 0f });
        var puddles = Puddles().ToList();
        return IsDoomed(role) && puddles.Count > 0
            ? puddles.MinBy(puddle => Vector3.DistanceSquared(puddle, member.Position))
            : spoke * AfterKnockbackRadius;
    }

    private IEnumerable<Vector3> Puddles() => world.Children.OfType<SimEventObject>()
        .Where(o => o.IsAlive && o.EObjRowId == DsrConstants.EObjId.WingsOfSalvationPuddle)
        .Select(o => o.Position);

    private Vector3? MeteorStackSpot(PartyRole role) =>
        world.Party.Get(role) is { } member && member.Position.LengthSquared() > 1f
            ? Vector3.Normalize(member.Position with { Y = 0f }) * MeteorStackRadius
            : null;

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at) =>
        AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}
