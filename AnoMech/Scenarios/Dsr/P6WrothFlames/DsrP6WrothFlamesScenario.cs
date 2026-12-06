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

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

// DSR P6 from just before Wroth Flames to the next Mortal Vow pass: Spreading and Entangled Flames
// handed out, Akh Morn's four stacks walked through three waves of Scarlet Price crosses while
// Hraesvelgr's Cauterize takes the east half, Hot Tail or Hot Wing, the flames going off, then the
// MT's Mortal Vow running out onto whoever stands nearest.
public sealed class DsrP6WrothFlamesScenario : IScenario
{
    public string Name => "Wroth Flames";
    public IPhase Phase => DsrZone.P6;
    public float BgmSecondsAtStart => 61.05f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP6WrothFlamesAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP6WrothFlamesSettingsWindow settingsWindow = new();

    private const float FireShowsAfterActionEffect = 0.97f;
    // UNVERIFIED: both. The reach is Akh Morn's own; the earliest Bleeding came 1.84s after a fire
    // showed.
    private const float FireReach = 6f;
    private const float FireBurnsAfterShowing = 1.8f;
    private const float FireFadesAfterShowing = 13.87f;
    private const float SpentFireFadeOut = 2.9f;
    private const float HotWingOffset = 14.5f;
    private const float CauterizeLaneSpacing = 11f;
    private const float FlamesGoOffAfterLoss = 0.07f;

    private SimWorld world = null!;
    private DsrP6WrothFlamesState state = null!;
    private SimEnemy? nidhogg, hraesvelgr;
    private readonly List<Vector3> burningFires = new();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP6WrothFlamesState(world.Rng, world.Party.PlayerRole, settingsWindow.Overrides);
        burningFires.Clear();
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP6WrothFlamesState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, PlacePlayersInTheMiddle);
        world.Events.Add(0.00f, SpawnDragons);
        world.Events.Add(0.00f, CarryOverMortalVow);
        world.Events.Add(2.00f, () => nidhogg?.Cast(ActionId.WrothFlames, animationLock: 2.6f));
        world.Events.Add(4.98f, () => hraesvelgr?.SetTargetable(false));
        world.Events.Add(5.01f, () => hraesvelgr?.PlayActionTimeline(TimelineId.HraesvelgrTakesOff));
        world.Events.Add(5.97f, HandOutFlames);
        world.Events.Add(6.10f, HraesvelgrToItsDive);
        world.Events.Add(6.17f, () => hraesvelgr?.PlayActionTimeline(TimelineId.HraesvelgrLands));
        world.Events.Add(6.63f, () => SpawnOrbs(0));
        world.Events.Add(7.27f, () => nidhogg?.Cast(Actions.AkhMorn, AkhMornTarget(0)));
        world.Events.Add(8.65f, () => SpawnOrbs(1));
        world.Events.Add(10.35f, () => hraesvelgr?.Cast(Actions.HraesvelgrCauterize));
        world.Events.Add(11.83f, () => SpawnOrbs(2));
        world.Events.Add(13.55f, () => FlameBlast(0));
        world.Events.Add(15.35f, () => hraesvelgr?.SetTargetable(false));
        world.Events.Add(15.53f, () => FlameBlast(1));
        world.Events.Add(16.91f, () => nidhogg?.Cast(Actions.AkhMornFollowUp, AkhMornTarget(1)));
        world.Events.Add(18.48f, () => nidhogg?.Cast(Actions.AkhMornFollowUp, AkhMornTarget(2)));
        world.Events.Add(18.54f, () => FlameBlast(2));
        world.Events.Add(20.01f, () => nidhogg?.Cast(Actions.AkhMornFollowUp, AkhMornTarget(3)));
        world.Events.Add(20.51f, HraesvelgrBackToItsSpot);
        world.Events.Add(20.56f, () => hraesvelgr?.PlayActionTimeline(TimelineId.HraesvelgrLands));
        world.Events.Add(21.64f, state.HotWing ? HotWing : HotTail);
        world.Events.Add(32.99f, MortalVowRunsOut);
    }

    public void Tick(float delta, float elapsed) => BleedWhoeverStandsInAFire();

    public void RunInstanceEvents(SimWorld instanceWorld) => instanceWorld.Party.LimitBreak.Set(2f);

    public void OnActionResolved(ActionResolved resolved)
    {
        LeaveFireWhereAkhMornLanded(resolved);
        EntangledPyreOnALoneHolder(resolved);
        PunishMortalVowPass(resolved);
    }

    public void OnStatusLost(StatusLost lost) => FlamesGoOff(lost);

    private void PlacePlayersInTheMiddle()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(Vector3.Zero, -MathF.PI / 2f));
    }

    private void SpawnDragons()
    {
        nidhogg = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.NidhoggP6,
            NameId: BNpcNameId.Nidhogg,
            Level: Level,
            Targetable: true,
            Placement: new Placement(new Vector3(-22f, 0f, 0f), MathF.PI / 2f),
            InitialModeAttributeFlags: 0x10,
            LayoutId: LayoutId.NidhoggP6));
        hraesvelgr = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.HraesvelgrP6,
            NameId: BNpcNameId.Hraesvelgr,
            Level: Level,
            Targetable: true,
            Placement: new Placement(new Vector3(22f, 0f, 0f), -MathF.PI / 2f),
            LayoutId: LayoutId.HraesvelgrP6));
    }

    private void CarryOverMortalVow()
    {
        world.Party.Get(PartyRole.MainTank)?.AddStatus(StatusId.MortalVow, 33f, StatusId.MortalVowParam);
        world.Party.Get(state.Atonement)?.AddStatus(StatusId.MortalAtonement, 98.9f);
    }

    private void HandOutFlames()
    {
        foreach (var role in state.Holding(WrothFlame.Spreading))
            world.Party.Get(role)?.AddStatus(StatusId.SpreadingFlames, 23f);
        foreach (var role in state.Holding(WrothFlame.Entangled))
            world.Party.Get(role)?.AddStatus(StatusId.EntangledFlames, 23f);
    }

    private void HraesvelgrToItsDive()
    {
        var lane = state.CauterizeLane * CauterizeLaneSpacing;
        hraesvelgr?.TeleportTo(state.CauterizeFromNorth
            ? new Placement(new Vector3(lane, 0f, -34f), 0f)
            : new Placement(new Vector3(lane, 0f, 34f), MathF.PI));
        hraesvelgr?.SetTargetable(true);
    }

    private void HraesvelgrBackToItsSpot()
    {
        hraesvelgr?.TeleportTo(new Placement(new Vector3(22f, 0f, 0f), -MathF.PI / 2f));
        hraesvelgr?.SetTargetable(true);
    }

    private SimCharacter? AkhMornTarget(int hit) =>
        world.Party.Get(state.AkhMornTargets[hit]) is { } target && target.IsAlive()
            ? target
            : world.Party.ActiveMembers().FirstOrDefault(m => m.IsAlive());

    private void SpawnOrbs(int wave)
    {
        foreach (var spot in state.Orbs(wave))
            world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.ScarletPrice,
                NameId: BNpcNameId.ScarletPrice,
                Level: Level,
                Placement: new Placement(spot, 0f),
                Engaged: false,
                LayoutId: LayoutId.ScarletPrice));
    }

    private void FlameBlast(int wave)
    {
        var spots = state.Orbs(wave);
        foreach (var orb in world.Children.OfType<SimEnemy>().Where(e => e.BNpcBaseId == BNpcBaseId.ScarletPrice && e.IsAlive()).ToList())
            if (spots.Any(spot => Vector3.Distance(spot, orb.Position) < 1f))
                orb.Cast(Actions.FlameBlast);
    }

    // Each hit drops a fire under its target about a second later, wherever they have walked to.
    private void LeaveFireWhereAkhMornLanded(ActionResolved resolved)
    {
        if (resolved.Action.ActionId is not (ActionId.AkhMorn or ActionId.AkhMornFollowUp)) return;
        if (resolved.Hits.FirstOrDefault() is not { } target) return;
        world.Events.Add(resolved.ReleaseDelay + FireShowsAfterActionEffect, () => DropFire(target.Position));
    }

    private void DropFire(Vector3 spot)
    {
        var index = (uint)world.Children.OfType<SimEventObject>().Count(o => o.EObjRowId == EObjId.AkhMornFire);
        if (world.SpawnEventObject(new EventObjectSpawnConfig
            {
                EObjId = EObjId.AkhMornFire,
                Placement = new Placement(spot, 0f),
                EventId = DirectorEventId,
                TargetableStatus = 5,
                Arg2 = (0x50u + index) << 16 | 3,
            }) is not { } fire) return;
        world.Events.Add(FireBurnsAfterShowing, () => burningFires.Add(spot));
        world.Events.Add(FireFadesAfterShowing, () =>
        {
            burningFires.Remove(spot);
            fire.DirectorEObjMod(7);
            world.Events.Add(SpentFireFadeOut, fire.Despawn);
        });
    }

    private void BleedWhoeverStandsInAFire()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && burningFires.Any(f => Vector3.Distance(m.Position, f) <= FireReach)).ToList())
        {
            member.AddStatus(StatusId.Bleeding, 30f);
            member.DieOfStatus(StatusId.Bleeding, "stood in an Akh Morn fire; keep walking after each hit");
        }
    }

    private void HotTail()
    {
        nidhogg?.Cast(ActionId.HotTail, animationLock: 3.6f);
        nidhogg?.CastFromHelper(Actions.HotTailHit);
    }

    private void HotWing()
    {
        nidhogg?.Cast(ActionId.HotWing, animationLock: 3.6f);
        foreach (var side in new[] { -1f, 1f })
            nidhogg?.CastFromHelper(Actions.HotWingHit, at: new Placement(new Vector3(-22f, 0f, side * HotWingOffset), MathF.PI / 2f));
    }

    // As they run out, or at once when their holder dies; a dead Entangled holder sets off the Pyre.
    private void FlamesGoOff(StatusLost lost)
    {
        if (lost.Reason is not (StatusLossReason.Expired or StatusLossReason.Died)) return;
        var holder = lost.Holder;
        var action = (lost.StatusId, lost.Reason) switch
        {
            (StatusId.SpreadingFlames, _) => Actions.SpreadingFlames,
            (StatusId.EntangledFlames, StatusLossReason.Expired) => Actions.EntangledFlames,
            (StatusId.EntangledFlames, _) => Actions.EntangledPyre,
            _ => null,
        };
        if (action is null) return;
        world.Events.Add(FlamesGoOffAfterLoss, () => nidhogg?.CastFromHelper(action, originator: holder));
    }

    private void EntangledPyreOnALoneHolder(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.EntangledFlames && resolved.Hits.Count == 1)
            nidhogg?.CastFromHelper(Actions.EntangledPyre, at: resolved.Origin);
    }

    private void MortalVowRunsOut()
    {
        // A dead holder still passes it on, from where they fell.
        if (world.Party.Get(PartyRole.MainTank) is not { } holder) return;
        if (holder.IsAlive())
        {
            holder.RemoveStatus(StatusId.MortalVow);
            holder.AddStatus(StatusId.MortalAtonement, 100f);
        }
        nidhogg?.CastFromHelper(Actions.MortalVowPass, originator: holder);
    }

    // Nobody to take it, and Nidhogg grows stronger.
    private void PunishMortalVowPass(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.MortalVowPass) return;
        if (resolved.Hits.Count == 0)
        {
            nidhogg?.AddStatus(StatusId.DamageUp);
            nidhogg?.AddStatus(StatusId.VulnerabilityDown);
            nidhogg?.CastFromHelper(ActionId.EmpowerOnFailure);
            world.Fail("Mortal Vow ran out with nobody without Mortal Atonement within 5y to take it");
        }
        else if (resolved.Hits.Count > 1)
            world.Fail($"Mortal Vow caught {resolved.Hits.Count} players; the others got Suppuration");
    }
}
