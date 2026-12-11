using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P2DiamondDust;

public sealed class FruP2DiamondDustScenario : IScenario<FruP2DiamondDustRolls>
{
    public string Name => "Diamond Dust";
    public IPhase Phase => FruZone.P2;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP2DiamondDustAi(), new FruP2DiamondDustJpAi()];

    public static float HolyAt(int wave) => 31.7f + wave * (4.7f / 3f);
    public const int HolyWaves = 4;
    public const float PuddleShowsAfterHoly = 0.9f;
    public const float PuddleFadesAfterShowing = 10.86f;
    public static float PuddleFadesAt(int wave) => HolyAt(wave) + PuddleShowsAfterHoly + PuddleFadesAfterShowing;
    public const float IceStart = 40.17f;
    public const float IceEnd = 52.45f;

    // Octants clockwise from north.
    public static Vector3 Point(float octant, float radius)
        => new(MathF.Sin(octant * MathF.PI / 4) * radius, 0, -MathF.Cos(octant * MathF.PI / 4) * radius);

    // UNVERIFIED: no pull has anyone in a live puddle. Retail players are still within 6y of one
    // up to 1.23s after it shows, unhurt, so it arms no sooner than that.
    private const float PuddleArmsAfterShowing = 1.5f;
    private const float PuddleLastsAfterShowing = 14.1f;

    private SimWorld world = null!;
    private Rolls<FruP2DiamondDustRolls> rolls = null!;
    private SimEnemy? usurper, mirror;
    private readonly FruHolyPuddles puddles = new();

    public void Run(SimWorld worldParam, Rolls<FruP2DiamondDustRolls> rollsParam, int? selectedAi)
    {
        world = worldParam;
        rolls = rollsParam;
        puddles.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<Rolls<FruP2DiamondDustRolls>>)AiStrats[idx]).Run(rolls, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(0.6f, () => usurper?.SetModelState(4));
        world.Events.Add(0.68f, () => DashStart(usurper, UsurperOpeningSpot));
        world.Events.Add(1.35f, () => DashArrive(usurper, UsurperOpeningSpot));
        world.Events.Add(1.67f, () => usurper?.TurnTo(MathF.PI));
        world.Events.Add(2f, () => usurper?.Cast(ActionId.MirrorImage, animationLock: 2.1f));
        world.Events.Add(7.05f, () => world.Map.AddEffect(MapEffect.DiamondDustStart, MapEffect.DiamondDust));
        world.Events.Add(7.1f, () => usurper?.VoiceLine(VoiceLineId.DiamondDust));
        world.Events.Add(7.1f, () => usurper?.Cast(Actions.DiamondDust));
        world.Events.Add(8.33f, ShowMirror);
        world.Events.Add(11.15f, () => world.Map.AddEffect(MapEffect.DiamondDustEnd, MapEffect.DiamondDust));
        world.Events.Add(14.65f, () => DropIcicles(0));
        world.Events.Add(14.78f, () => mirror?.TurnTo(MathF.PI));
        world.Events.Add(14.95f, () => mirror?.VoiceLine(rolls.Kick.VoiceLine));
        world.Events.Add(14.95f, () => mirror?.Cast(rolls.Kick.Action));
        world.Events.Add(15.13f, () => usurper?.SetTargetable(false));
        world.Events.Add(15.13f, MarkFrigidStones);
        world.Events.Add(15.22f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        world.Events.Add(15.93f, () => mirror?.SetModeAttributeFlags(0xF9));
        world.Events.Add(18.7f, () => DropIcicles(1));
        world.Events.Add(21.7f, HouseOfLight);
        world.Events.Add(22.33f, () => mirror?.SetModeAttributeFlags(0xFC));
        world.Events.Add(22.7f, () => DropIcicles(2));
        world.Events.Add(23.3f, DropFrigidStones);
        world.Events.Add(24.48f, () => DashStart(mirror, rolls.MirrorPosition));
        world.Events.Add(25.15f, () => DashArrive(mirror, rolls.MirrorPosition));
        world.Events.Add(25.33f, () => usurper?.SetPosition(new Placement(Vector3.Zero, 0f)));
        world.Events.Add(25.46f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(25.6f, () => mirror?.Face(Vector3.Zero));
        world.Events.Add(25.8f, () => mirror?.Cast(ActionId.SinboundHolyCast, animationLock: 3.1f));
        world.Events.Add(27.6f, () => usurper?.Cast(Actions.HeavenlyStrike));
        world.Events.Add(30.65f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        for (var wave = 0; wave < HolyWaves; wave++)
        {
            var w = wave;
            var showsAt = HolyAt(w) + PuddleShowsAfterHoly;
            world.Events.Add(HolyAt(w) - FruHolyPuddles.SnapshotBeforeHit, SnapshotHolyTargets);
            world.Events.Add(HolyAt(w), () => SinboundHoly(w));
            world.Events.Add(showsAt, () => puddles.Show(world, w));
            world.Events.Add(PuddleFadesAt(w), () => puddles.Fade(w));
            world.Events.Add(showsAt + PuddleLastsAfterShowing, () => puddles.Remove(w));
        }
        world.Events.Add(32.75f, () => usurper?.SetPosition(new Placement(rolls.GazePosition, 0f).Face(Vector3.Zero)));
        world.Events.Add(32.87f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(34.9f, TurnUsurperToLightAndMirrorToIce);
        world.Events.Add(40.05f, () => usurper?.CastFromHelper(Actions.ShiningArmor));
        world.Events.Add(40.05f, () => mirror?.CastFromHelper(ActionId.FrostArmor, animationLock: 2.1f));
        world.Events.Add(IceStart, () => mirror?.SetModeAttributeFlags(0xF0));
        world.Events.Add(IceStart, FreezeTheFloor);
        world.Events.Add(42.9f, () => mirror?.SetModeAttributeFlags(0xF3));
        world.Events.Add(43f, () => usurper?.PlayActionTimeline(TimelineId.UsurperHide));
        world.Events.Add(43f, () => mirror?.VoiceLine(rolls.Twin.VoiceLine));
        world.Events.Add(43f, () => mirror?.Cast(rolls.Twin.First));
        world.Events.Add(47.28f, () => mirror?.SetModelState(5));
        world.Events.Add(48.57f, () => mirror?.SetModeAttributeFlags(0xF0));
        world.Events.Add(48.65f, () => mirror?.Cast(rolls.Twin.Second));
        world.Events.Add(49.54f, () => mirror?.SetModelState(0));
        world.Events.Add(51.62f, () => mirror?.SetVisibleInEnemyList(false));
        world.Events.Add(51.74f, () => mirror?.PlayActionTimeline(TimelineId.MirrorHide));
        world.Events.Add(52.17f, () => world.Map.AddEffect(MapEffect.ThawFloor, MapEffect.P2Platform));
        world.Events.Add(52.17f, () => usurper?.SetPosition(new Placement(Vector3.Zero, MathF.PI)));
        world.Events.Add(52.17f, () => usurper?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(52.17f, () => usurper?.SetTargetable(true));
    }

    private void SpawnActors()
    {
        usurper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.UsurperP2,
            NameId: BNpcNameId.Usurper,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0xF0,
            LayoutId: LayoutId.UsurperP2));
        mirror = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.FrozenMirror,
            NameId: BNpcNameId.FrozenMirror,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0xFC,
            LayoutId: LayoutId.FrozenMirror));
    }

    private void ShowMirror()
    {
        mirror?.PlayActionTimeline(TimelineId.MirrorShow);
        mirror?.SetVisibleInEnemyList(true);
    }

    private void MarkFrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (rolls.FrigidStones.Contains(role) && world.Party.Get(role) is { } member && member.IsAlive())
                member.AttachLockonVfx(LockonId.FrigidStone);
    }

    private void DropIcicles(int wave)
    {
        foreach (var position in rolls.Icicles(wave))
            usurper?.CastFromHelper(Actions.IcicleImpact, position, at: new Placement(position, 0f).Face(Vector3.Zero));
    }

    // On the four nearest the Usurper's spot at the center.
    private void HouseOfLight()
    {
        var baits = world.Party.ActiveMembers().OrderBy(m => m.Position.LengthSquared()).Take(4).ToList();
        foreach (var bait in baits)
            usurper?.CastFromHelper(Actions.HouseOfLightDiamondDust, at: new Placement(Vector3.Zero, 0f).Face(bait.Position));
    }

    private void DropFrigidStones()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (rolls.FrigidStones.Contains(role) && world.Party.Get(role) is { } target && target.IsAlive())
                usurper?.CastFromHelper(Actions.FrigidStone, target.Position, at: new Placement(target.Position, 0f));
    }

    private static readonly Vector3 UsurperOpeningSpot = new(0, 0, 5);

    // Retail's move to a spot: the actor turns to it and plays the unnamed action aimed there, the
    // server puts it on the spot ~0.67s later still facing the way it went, and it turns after.
    private static void DashStart(SimEnemy? who, Vector3 destination)
    {
        if (who is null) return;
        who.TurnTo(who.Placement().Face(destination).Rotation);
        who.Cast(ActionId.Unnamed, destination, animationLock: 1.1f);
    }

    private static void DashArrive(SimEnemy? who, Vector3 destination)
        => who?.SetPosition(new Placement(destination, who.Rotation));

    private const float NeedlesAfterStone = 2.03f;

    private void LeaveStarWhereFrigidStoneLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.FrigidStone) return;
        var star = resolved.Origin.Position;
        world.Events.Add(NeedlesAfterStone, () => FrigidNeedles(star));
    }

    // Each stone leaves a star: a circle and an eight-way cross, the cross's diagonals cast by a
    // helper turned 45°.
    private void FrigidNeedles(Vector3 star)
    {
        foreach (var (action, rotation) in new[] { (Actions.FrigidNeedleCross, -MathF.PI / 4f), (Actions.FrigidNeedleCross, 0f), (Actions.FrigidNeedleCircle, 0f) })
            usurper?.CastFromHelper(action, at: new Placement(star, rotation));
    }

    private static readonly PartyRole[] Healers = [PartyRole.RegenHealer, PartyRole.ShieldHealer];

    private void SnapshotHolyTargets()
    {
        foreach (var role in Healers)
            if (world.Party.Get(role) is { } healer && healer.IsAlive()) puddles.Snapshot(healer);
    }

    // From the first icicle wave's spots.
    private void SinboundHoly(int wave)
    {
        var reflectionSpots = rolls.Icicles(0).ToList();
        for (var i = 0; i < Healers.Length; i++)
        {
            if (world.Party.Get(Healers[i]) is not { } healer || !healer.IsAlive()) continue;
            mirror?.CastFromHelper(Actions.SinboundHoly, healer, at: new Placement(reflectionSpots[i], 0f).Face(Vector3.Zero));
            puddles.Drop(wave, healer, HolyAt(wave) + PuddleShowsAfterHoly + PuddleArmsAfterShowing);
        }
    }

    // The Usurper turns to light at the gaze spot, the Mirror to ice for the Twin cleaves.
    private void TurnUsurperToLightAndMirrorToIce()
    {
        mirror?.ActorControl.Transform(MirrorIceBNpcState);
        mirror?.AddStatus(TransfigurationStatus, statusParam: MirrorIceTransformation);
        if (usurper is { } boss) world.Map.DirectorUpdate(0x80000027U, 0x4U, 0x2U, UsurperBattleTalk, boss.EntityId);
        usurper?.SetModeAttributeFlags(0xFC);
        usurper?.ActorControl.Transform(UsurperLightBNpcState);
        usurper?.AddStatus(TransfigurationStatus, statusParam: UsurperLightTransformation);
    }

    // The player slides on their own, by Thin Ice's param; the strat slides the bots.
    private void FreezeTheFloor()
    {
        world.Map.AddEffect(MapEffect.FreezeFloor, MapEffect.P2Platform);
        foreach (var member in world.Party.ActiveMembers())
            member.AddStatus(StatusId.ThinIce, IceEnd - IceStart, statusParam: ThinIceSlideParam);
    }

    public void OnActionResolved(ActionResolved resolved) => LeaveStarWhereFrigidStoneLanded(resolved);

    public void Tick(float delta, float elapsed)
    {
        puddles.BleedWhoeverStandsIn(world, elapsed, "stepped in a Sinbound Holy puddle");
    }
}
