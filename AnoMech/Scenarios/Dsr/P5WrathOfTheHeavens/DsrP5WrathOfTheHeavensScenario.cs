using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;

// DSR P5 from just before Wrath of the Heavens to Ancient Quaga: Ser Ignasse's and Ser Vellguine's
// Spiral Pierce tethers and Ser Paulecrain's Skyward Leap on the blue marker under Vedrfolnir's
// Twisting Dive and the twisters it leaves, Thunderstruck on two, Ascalon's Mercy Revealed's
// proteans, Altar Flare chasing one of the three, Liquid Heaven dropping on another, both dragons'
// Cauterize at the marked player, then Empty Dimension under Ser Grinnaux as Thunderstruck runs out.
public sealed class DsrP5WrathOfTheHeavensScenario : IScenario
{
    public string Name => "Wrath of the Heavens";
    public IPhase Phase => DsrZone.P5;
    public float BgmSecondsAtStart => 24.1f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP5WrathOfTheHeavensAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP5WrathOfTheHeavensSettingsWindow settingsWindow = new();

    private const float PuddleShowsAfterDrop = 1.33f;
    // UNVERIFIED: both. The earliest Burns came 0.6s after its puddle showed; the dropper, walking out of
    // one, lived 3y inside it 0.6s after it showed.
    private const float PuddleBurnsAfterShowing = 0.6f;
    private const float PuddleReach = 2.5f;
    private const float PuddleFadesAfterShowing = 9.8f;
    private const float SpentPuddleFadeOut = 3.4f;

    private SimWorld world = null!;
    private DsrP5WrathOfTheHeavensState state = null!;
    private Twisters twisters = null!;
    private readonly List<Vector3> burningPuddles = new();
    private SimEnemy? thordan, grinnaux, charibert, ignasse, paulecrain, vellguine, vedrfolnir, vidofnir, darkscale;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP5WrathOfTheHeavensState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        burningPuddles.Clear();
        twisters = new Twisters(world, EObjId.Twister, DirectorEventId, TwisterSpec.ShowsAfterSnapshot, TwisterSpec.Reach, TwisterSpec.AvoidRadius);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP5WrathOfTheHeavensState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, () => world.Map.DirectorUpdate(DirectorCheckpoint, 0x1, 0xF));
        world.Events.Add(0.00f, PlacePlayersBesideThordan);
        world.Events.Add(0.00f, SpawnActors);
        world.Events.Add(0.00f, DesignateThunderstruck);
        world.Events.Add(0.87f, KnightsAppear);
        world.Events.Add(2.00f, () => thordan?.Cast(ActionId.WrathOfTheHeavens, animationLock: 3.1f));
        world.Events.Add(6.71f, () => thordan?.VoiceLine(VoiceLineId.WrathOfTheHeavens));
        world.Events.Add(9.00f, () => thordan?.SetTargetable(false));
        world.Events.Add(9.05f, () => Warp([thordan, vedrfolnir, ignasse], ActionTimelineId.WarpStart));
        world.Events.Add(9.05f, () => Warp([vidofnir, darkscale], ActionTimelineId.WarpStart2));
        world.Events.Add(9.12f, () => Warp([paulecrain, vellguine, charibert, grinnaux], ActionTimelineId.WarpStart));
        world.Events.Add(10.48f, LandForWrathOfTheHeavens);
        world.Events.Add(10.53f, () => ListInEnemyList([vedrfolnir, ignasse, vellguine, paulecrain], true));
        world.Events.Add(10.60f, () => Warp([vellguine, vedrfolnir, ignasse], ActionTimelineId.WarpEnd));
        world.Events.Add(11.75f, TetherSpiralPierces);
        world.Events.Add(11.75f, () => world.Party.Get(state.SkywardLeap)?.AttachLockonVfx(LockonId.SkywardLeap));
        world.Events.Add(11.81f, () => vedrfolnir?.Cast(Actions.TwistingDive));
        world.Events.Add(12.86f, () => Warp([darkscale], ActionTimelineId.WarpEnd2));
        world.Events.Add(15.40f, () => darkscale?.Cast(Actions.ChainLightning));
        world.Events.Add(15.75f, () => ListInEnemyList([darkscale], true));
        world.Events.Add(16.96f, () => Warp([charibert, grinnaux], ActionTimelineId.WarpEnd));
        world.Events.Add(16.96f, () => Warp([vidofnir], ActionTimelineId.WarpEnd2));
        world.Events.Add(17.73f, PaulecrainOntoTheBlueMarker);
        world.Events.Add(17.85f, SpiralPierce);
        world.Events.Add(17.85f, SkywardLeap);
        world.Events.Add(17.91f, () => world.Party.Get(state.Cauterize)?.AttachLockonVfx(LockonId.Cauterize));
        world.Events.Add(17.96f, () => Warp([thordan], ActionTimelineId.WarpEnd));
        world.Events.Add(18.45f, twisters.LeaveWhereEveryoneStands);
        world.Events.Add(18.76f, () => ListInEnemyList([charibert, vidofnir, grinnaux], true));
        world.Events.Add(19.84f, () => Leave(ignasse));
        world.Events.Add(19.84f, () => Leave(vellguine));
        world.Events.Add(19.84f, () => Leave(paulecrain));
        world.Events.Add(19.84f, () => vedrfolnir?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(0f, 0f, 23f), MathF.PI))));
        world.Events.Add(19.98f, () => Warp([vedrfolnir], ActionTimelineId.WarpEnd));
        world.Events.Add(20.05f, () => thordan?.Cast(ActionId.AscalonsMercyRevealed, animationLock: 2.1f));
        world.Events.Add(22.83f, twisters.Fade);
        world.Events.Add(24.04f, DragonsTurnToTheMarkedPlayer);
        world.Events.Add(24.16f, AscalonsMercyRevealed);
        world.Events.Add(24.16f, () => charibert?.Cast(ActionId.AltarFlare, animationLock: 2.1f));
        world.Events.Add(24.16f, AltarFlare);
        world.Events.Add(24.21f, LiquidHeaven);
        world.Events.Add(24.26f, twisters.Despawn);
        world.Events.Add(25.01f, () => darkscale?.Cast(Actions.Cauterize));
        world.Events.Add(25.01f, () => vidofnir?.Cast(Actions.VidofnirCauterize));
        world.Events.Add(25.36f, LiquidHeaven);
        world.Events.Add(25.62f, AltarFlare);
        world.Events.Add(26.27f, () => grinnaux?.Cast(Actions.EmptyDimension));
        world.Events.Add(26.56f, LiquidHeaven);
        world.Events.Add(27.14f, AltarFlare);
        world.Events.Add(27.66f, LiquidHeaven);
        world.Events.Add(28.66f, AltarFlare);
        world.Events.Add(28.86f, LiquidHeaven);
        world.Events.Add(29.99f, () => Warp([vedrfolnir], ActionTimelineId.WarpStart));
        world.Events.Add(31.47f, ThunderstruckRunsOut);
        world.Events.Add(32.24f, () => thordan?.SetTargetable(true));
        world.Events.Add(32.31f, () => thordan?.Cast(Actions.AncientQuaga));
        world.Events.Add(34.44f, () => ListInEnemyList([vedrfolnir, darkscale, vidofnir], false));
        world.Events.Add(34.56f, () => Leave(charibert));
        world.Events.Add(34.56f, () => Leave(grinnaux));
    }

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved) => LeavePuddleWhereLiquidHeavenLanded(resolved);

    public void Tick(float delta, float elapsed)
    {
        twisters.SetOffSteppedInto((stepper, spot) => vedrfolnir?.CastFromHelper(Actions.Twister, stepper, at: new Placement(spot, 0f)));
        BurnWhoeverStandsInAPuddle();
    }

    private void PlacePlayersBesideThordan()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(new Vector3(0f, 0f, 4f), MathF.PI));
    }

    private void DesignateThunderstruck()
    {
        foreach (var role in state.Thunderstruck)
            world.Party.Get(role)?.Designate(Designations.Thunderstruck);
    }

    private void SpawnActors()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KingThordanP5,
            NameId: BNpcNameId.KingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, 0f),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.KingThordanP5,
            Appearance: Appearance.KingThordan,
            Statuses: [new SpawnStatus(StatusId.LightOfAscalon, 1)],
            AnimationState: 0x11));
        grinnaux = SpawnHidden(BNpcBaseId.SerGrinnaux, BNpcNameId.SerGrinnaux, LayoutId.SerGrinnaux, Appearance.SerGrinnaux, new Placement(new Vector3(-8.49f, 0f, -8.49f), 0.79f));
        charibert = SpawnHidden(BNpcBaseId.SerCharibert, BNpcNameId.SerCharibert, LayoutId.SerCharibert, Appearance.SerCharibert, new Placement(new Vector3(8.49f, 0f, -8.49f), -0.79f));
        ignasse = SpawnHidden(BNpcBaseId.SerIgnasse, BNpcNameId.SerIgnasse, LayoutId.SerIgnasse, Appearance.SerIgnasse, new Placement(new Vector3(-8.49f, 0f, 8.49f), 2.36f));
        paulecrain = SpawnHidden(BNpcBaseId.SerPaulecrain, BNpcNameId.SerPaulecrain, LayoutId.SerPaulecrain, Appearance.SerPaulecrain, new Placement(new Vector3(0f, 0f, 12f), MathF.PI));
        vellguine = SpawnHidden(BNpcBaseId.SerVellguine, BNpcNameId.SerVellguine, LayoutId.SerVellguine, Appearance.SerVellguine, new Placement(new Vector3(8.49f, 0f, 8.49f), -2.36f));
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
        foreach (var knight in new[] { paulecrain, vellguine, charibert, grinnaux, ignasse })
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

    // Everyone as Vedrfolnir north: the knights tethering from either side of him, Darkscale west and
    // Vidofnir east, Grinnaux and Charibert north and south of Thordan.
    private void LandForWrathOfTheHeavens()
    {
        vedrfolnir?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(0f, 0f, -23f), 0f)));
        vellguine?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(-11.5f, 0f, -19.92f), 0.52f)));
        ignasse?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(11.5f, 0f, -19.92f), -0.52f)));
        darkscale?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(-23f, 0f, 0f), MathF.PI / 2f)));
        vidofnir?.TeleportTo(state.Vedrfolnir.Apply(new Placement(new Vector3(23f, 0f, 0f), -MathF.PI / 2f)));
        var north = new Placement(new Vector3(0f, 0f, -9f), 0f);
        var south = new Placement(new Vector3(0f, 0f, 9f), MathF.PI);
        grinnaux?.TeleportTo(state.Vedrfolnir.Apply(state.GrinnauxNearVedrfolnir ? north : south));
        charibert?.TeleportTo(state.Vedrfolnir.Apply(state.GrinnauxNearVedrfolnir ? south : north));
    }

    private SimCharacter? Living(PartyRole role) => world.Party.Get(role) is { } member && member.IsAlive() ? member : null;

    private void TetherSpiralPierces()
    {
        if (Living(state.IgnasseTether) is { } ignasseTarget) world.Tether(ignasse, ignasseTarget, TetherId.SpiralPierce, duration: 6f);
        if (Living(state.VellguineTether) is { } vellguineTarget) world.Tether(vellguine, vellguineTarget, TetherId.SpiralPierce, duration: 6f);
    }

    private void SpiralPierce()
    {
        if (Living(state.IgnasseTether) is { } ignasseTarget) ignasse?.Cast(Actions.SpiralPierce, ignasseTarget);
        if (Living(state.VellguineTether) is { } vellguineTarget) vellguine?.Cast(Actions.SpiralPierce, vellguineTarget);
    }

    private void PaulecrainOntoTheBlueMarker()
    {
        if (Living(state.SkywardLeap) is not { } marked) return;
        var spot = marked.Position with { Y = 0f };
        paulecrain?.TeleportTo(new Placement(spot, MathF.Atan2(spot.X, spot.Z)));
    }

    private void SkywardLeap()
    {
        if (Living(state.SkywardLeap) is { } marked) paulecrain?.Cast(Actions.SkywardLeap, marked);
    }

    private void DragonsTurnToTheMarkedPlayer()
    {
        if (Living(state.Cauterize) is not { } marked) return;
        darkscale?.Face(marked.Position);
        vidofnir?.Face(marked.Position);
    }

    private void AscalonsMercyRevealed()
    {
        var centre = thordan?.Placement() ?? new Placement(Vector3.Zero, 0f);
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            thordan?.CastFromHelper(Actions.AscalonsMercyRevealedHit, at: centre.Face(member.Position));
    }

    private void AltarFlare()
    {
        if (Living(state.AltarFlare) is { } chased)
            charibert?.CastFromHelper(Actions.AltarFlareHit, chased.Position, at: new Placement(chased.Position, 0f));
    }

    private void LiquidHeaven()
    {
        if (Living(state.LiquidHeaven) is { } target) vedrfolnir?.Cast(Actions.LiquidHeaven, target);
    }

    private void LeavePuddleWhereLiquidHeavenLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.LiquidHeaven) return;
        var spot = resolved.Origin.Position;
        world.Events.Add(PuddleShowsAfterDrop, () => SpawnPuddle(spot));
    }

    private void SpawnPuddle(Vector3 spot)
    {
        var index = (uint)world.Children.OfType<SimEventObject>().Count(o => o.EObjRowId == EObjId.LiquidHeavenPuddle);
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.LiquidHeavenPuddle,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + index) << 16 | 3,
            }) is not { } puddle) return;
        world.Events.Add(PuddleBurnsAfterShowing, () => burningPuddles.Add(spot));
        world.Events.Add(PuddleFadesAfterShowing, () =>
        {
            burningPuddles.Remove(spot);
            puddle.DirectorEObjMod(7);
            world.Events.Add(SpentPuddleFadeOut, puddle.Despawn);
        });
    }

    // Burns kills on its first tick.
    private void BurnWhoeverStandsInAPuddle()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && burningPuddles.Any(p => Vector3.Distance(m.Position, p) <= PuddleReach)).ToList())
        {
            member.AddStatus(StatusId.Burns, 30f);
            member.DieOfStatus(StatusId.Burns, "stood in a Liquid Heaven puddle; whoever it drops on walks them away from everyone");
        }
    }

    private void ThunderstruckRunsOut()
    {
        foreach (var role in state.Thunderstruck)
            if (Living(role) is { } holder)
                darkscale?.CastFromHelper(Actions.ChainLightningHit, originator: holder);
    }
}
