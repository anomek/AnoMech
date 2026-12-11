using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed class TopP5DeltaScenario : IScenario<TopP5DeltaRolls>
{
    public string Name => "Delta";
    public IPhase Phase => TopZone.P5;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP5DeltaAi(), new TopP5DeltaTuuflessAi()];


    private Rolls<TopP5DeltaRolls> rolls = null!;
    private SimWorld world = null!;
    private SimParty party = null!;

    private SimEnemy? omega;
    private SimEnemy? beetle;
    private SimEnemy? finalHelper;
    private SimEnemy? opticalUnit;
    private List<SimEnemy?>? rocketPunches;
    private List<Vector3>? punchSpots;
    private List<SimEnemy?>? armUnits;
    private HelloWorld? nearSolver;
    private HelloWorld? farSolver;
    private HelloWorldFailures helloWorldFailures = null!;

    public void Run(SimWorld worldParam, Rolls<TopP5DeltaRolls> rollsParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        rolls = rollsParam;
        helloWorldFailures = new HelloWorldFailures(world, () => omega);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<Rolls<TopP5DeltaRolls>>)AiStrats[idx]).Run(rolls, world);

        world.Events.Add(0.1f, SpawnOmega);
        world.Events.Add(1.9f, () => omega?.BattleTalk(BattleTalkId.UnknownAugmentation, 6000));
        world.Events.Add(2f, () => omega?.Cast(Actions.RunMiDeltaVersion));
        world.Events.Add(2.1f, SpawnDeltaAdds);
        // Delta arena transition animation (index 0x07) — real game fires these
        // at +8/+24/+27/+42s relative to the Run: mi cast. Cast is at t=2f here.
        world.Events.Add(10f, EyeSpawn);
        world.Events.Add(26.1f, EyeStartCharging);
        world.Events.Add(28.8f, EyeDoneCharging);
        world.Events.Add(43.8f, EyeDespawn);
        world.Events.Add(10f, () => omega?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(10.1f, ApplyDeltaTethers);           // HW debuffs confirmed at t=10.053s
        world.Events.Add(10.1f, SpawnOpticalUnit);
        world.Events.Add(10.2f, RevealDeltaAdds);
        world.Events.Add(10f, () => omega?.SetTargetable(false));
        world.Events.Add(17.3f, () => beetle?.Cast(ActionId.PeripheralSynthesis, animationLock: 3.1f));
        world.Events.Add(18.25f, SpawnRocketPunches);
        world.Events.Add(19.05f, () => rocketPunches?.ForEach(punch => punch?.ActorControl.PopIn()));
        world.Events.Add(20.3f, () =>finalHelper?.Cast(ActionId.ArchivePeripheral, animationLock: 3.1f));
        world.Events.Add(23.5f, SpawnArmUnits);               // Archive Peripheral fires t=20.30s
        world.Events.Add(25.3f, MarkArmUnitRotations);        // +1s after arm spawn
        world.Events.Add(25.5f, () => armUnits?.ForEach(unit => unit?.SetVisibleInEnemyList(true)));
        world.Events.Add(28.1f, ApplyDeltaRealTethers); // same window as optical laser
        world.Events.Add(28.2f, OmegaFaceSouth);
        world.Events.Add(28.9f, () => opticalUnit?.Cast(Actions.OpticalLaser));
        world.Events.Add(28.4f, () => omega?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(30.5f, StartMonitors);         // BeyondDefense + OWC casts start t=30.43/30.47s
        world.Events.Add(30.1f, StartPunchExplosions);  // 3s cast, resolves at 33.5f
        world.Events.Add(33.9f, SlideFistsOntoTheirSpots);
        world.Events.Add(35.7f, FireBeyondDefenseAoe);
        world.Events.Add(35.6f, StartHyperPulse);             // HyperPulse cast starts t=35.559s, fires t=38.060s
        world.Events.Add(35.2f, FadeOutRocketPunches);
        world.Events.Add(38.6f, NextHyperPulse);              // rotation steps ~0.58s each
        world.Events.Add(39.2f, NextHyperPulse);
        world.Events.Add(39.8f, NextHyperPulse);
        world.Events.Add(40.4f, NextHyperPulse);
        world.Events.Add(40.5f, FireMonitors);                // OWC AOE fires t=40.509s
        world.Events.Add(41.0f, NextHyperPulse);              // last HP step, same tick as pile pitch t=40.999s
        world.Events.Add(41.0f, FirePilePitch);               // Pile Pitch fires t=40.999s
        world.Events.Add(41.5f, () => armUnits?.ForEach(unit => unit?.SetVisibleInEnemyList(false)));
        world.Events.Add(41.6f, () => armUnits?.Select((unit, i) => (unit, i)).ToList().ForEach(t => t.unit?.PlayActionTimeline(rolls.ArmHandedness[t.i].ArmUnitWarpStartTimelineId)));
        world.Events.Add(43.6f, () => armUnits?.ForEach(unit => unit?.Despawn()));
        world.Events.Add(43.5f, StartSwivelCannon);           // Swivel Cannon cast starts t=43.458s
        world.Events.Add(44.1f, () => omega?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(43.5f, () => finalHelper?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(45.5f, () => finalHelper?.Despawn());  // despawn signal t=43.591s
        world.Events.Add(54f, OmegaFaceNorth);
        world.Events.Add(54.1f, () => DropHelloPuddle(rolls.NearWorldRole, true));
        world.Events.Add(54.1f, () => DropHelloPuddle(rolls.FarWorldRole, false));
        world.Events.Add(54.2f, () => omega?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(55.2f, () => HopHelloPuddle(true));
        world.Events.Add(55.2f, () => HopHelloPuddle(false));
        world.Events.Add(56.1f, () => HopHelloPuddle(true));
        world.Events.Add(56.1f, () => HopHelloPuddle(false));
        world.Events.Add(56.6f, () => beetle?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(58.6f, () => beetle?.Despawn());
        world.Events.Add(58.2f, () => omega?.SetTargetable(true));
        // Keeps the run open past the long tethers' expiry (66.2); the session ends once Events runs dry.
        world.Events.Add(67f, () => { });
    }
    
    public void OnTetherEnded(TetherEnded ended) => ResolveHwTether(ended);
    public void OnActionResolved(ActionResolved resolved) => helloWorldFailures.OnActionResolved(resolved);
    public void OnStatusLost(StatusLost lost) => helloWorldFailures.OnStatusLost(lost);
    public void OnStatusAdded(StatusAdded added) => helloWorldFailures.OnStatusAdded(added);

    public void Tick(float delta, float elapsed)
    {
    }

    // UNVERIFIED for Expired: no pull lets a tether run out; every fail follows a holder's death.
    // A prep tether runs out into its real one, so only a death fails it.
    private void ResolveHwTether(TetherEnded ended)
    {
        var tetherId = ended.Tether.TetherId;
        if (tetherId is TetherId.HWPrepRemote or TetherId.HWPrepLocal)
        {
            if (ended.Reason == TetherEndReason.EndDied) ExplodeHwTether(ended.Tether, Actions.HwTetherFail);
            return;
        }
        if (tetherId is not (TetherId.HWRemote or TetherId.HWLocal)) return;
        ExplodeHwTether(ended.Tether, ended.Reason == TetherEndReason.Stretched ? Actions.HwTetherBreak : Actions.HwTetherFail);
    }


    private void SpawnOmega()
    {
        omega = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OmegaMDynamis,
            NameId: BNpcNameId.OmegaMDynamis,
            Level: 90,
            Targetable: true,
            InitialModeAttributeFlags: 0x10,
            LayoutId: BNpcLayoutId.OmegaMDynamis,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            Statuses: [new SpawnStatus(StatusId.OmegaM)]));
    }

    private void SpawnDeltaAdds()
    {
        beetle = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.BeetleHelper,
            NameId: BNpcNameId.OmegaBeetle,
            Level: 90,
            Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            LayoutId: BNpcLayoutId.BeetleHelper,
            Placement: new Placement(new Vector3(-20f, 0f, 0f) * rolls.EyeSpawn.Mul, MathF.PI / 2f * rolls.EyeSpawn.Mul)));

        finalHelper = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.FinalHelper,
            NameId: BNpcNameId.OmegaFinal,
            Level: 90,
            Targetable: false,
            EnemyList: EnemyListMode.OnlyWhenVisible,
            Visibility: SpawnVisibility.HiddenUntilShown,
            LayoutId: BNpcLayoutId.FinalHelper,
            Placement: new Placement(new Vector3(20f, 0f, 0f) * rolls.EyeSpawn.Mul, -MathF.PI / 2f * rolls.EyeSpawn.Mul)));
    }

    private void RevealDeltaAdds()
    {
        beetle?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        finalHelper?.PlayActionTimeline(ActionTimelineId.WarpEnd);
    }

    private void SpawnOpticalUnit()
    {
        opticalUnit = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.OpticalUnit,
            NameId: BNpcNameId.OpticalUnit,
            Level: 90,
            Targetable: false,
            EnemyList: EnemyListMode.Never,
            LayoutId: BNpcLayoutId.OpticalUnit,
            Placement: new Placement(new Vector3(0f, 0f, -45f) * rolls.EyeSpawn.Mul, MathF.PI / 2f - MathF.PI / 2 * rolls.EyeSpawn.Mul)));
    }

    private void ApplyDeltaTethers()
    {
        var targets = new SimCharacter[8];
        for (int i = 0; i < 8; i++) targets[i] = party.Get(rolls.TetherOrder[i])!;

        world.Tether(targets[0], targets[1], TetherId.HWPrepRemote, 18f, StatusId.HWPrepRemoteTether);
        world.Tether(targets[2], targets[3], TetherId.HWPrepRemote, 18f, StatusId.HWPrepRemoteTether);
        world.Tether(targets[4], targets[5], TetherId.HWPrepLocal, 18f, StatusId.HWPrepLocalTether);
        world.Tether(targets[6], targets[7], TetherId.HWPrepLocal, 18f, StatusId.HWPrepLocalTether);

        targets[rolls.NearWorldTetherIndex].AddStatus(StatusId.HelloNearWorld, Duration.HelloWorldDebuff);
        targets[rolls.FarWorldTetherIndex].AddStatus(StatusId.HelloDistantWorld, Duration.HelloWorldDebuff);
    }

    private void SpawnRocketPunches()
    {
        rocketPunches = Enumerable.Range(0, 8).Select(i =>
        {
            var placement = party.Get(rolls.TetherOrder[i])!.Placement().MoveForward(-Geometry.PunchBackDistance);
            var punch = world.SpawnEnemy(new EnemySpawnConfig(
                                             BNpcBaseId: rolls.FistColors[i].BNpcBaseId,
                                             NameId: BNpcNameId.RocketPunch,
                                             Level: 90,
                                             Targetable: false,
                                             Visibility: SpawnVisibility.HiddenUntilPopIn,
                                             EnemyList: EnemyListMode.Always,
                                             LayoutId: rolls.FistColors[i].LayoutId,
                                             Placement: placement));
            return punch;
        }).ToList();
    }

    private void SpawnArmUnits()
    {
        armUnits = Enumerable.Range(0, 6).Select(i =>
        {
            var unit = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: rolls.ArmHandedness[i].ArmUnitId,
                NameId: rolls.ArmHandedness[i].ArmUnitNameId,
                Level: 90,
                Targetable: false,
                EnemyList: EnemyListMode.Manual,
                LayoutId: rolls.ArmHandedness[i].ArmUnitLayoutId,
                Placement: new Placement(Geometry.ArmUnitPlacements[i].Position * new Vector3(rolls.EyeSpawn.Mul, 1, 1), Geometry.ArmUnitPlacements[i].Rotation)));
            unit?.PlayActionTimeline(rolls.ArmHandedness[i].ArmUnitWarpEndTimelineId);
            return unit;
        }).ToList();
    }

    private void MarkArmUnitRotations()
    {
        armUnits?.Select((unit, i) => (unit, i))
            .ToList()
            .ForEach(t => t.unit?.AttachLockonVfx(rolls.ArmRotations[t.i].LockonId));
    }

    private void ApplyDeltaRealTethers()
    {
        var targets = new SimCharacter[8];
        for (int i = 0; i < 8; i++) targets[i] = party.Get(rolls.TetherOrder[i])!;

        world.Tether(targets[0], targets[1], TetherId.HWRemote, 18f, StatusId.HWRemoteTether)
            .BreaksWhen(t => t.StretchGt(Geometry.HwTetherBreakDistance));
        world.Tether(targets[2], targets[3], TetherId.HWRemote, 18f, StatusId.HWRemoteTether)
            .BreaksWhen(t => t.StretchGt(Geometry.HwTetherBreakDistance));
        world.Tether(targets[4], targets[5], TetherId.HWLocal,  36f, StatusId.HWLocalTether)
            .BreaksWhen(t => t.StretchLt(Geometry.HwTetherBreakDistance));
        world.Tether(targets[6], targets[7], TetherId.HWLocal,  36f, StatusId.HWLocalTether)
            .BreaksWhen(t => t.StretchLt(Geometry.HwTetherBreakDistance));
    }

    private void ExplodeHwTether(SimTether tether, EnemyAction explosion)
    {
        tether.Despawn();
        if (tether.A is not { } a || tether.B is not { } b) return;
        omega?.CastFromHelper(explosion, at: new Placement(a.Position, 0f));
        omega?.CastFromHelper(explosion, at: new Placement(b.Position, 0f));
    }

    private void StartMonitors()
    {
        omega?.Cast(ActionId.BeyondDefense, animationLock: 0.2f);
        finalHelper?.Cast(rolls.OmegaMonitorSide.DeltaOversampledWaveCannonActionId, animationLock: 3.1f);

        var playerMonitor = party.Get(rolls.TetherOrder[rolls.PlayerMonitorIndex])!;
        playerMonitor.AddStatus(rolls.PlayerMonitorSide.MonitorDebuffId);
    }

    private record RocketPunchTarget(Vector3 Position, float Rotation, RocketPunchColor FistColor) : IPositioned { }

    private int BeyondDefencePriority(SimCharacter member)
        => member is ISimPartyMember { Role: var role } && rolls.BeyondDefence.Of(role) is { } wish
               ? wish.Priority
               : BeyondDefenceWish.AutoPriority;

    private void StartPunchExplosions()
    {
        if (rocketPunches is null) return;
        var punchTargets = Enumerable.Range(0, 8)
                                     .Select(i => party.Get(rolls.TetherOrder[i])!.Position)
                                     .ToList();
        punchSpots = punchTargets;
        for(var i = 0; i < 8; i++)
        {
            var punch = rocketPunches[i];
            if (punch is null) continue;
            var targets = Enumerable.Range(0, 8)
                                    .Where(k => k != i)
                                    .Select(k => new RocketPunchTarget(punchTargets[k], 0f, rolls.FistColors[k]))
                                    .ToList();
            var inRange = punch.Find(targets).InsideCircle(punchTargets[i], Geometry.RocketPunchAoeRadius);
            bool failed = inRange.Count != 1 || inRange[0].FistColor == rolls.FistColors[i];
            punch.Cast(failed ? Actions.DeltaUnmitigatedExplosion : Actions.DeltaExplosion, punchTargets[i]);
        }
    }

    // One of the two nearest Omega: whoever asked for it over the rest, the rest over whoever asked
    // to avoid it, a coin between equals.
    private void FireBeyondDefenseAoe()
    {
        if (omega is null) return;
        var closest = party.Find.ClosestN(omega.Position, 2);
        if (closest.Count == 0) return;
        var top = closest.Max(BeyondDefencePriority);
        var picks = closest.Where(m => BeyondDefencePriority(m) == top).ToList();
        var target = picks[world.Rng.Next(picks.Count)];
        target.Designate(Designations.BeyondDefense);
        Plugin.Log.Info($"Beyond defense target {((ISimPartyMember)target).Role}");
        omega.Cast(Actions.BeyondDefense, target);
    }

    private void StartHyperPulse()
    {
        armUnits?.OfType<SimEnemy>()
            .Where(unit => unit.IsActive)
            .ToList()
            .ForEach(unit =>
            {
                if (party.Find.Closest(unit.Position) is { } target)
                    unit.Face(target.Position);
                unit.Cast(Actions.HyperPulseCharging);
            });
    }

    private void SlideFistsOntoTheirSpots()
    {
        if (rocketPunches is null || punchSpots is null) return;
        for (var i = 0; i < rocketPunches.Count; i++)
        {
            if (rocketPunches[i] is not { } punch) continue;
            punch.MoveTo(punchSpots[i], Vector3.Distance(punch.Position, punchSpots[i]), punch.Rotation);
        }
    }

    private void FadeOutRocketPunches()
    {
        rocketPunches?.ForEach(punch => punch?.FadeOut());
        rocketPunches = null;
    }

    private void NextHyperPulse()
    {
        armUnits?.Select((unit, i) => (unit, i))
            .Where((t, i) => t.unit is { IsActive: true })
            .ToList()
            .ForEach(t =>
            {
                var step = rolls.ArmRotations[t.i].Mul * Geometry.HyperPulseStep;
                t.unit!.SetPosition(new Placement(t.unit.Position, t.unit.Rotation + step));
                t.unit.Cast(Actions.HyperPulseShoot);
            });
    }

    // Every target is picked before the first circle lands, so a death can't change the later picks.
    private void FireMonitors()
    {
        var targets = new List<SimCharacter>();
        if (finalHelper is {} helper)
            targets.AddRange(MonitorTargets(helper.Placement(), rolls.OmegaMonitorSide, exclude: null));

        var playerMonitor = party.Get(rolls.TetherOrder[rolls.PlayerMonitorIndex])!;
        targets.AddRange(MonitorTargets(playerMonitor.Placement(), rolls.PlayerMonitorSide, exclude: playerMonitor));
        playerMonitor.RemoveStatus(rolls.PlayerMonitorSide.MonitorDebuffId);

        foreach (var member in targets.Take(4))
            finalHelper?.CastFromHelper(Actions.OversampledWaveCannon, member, at: new Placement(member.Position, 0f));
    }

    private IReadOnlyList<SimCharacter> MonitorTargets(Placement src, Side side, SimCharacter? exclude)
        => party.Find.OnSideN(world.Rng, src, side.Mul, count: 2, exclude: exclude);

    private void FirePilePitch()
    {
        if (omega is null) return;
        if (party.Find.Closest(omega.Position) is not { } target) return;
        omega.Cast(Actions.PilePitch, target);
    }

    private void StartSwivelCannon()
        => beetle?.Cast(rolls.SwivelCannonSide == Side.Left ? Actions.SwivelCannonLeft : Actions.SwivelCannonRight);

    private void OmegaFaceSouth()
    {
        omega?.SetModeAttributeFlags(0x31);
        omega?.SetModelState(0x04);
        omega?.SetRotation(0f);
    }

    private void OmegaFaceNorth()
    {
        omega?.SetModeAttributeFlags(0x32);
        omega?.SetModelState(0x00);
        omega?.SetRotation(MathF.PI);
    }

    private void DropHelloPuddle(PartyRole role, bool near)
    {
        if (near)
            nearSolver = helloWorldFailures.Chain(role, true);
        else
            farSolver = helloWorldFailures.Chain(role, false);
        HopHelloPuddle(near);
    }

    private void HopHelloPuddle(bool near)
    {
        (near ? nearSolver : farSolver)?.CastSpell(omega);
    }

    // Delta arena transition animation (index 0x07).
    // Real game fires at +8/+24/+27/+42s relative to "Run: mi (Delta Version)" cast.
    private void EyeSpawn() => world.Map.AddEffect(0x00020001, rolls.EyeSpawn.EffectIndex);
    private void EyeStartCharging()  => world.Map.AddEffect(0x00800040, rolls.EyeSpawn.EffectIndex);
    private void EyeDoneCharging()  => world.Map.AddEffect(0x10000001, rolls.EyeSpawn.EffectIndex);
    private void EyeDespawn()    => world.Map.AddEffect(0x00080004, rolls.EyeSpawn.EffectIndex);
}
