using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

// DSR P5 from just before Death of the Heavens to the Meteor Circles: Doom on four, Heavy Impact's
// rings walking out from Guerrique while Lightning Storm spreads everyone around the dives, the
// cleansing puddles Wings of Salvation leaves where the non-Dooms stood, then the markers' Burning
// Chains broken by Faith Unmoving's knockback under the two gazes, and Heavensflame's spreads.
public sealed class DsrP5DeathOfTheHeavensScenario : IScenario
{
    public string Name => "Death of the Heavens";
    public IPhase Phase => DsrZone.P5;
    public float BgmSecondsAtStart => 84.4f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP5DeathOfTheHeavensAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP5DeathOfTheHeavensSettingsWindow settingsWindow = new();

    // UNVERIFIED: both only bounded; a chain holds at 34y and is gone by 36y, set to the strict end,
    // and a puddle cleanses somewhere between 1y and 1.5y.
    private const float ChainBreakDistance = 36f;
    private const float PuddleReach = 1.5f;
    private const float PuddleShowsAfterResolve = 0.78f;
    private const float SpentPuddleFadeOut = 3.2f;
    private const float TwisterShowsAfterSnapshot = 0.62f;
    // UNVERIFIED: the spawn packet's radius; players killed stood up to 1.17y off, and one 0.63y off as
    // it appeared lived, so it may arm a little after it shows.
    private const float TwisterReach = 1f;
    private const float TwisterAvoidRadius = 2f;
    private const float ChainsAfterMarkers = 4f;

    private SimWorld world = null!;
    private DsrP5DeathOfTheHeavensState state = null!;
    private SimEnemy? thordan, grinnaux, charibert, noudenet, guerrique, zephirin, vedrfolnir, vidofnir, darkscale;
    private readonly List<SimEnemy> meteorCircles = new();
    private readonly List<SimEventObject> livePuddles = new();
    private readonly List<(SimEventObject Twister, IObstacle Obstacle)> liveTwisters = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP5DeathOfTheHeavensState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        meteorCircles.Clear();
        livePuddles.Clear();
        liveTwisters.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP5DeathOfTheHeavensState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, PlacePlayersBesideThordan);
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(0.00f, DesignateDoomed);
        world.Events.Add(0.92f, KnightsAppear);
        world.Events.Add(2.00f, () => thordan?.Cast(ActionId.DeathOfTheHeavens, animationLock: 3.1f));
        world.Events.Add(6.73f, () => thordan?.VoiceLine(VoiceLineId.DeathOfTheHeavens));
        world.Events.Add(9.07f, () => thordan?.SetTargetable(false));
        world.Events.Add(9.10f, () => Warp([thordan, vedrfolnir], ActionTimelineId.WarpStart));
        world.Events.Add(9.10f, () => Warp([vidofnir, darkscale], ActionTimelineId.WarpStart2));
        world.Events.Add(9.17f, () => Warp([noudenet, guerrique, zephirin, charibert, grinnaux], ActionTimelineId.WarpStart));
        world.Events.Add(10.60f, LandForDeathOfTheHeavens);
        world.Events.Add(10.67f, () => Warp([guerrique, zephirin, thordan, vedrfolnir], ActionTimelineId.WarpEnd));
        world.Events.Add(10.67f, () => Warp([vidofnir, darkscale], ActionTimelineId.WarpEnd2));
        world.Events.Add(10.78f, () => ListInEnemyList([vidofnir, zephirin, darkscale, vedrfolnir, guerrique], true));
        world.Events.Add(12.88f, () => world.Map.AddEffect(MapEffect.EyeOpens, (byte)state.Eye.Index()));
        world.Events.Add(13.00f, () => darkscale?.Cast(Actions.Deathstorm));
        world.Events.Add(15.20f, () => guerrique?.Cast(ActionId.HeavyImpact, animationLock: 3.1f));
        world.Events.Add(15.20f, () => guerrique?.CastFromHelper(Actions.HeavyImpactHit));
        world.Events.Add(17.10f, () => zephirin?.Cast(Actions.SpearOfTheFury));
        world.Events.Add(17.10f, () => vedrfolnir?.Cast(Actions.TwistingDive));
        world.Events.Add(17.10f, () => darkscale?.Cast(Actions.Cauterize));
        world.Events.Add(17.10f, () => thordan?.Cast(ActionId.LightningStorm, animationLock: 2.1f));
        world.Events.Add(17.10f, () => vidofnir?.Cast(ActionId.WingsOfSalvation, animationLock: 3.1f));
        world.Events.Add(22.13f, () => Warp([noudenet, charibert, grinnaux], ActionTimelineId.WarpEnd));
        world.Events.Add(22.57f, () => Leave(guerrique));
        world.Events.Add(22.82f, () => ListInEnemyList([charibert, grinnaux, noudenet], true));
        world.Events.Add(23.13f, () => HeavyImpactRing(0));
        world.Events.Add(23.20f, WingsOfSalvation);
        world.Events.Add(23.25f, LightningStorm);
        world.Events.Add(23.75f, LeaveTwistersWhereEveryoneStood);
        world.Events.Add(25.00f, () => HeavyImpactRing(1));
        world.Events.Add(26.87f, () => HeavyImpactRing(2));
        world.Events.Add(27.18f, () => Leave(zephirin));
        world.Events.Add(28.13f, FadeTwisters);
        world.Events.Add(28.77f, () => HeavyImpactRing(3));
        world.Events.Add(29.20f, () => ForEachTwister(twister => twister.Despawn()));
        world.Events.Add(29.21f, () => ListInEnemyList([darkscale, vedrfolnir], false));
        world.Events.Add(31.23f, MarkPlaystationAndChainPairs);
        world.Events.Add(31.28f, () => charibert?.Cast(ActionId.Heavensflame, animationLock: 2.1f));
        world.Events.Add(31.28f, () => thordan?.Cast(ActionId.DragonsGaze, animationLock: 2.1f));
        world.Events.Add(32.37f, () => noudenet?.Cast(ActionId.HolyMeteor, animationLock: 2.1f));
        world.Events.Add(32.37f, () => grinnaux?.Cast(Actions.FaithUnmoving));
        world.Events.Add(35.42f, () => ListInEnemyList([vidofnir], false));
        world.Events.Add(35.48f, () => Warp([vidofnir], ActionTimelineId.WarpStart2));
        world.Events.Add(36.37f, () => world.Map.AddEffect(MapEffect.EyeGlares, (byte)state.Eye.Index()));
        world.Events.Add(36.43f, Gazes);
        world.Events.Add(37.30f, () => world.Map.AddEffect(MapEffect.EyeCloses, (byte)state.Eye.Index()));
        world.Events.Add(38.33f, HolyChainOnUnbrokenChains);
        world.Events.Add(38.57f, () => Warp([thordan], ActionTimelineId.WarpStart));
        world.Events.Add(38.85f, Heavensflame);
        world.Events.Add(40.97f, PulseMeteorCircleMarks);
        world.Events.Add(41.28f, SpawnMeteorCircles);
        world.Events.Add(41.63f, () => Leave(grinnaux));
        world.Events.Add(41.70f, () => Leave(charibert));
        world.Events.Add(42.47f, () => Leave(noudenet));
        world.Events.Add(43.28f, () => ListInEnemyList(meteorCircles, true));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved) => LeavePuddleWhereWingsLanded(resolved);

    public void OnStatusLost(StatusLost lost) => KillUncleansedDoom(lost);

    public void Tick(float delta, float elapsed)
    {
        CleanseWhoeverStepsInAPuddle();
        SetOffTwistersSteppedInto();
    }

    // P5 picks up where the party left Thordan after Heavenly Heel.
    private void PlacePlayersBesideThordan()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(-4f, 0f, 0f), MathF.PI / 2f));
    }

    private void DesignateDoomed()
    {
        foreach (var role in state.Doomed)
            world.Party.Get(role)?.Designate(Designations.Doomed);
    }

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, -MathF.PI / 2f),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            Statuses: [new SpawnStatus(StatusId.LightOfAscalon, 1)],
            AnimationState: 0x11));
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, new Placement(new Vector3(-8.49f, 0f, -8.49f), 0.79f));
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, new Placement(new Vector3(8.49f, 0f, -8.49f), -0.79f));
        noudenet = SpawnHidden(BNpcBaseId.SerNoudenet, BNpcNameId.SerNoudenet, LayoutId.SerNoudenet, Appearance.SerNoudenet, new Placement(new Vector3(-8.49f, 0f, 8.49f), 2.36f));
        zephirin = SpawnHidden(BNpcBaseId.SerZephirin, BNpcNameId.SerZephirin, LayoutId.SerZephirin, Appearance.SerZephirin, new Placement(new Vector3(0f, 0f, 12f), MathF.PI));
        guerrique = SpawnHidden(BNpcBaseId.SerGuerrique, BNpcNameId.SerGuerrique, LayoutId.SerGuerrique, Appearance.SerGuerrique, new Placement(new Vector3(8.49f, 0f, 8.49f), -2.36f));
        vidofnir = SpawnHidden(BNpcBaseId.VidofnirP5, BNpcNameId.Vidofnir, LayoutId.VidofnirP5, null, new Placement(new Vector3(-15f, 0f, 0f), MathF.PI / 2f));
        darkscale = SpawnHidden(BNpcBaseId.DarkscaleP5, BNpcNameId.Darkscale, LayoutId.DarkscaleP5, null, new Placement(new Vector3(0f, 0f, -15f), 0f));
        vedrfolnir = SpawnHidden(BNpcBaseId.Vedrfolnir, BNpcNameId.Vedrfolnir, LayoutId.Vedrfolnir, null, new Placement(new Vector3(15f, 0f, 0f), -MathF.PI / 2f), modeAttributeFlags: 0x10);
    }

    private SimEnemy? SpawnHidden(uint bnpcBaseId, uint nameId, uint layoutId, NpcAppearance? appearance, Placement placement, byte? modeAttributeFlags = null)
        => world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: bnpcBaseId,
            NameId: nameId,
            Level: Level,
            EnemyList: EnemyListMode.Manual,
            Visibility: SpawnVisibility.HiddenUntilShown,
            Placement: placement,
            InitialModeAttributeFlags: modeAttributeFlags,
            LayoutId: layoutId,
            Appearance: appearance));

    private void KnightsAppear()
    {
        foreach (var knight in new[] { noudenet, guerrique, zephirin, charibert, grinnaux })
            knight?.PlayActionTimeline(TimelineId.KnightAppears);
        Warp([vedrfolnir], ActionTimelineId.WarpEnd);
        Warp([vidofnir, darkscale], ActionTimelineId.WarpEnd2);
    }

    private static void Warp(SimEnemy?[] actors, ushort timeline)
    {
        foreach (var actor in actors) actor?.PlayActionTimeline(timeline);
    }

    private static void ListInEnemyList(IEnumerable<SimEnemy?> actors, bool listed)
    {
        foreach (var actor in actors) actor?.SetVisibleInEnemyList(listed);
    }

    private static void Leave(SimEnemy? knight)
    {
        knight?.SetVisibleInEnemyList(false);
        knight?.PlayActionTimeline(TimelineId.KnightLeaves);
    }

    // The knights as Guerrique north, the dragons as Darkscale north. UNVERIFIED: Noudenet turning
    // with Guerrique; FFLogs shows only Guerrique, Charibert and Grinnaux doing so.
    private void LandForDeathOfTheHeavens()
    {
        guerrique?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(0f, 0f, -9f), 0f)));
        noudenet?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(0f, 0f, 9f), MathF.PI)));
        charibert?.TeleportTo(state.Guerrique.Apply(new Placement(new Vector3(9f, 0f, 0f), -MathF.PI / 2f)));
        grinnaux?.TeleportTo(state.Guerrique.Apply(new Placement(Vector3.Zero, 0f)));
        zephirin?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(19.92f, 0f, -11.5f), -1.05f)));
        vedrfolnir?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(19.92f, 0f, 11.5f), -2.09f)));
        vidofnir?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(-23f, 0f, 0f), MathF.PI / 2f)));
        darkscale?.TeleportTo(state.Darkscale.Apply(new Placement(new Vector3(0f, 0f, -23f), 0f)));
        thordan?.TeleportTo(state.Thordan.Apply(new Placement(new Vector3(0f, 0f, -25f), 0f)));
    }

    private void HeavyImpactRing(int ring) => guerrique?.CastFromHelper(Actions.HeavyImpactRings[ring]);

    private IEnumerable<SimCharacter> Alive() => world.Party.ActiveMembers().Where(m => m.IsAlive());

    private void WingsOfSalvation()
    {
        foreach (var member in Alive())
            if (member is ISimPartyMember { Role: var role } && !state.IsDoomed(role))
                vidofnir?.CastFromHelper(Actions.WingsOfSalvationHit, member.Position, at: new Placement(member.Position, MathF.PI));
    }

    private void LeavePuddleWhereWingsLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.WingsOfSalvationHit) return;
        var spot = resolved.Origin.Position;
        world.Events.Add(PuddleShowsAfterResolve, () => SpawnPuddle(spot));
    }

    private void SpawnPuddle(Vector3 spot)
    {
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.WingsOfSalvationPuddle,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + (uint)livePuddles.Count) << 16 | 3,
            }) is { } puddle)
            livePuddles.Add(puddle);
    }

    // The first to step in spends it, Doomed or not.
    private void CleanseWhoeverStepsInAPuddle()
    {
        foreach (var puddle in livePuddles.ToList())
        {
            var stepper = Alive().FirstOrDefault(m => Vector3.Distance(m.Position, puddle.Position) <= PuddleReach);
            if (stepper is null) continue;
            stepper.RemoveStatus(StatusId.Doom);
            puddle.DirectorEObjMod(7);
            world.Events.Add(SpentPuddleFadeOut, puddle.Despawn);
            livePuddles.Remove(puddle);
        }
    }

    private static void KillUncleansedDoom(StatusLost lost)
    {
        if (lost is { StatusId: StatusId.Doom, Reason: StatusLossReason.Expired })
            lost.Holder.DieOfStatus(lost.StatusId, "Doom ran out; step into a Wings of Salvation puddle to cleanse it");
    }

    private void LightningStorm()
    {
        foreach (var member in Alive().ToList())
            thordan?.CastFromHelper(Actions.LightningStormHit, member);
    }

    // Twisting Dive leaves a twister where each player stood.
    private void LeaveTwistersWhereEveryoneStood()
    {
        var spots = Alive().Select(m => m.Position).ToList();
        world.Events.Add(TwisterShowsAfterSnapshot, () =>
        {
            for (var i = 0; i < spots.Count; i++)
                if (world.SpawnEventObject(new EventObjectSpawnConfig
                    {
                        EObjId = EObjId.Twister,
                        Placement = new Placement(spots[i], 0f),
                        EventId = DirectorEventId,
                        TargetableStatus = 5,
                        TimelineState = 4,
                        Arg2 = (0x40u + (uint)i) << 16 | 3,
                    }) is { } twister)
                    liveTwisters.Add((twister, world.Obstacles.Add(new CircleObstacle(new Vector2(spots[i].X, spots[i].Z), TwisterAvoidRadius))));
        });
    }

    // The first to step into a live twister sets it off, and it's gone.
    private void SetOffTwistersSteppedInto()
    {
        foreach (var (twister, obstacle) in liveTwisters.ToList())
        {
            var stepper = Alive().FirstOrDefault(m => Vector3.Distance(m.Position, twister.Position) <= TwisterReach);
            if (stepper is null) continue;
            thordan?.CastFromHelper(Actions.Twister, stepper, at: new Placement(twister.Position, 0f));
            twister.Despawn();
            world.Obstacles.Remove(obstacle);
            liveTwisters.Remove((twister, obstacle));
        }
    }

    private void FadeTwisters()
    {
        foreach (var (twister, obstacle) in liveTwisters)
        {
            twister.FadeOut();
            world.Obstacles.Remove(obstacle);
        }
        liveTwisters.Clear();
    }

    private void ForEachTwister(Action<SimEventObject> act)
    {
        foreach (var twister in world.Children.OfType<SimEventObject>().Where(o => o.EObjRowId == EObjId.Twister).ToList())
            act(twister);
    }

    private void MarkPlaystationAndChainPairs()
    {
        var markers = state.Markers(Circles(world, state));
        foreach (var member in Alive())
            if (markers.TryGetValue(((ISimPartyMember)member).Role, out var marker))
                member.AttachLockonVfx(LockonId.Circle + (uint)marker);
        world.Events.Add(ChainsAfterMarkers, () => ChainMarkedPairs(markers));
    }

    // The two living Dooms standing farthest apart.
    public static IReadOnlyCollection<PartyRole> Circles(SimWorld world, DsrP5DeathOfTheHeavensState state)
    {
        var doomed = world.Party.ActiveMembers()
            .Where(m => m.IsAlive() && m is ISimPartyMember { Role: var role } && state.IsDoomed(role))
            .Cast<ISimPartyMember>().ToList();
        return doomed.SelectMany(a => doomed.Where(b => a.Role < b.Role).Select(b => (a, b)))
            .OrderByDescending(pair => Vector3.DistanceSquared(pair.a.Position, pair.b.Position))
            .Select(pair => new[] { pair.a.Role, pair.b.Role })
            .FirstOrDefault() ?? doomed.Select(m => m.Role).ToArray();
    }

    private void ChainMarkedPairs(IReadOnlyDictionary<PartyRole, PlaystationMarker> markers)
    {
        foreach (var pair in markers.GroupBy(e => e.Value))
        {
            var members = pair.Select(e => world.Party.Get(e.Key)).Where(m => m is not null && m.IsAlive()).ToList();
            if (members.Count != 2) continue;
            world.Tether(members[0], members[1], TetherId.BurningChains, duration: 15f, debuffStatusId: StatusId.BurningChains)
                .BreaksWhen(t => t.StretchGt(ChainBreakDistance));
        }
    }

    private void HolyChainOnUnbrokenChains()
    {
        var unbroken = world.Children.OfType<SimTether>().Where(t => t.IsActive && t.TetherId == TetherId.BurningChains).ToList();
        if (unbroken.Count == 0) return;
        thordan?.CastFromHelper(Actions.HolyChain);
        foreach (var chain in unbroken) chain.Despawn();
    }

    private void Gazes()
    {
        thordan?.CastFromHelper(Actions.DragonsGazeHit);
        thordan?.CastFromHelper(Actions.DragonsGlory, at: state.Eye.Apply(new Placement(new Vector3(0f, 6.5f, -Geometry.P5EyeRadius), 0f)));
    }

    private void Heavensflame()
    {
        foreach (var member in Alive().ToList())
            charibert?.CastFromHelper(Actions.HeavensflameHit, member);
    }

    private void PulseMeteorCircleMarks()
    {
        foreach (var mark in world.Children.OfType<SimEventObject>().Where(o => o.EObjRowId == EObjId.MeteorCircleMark))
            mark.PlayBeat(1, 0x2);
    }

    private void SpawnMeteorCircles()
    {
        foreach (var point in Direction.All)
            if (world.SpawnEnemy(new EnemySpawnConfig(
                    BNpcBaseId: BNpcBaseId.MeteorCircle,
                    NameId: BNpcNameId.MeteorCircle,
                    Level: Level,
                    Targetable: true,
                    EnemyList: EnemyListMode.Manual,
                    Placement: point.Apply(new Placement(new Vector3(0f, 0f, -14f), 0f)),
                    DisplayFlags: 0x40003,
                    Engaged: false,
                    LayoutId: LayoutId.MeteorCircle)) is { } meteor)
                meteorCircles.Add(meteor);
    }
}
