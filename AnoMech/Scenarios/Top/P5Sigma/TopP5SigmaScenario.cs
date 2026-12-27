using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P5Sigma;

public sealed class TopP5SigmaScenario : IScenario<TopP5SigmaRolls>
{
    public string Name => "Sigma";
    public IPhase Phase => TopZone.P5;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP5SigmaAi(), new TopP5SigmaTuuflessAi()];


    private Rolls<TopP5SigmaRolls> rolls = null!;
    private SimWorld world = null!;
    private SimParty party = null!;
    private HelloWorldFailures helloWorldFailures = null!;
    private GlitchPairs glitchPairs = null!;
    private SimEnemy? omegaM, beetle;

    public void Run(SimWorld worldParam, Rolls<TopP5SigmaRolls> rollsParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        rolls = rollsParam;
        helloWorldFailures = new HelloWorldFailures(world, () => omegaM);
        glitchPairs = new GlitchPairs(world, rolls.Symbols, rolls.Glitch);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<Rolls<TopP5SigmaRolls>>)AiStrats[idx]).Run(rolls, world);

        Run_Omega_M_4000A63C();
        Run_Omega_4000A68F();
        Run_Omega_4000A690();
        Run_Right_Arm_Unit_4000A643();
        Run_Omega_4000A408();
        Run_SuperfluidHelper();
        Run_EventObj_1EB83C_4000A6E7();
        Run_EventObj_1EB83E_4000A6E8();
        Run_Rear_Power_Unit_4000A641();
        Run_Omega_F_4000A40B_2();
        Run_Omega_F_4000A40C_2();
        Run_PlayerTethers();
        Run_OtherDebuffs();
        Run_PlayerLockons();
    }
    
    public void OnActionResolved(ActionResolved resolved) => helloWorldFailures.OnActionResolved(resolved);
    public void OnStatusLost(StatusLost lost) => helloWorldFailures.OnStatusLost(lost);
    public void OnStatusAdded(StatusAdded added) => helloWorldFailures.OnStatusAdded(added);

    public void Tick(float delta, float elapsed)
    {
    }
    
    private void Run_PlayerTethers()
    {
        world.Events.Add(11.82f, () => glitchPairs.Tether(duration: 32.000f));
    }

    private void Run_OtherDebuffs()
    {
        foreach (var role in rolls.Dynamis.Holders()) party.Living(role)?.AddStatus(StatusId.QuickeningDynamis);
        world.Events.Add(11.82f, () => party.Living(rolls.HelloWorlds.Holder(HelloWorldDebuff.NearWorld))?.AddStatus(StatusId.HelloNearWorld, 56.000f));
        world.Events.Add(11.82f, () => party.Living(rolls.HelloWorlds.Holder(HelloWorldDebuff.DistantWorld))?.AddStatus(StatusId.HelloDistantWorld, 56.000f));
        world.Events.Add(28.39f, () => party.ForEachActive(member => member.AddStatus(StatusId.Looper, 18.000f)));
    }

    private void Run_PlayerLockons()
    {
        world.Events.Add(11.82f, glitchPairs.MarkSymbols);
        world.Events.Add(21.9f, () =>
        {
            foreach (var role in WaveCannonTargets) party.Living(role)?.AttachLockonVfx(LockonId.WaveCannon);
        });
    }


    private void Run_Omega_M_4000A63C()
    {
        world.Events.Add(0f, () => omegaM = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OmegaMDynamis, NameId: BNpcNameId.OmegaMDynamis, Level: 90, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.OmegaMDynamis, Placement: new Placement(new Vector3(0.000f, 0.000f, 5.000f), MathF.PI), InitialModeAttributeFlags: 0x32, Statuses: [new SpawnStatus(StatusId.OmegaM)])));
        world.Events.Add(0.1f, () => omegaM?.SetTarget(party.Get(PartyRole.MainTank), follow: false));
        world.Events.Add(2.46f, () => omegaM?.Cast(ActionId.Teleport7b42, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(3.65f, () => omegaM?.BattleTalk(BattleTalkId.AmplificationInconsistent, 6000));
        world.Events.Add(3.75f, () => omegaM?.Cast(Actions.RunMiSigmaVersion));
        world.Events.Add(11.82f, () => omegaM?.SetTargetable(false));
        world.Events.Add(11.87f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(13.88f, () => omegaM?.SetPosition(OmegaMSpot));
        world.Events.Add(13.96f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(26.16f, () => omegaM?.Cast(Actions.SubjectSimulationFDynamis));
        world.Events.Add(28.25f, () => omegaM?.Cast(Actions.SubjectSimulationFWarpDown));
        world.Events.Add(32.36f, () => omegaM?.Cast(Actions.Unknown7f30));
        world.Events.Add(36.47f, () => omegaM?.Cast(Actions.Unknown7b20));
        world.Events.Add(38.56f, () => omegaM?.Cast(ActionId.Teleport7b43, Vector3.Zero, animationLock: 1.1f));
        world.Events.Add(39.3f, () => omegaM?.SetPosition(Vector3.Zero));
        world.Events.Add(39.68f, () => omegaM?.Cast(Actions.Discharger));
        world.Events.Add(42.79f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(45.82f, () =>
        {
            if (rolls.OmegaF != OmegaAttack.Legs) return;
            omegaM?.SetModeAttributeFlags(rolls.OmegaF.AttributeFlags);
            omegaM?.SetModelState(0x04);
        });
        world.Events.Add(45.88f, () => omegaM?.SetPosition(rolls.NewNorthB.Apply(new Placement(new Vector3(0f, 0f, -10f), 0))));
        world.Events.Add(45.97f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(59.62f, () => omegaM?.Cast(rolls.OmegaF.Action));
        world.Events.Add(64.21f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpStart));
        // UNVERIFIED: no replay shows the legs form reverting.
        world.Events.Add(66.26f, () =>
        {
            if (rolls.OmegaF != OmegaAttack.Legs) return;
            omegaM?.SetModeAttributeFlags(0x32);
            omegaM?.SetModelState(0x00);
        });
        world.Events.Add(69.29f, () => omegaM?.SetPosition(new Placement(Vector3.Zero, 3.142f)));
        world.Events.Add(69.38f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(72.46f, () => omegaM?.SetTargetable(true));
    }


    private void Run_Omega_4000A68F()
    {
        world.Events.Add(3.84f, () => beetle = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.BeetleHelper, NameId: BNpcNameId.OmegaBeetle, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.BeetleHelper, Placement: rolls.NewNorthA.Apply(new Placement(new Vector3(0f, 0f, 20f), MathF.PI)))));
        world.Events.Add(19.93f, () => beetle?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(27.63f, () => beetle?.Cast(ActionId.ProgramLoop, animationLock: 3.1f));
        world.Events.Add(30.75f, () => beetle?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(44.87f, () => beetle?.Despawn());
    }

    private void Run_Omega_4000A690()
    {
        SimEnemy? omega_4000A690 = null;
        world.Events.Add(3.84f, () => omega_4000A690 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.FinalHelper, NameId: BNpcNameId.OmegaFinal, Level: 90, Targetable: false, EnemyList: EnemyListMode.Manual, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.FinalHelper, Placement: rolls.NewNorthA.Apply(new Placement(new Vector3(0.000f, -0.000f, 0.000f), 0)))));
        world.Events.Add(12.27f, () => omega_4000A690?.SetVisibleInEnemyList(true));
        world.Events.Add(16.95f, () => omega_4000A690?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(22f, () => omega_4000A690?.Cast(ActionId.WaveCannon, animationLock: 3.1f));
        world.Events.Add(33.25f, () => omega_4000A690?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(35.65f, () => omega_4000A690?.Despawn());
    }

    private void Run_Right_Arm_Unit_4000A643()
    {
        for(int i = 0; i < 2; i++)
        {
            var offset = i * 2 - 1; // -1, 1
            SimEnemy? unit = null;
            SimTether? tether = null;
            world.Events.Add(1, () => unit = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.RightArmUnit, NameId: BNpcNameId.RightArmUnit, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.RightArmUnit,
                                                                  Placement: rolls.NewNorthA.Apply(new Placement(new Vector3(7.07f * offset, -0.000f, 7.07f), 0f)).Face(Vector3.Zero))));
            world.Events.Add(11.91f, () => unit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
            world.Events.Add(12.53f, () => tether = world.TetherFarestPlayer(unit, TetherId.AutoTarget)
                                                         .SetAutoFaceTarget(true));
            world.Events.Add(30.84f, () => tether?.Despawn());
            world.Events.Add(30.93f, () => unit?.Cast(Actions.HyperPulseSigma));
            world.Events.Add(32.98f, () => unit?.PlayActionTimeline(ActionTimelineId.WarpStart));
            world.Events.Add(33.2f, () => unit?.SetTarget(null));
            world.Events.Add(45.88f, () => unit?.SetPosition(rolls.NewNorthB.Apply(new Placement(new Vector3(14.14f * offset, 0.000f, 14.14f), 0f)).Face(Vector3.Zero)));
            world.Events.Add(45.97f, () => unit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
            world.Events.Add(46.59f, () => tether = world.TetherFarestPlayer(unit, TetherId.AutoTarget)
                  .SetAutoFaceTarget(true));
            world.Events.Add(67.85f, () => tether?.Despawn());
            world.Events.Add(67.97f, () => unit?.Cast(Actions.HyperPulseSigma));
            world.Events.Add(70.05f, () => unit?.PlayActionTimeline(ActionTimelineId.WarpStart));
            world.Events.Add(70.24f, () => unit?.SetTarget(null));
        }
    }

    private void Run_Omega_4000A408()
    {
        HelloWorld[] solvers = [
            helloWorldFailures.Chain(rolls.HelloWorlds.Holder(HelloWorldDebuff.NearWorld), true),
            helloWorldFailures.Chain(rolls.HelloWorlds.Holder(HelloWorldDebuff.DistantWorld), false)];
        foreach (var role in WaveCannonTargets)
            world.Events.Add(31.02f, () => FireWaveCannon(role));
        for (int index = 0; index < 6; index++)
        {
            var solver = solvers[index % 2];
            world.Events.Add(67.8f + index / 2, () => solver.CastSpell(omegaM));
        }
    }

    private IEnumerable<PartyRole> WaveCannonTargets => PerRole.All.Where(role => !rolls.WaveCannonSkips.Holds(role));

    private void FireWaveCannon(PartyRole role)
    {
        if (party.Living(role) is not { } target) return;
        beetle?.CastFromHelper(Actions.WaveCannon, at: new Placement(Vector3.Zero, 0f).Face(target.Position));
    }

    private Placement OmegaMSpot => rolls.NewNorthA.Apply(new Placement(new Vector3(0f, 0f, -20f), 0f));

    private void Run_SuperfluidHelper()
    {
        world.Events.Add(27.06f, () => omegaM?.CastFromHelper(ActionId.SuperfluidAnimationM, at: OmegaMSpot, animationLock: 2.1f));
        world.Events.Add(35.93f, () => omegaM?.CastFromHelper(ActionId.SuperfluidAnimationF, at: OmegaMSpot, animationLock: 2.1f));
    }

    private void Run_EventObj_1EB83C_4000A6E7()
    {
        for (int index = 0; index < 6; index++)
        {
            var i = index;
            var tower = Towers[i];
            if (tower == null) continue;
            SimEventObject? eventObj_1EB83C_4000A6E7 = null;
            var config = new EventObjectSpawnConfig { EObjId = EObjId.TowerTimer, Placement = new Placement(tower.Position, -0.000f), TimelineState = 2 };
            world.Events.Add(33.64f, () => eventObj_1EB83C_4000A6E7 = world.SpawnEventObject(BindTowerLayout(config, 0x40)));
            world.Events.Add(43.68f, () => eventObj_1EB83C_4000A6E7?.Despawn());
        }
    }

    private void Run_EventObj_1EB83E_4000A6E8()
    {
        for(int index = 0; index < 6; index++)
        {
            var i = index;
            var tower = Towers[i];
            if (tower == null) continue;
            var eObjId = tower.MinPlayers == 1 ? EObjId.TowerSolo : EObjId.TowerPair;
            ushort[] stateIds = tower.MinPlayers == 1 ? [0x8, 0x10] : [0x8, 0x10, 0x20];
            SimTower? towerObject = null;
            var config = new EventObjectSpawnConfig { EObjId = eObjId, Placement = new Placement(tower.Position, -0.000f) };
            world.Events.Add(33.64f, () => towerObject = world.SpawnTower(BindTowerLayout(config, 0x48), stateIds, EObjId.TowerStateUnk, Geometry.TowerRadius));
            world.Events.Add(43.68f, () =>
            {
                StorageViolation(towerObject, tower.MinPlayers);
                towerObject?.Despawn();
            });
        }
    }

    // An underfilled tower casts Obliteration in place of its Storage Violation.
    private void StorageViolation(SimTower? tower, int minPlayers)
    {
        if (tower is null) return;
        beetle?.CastFromHelper(tower.Occupants < minPlayers ? Actions.StorageViolationObliteration
            : minPlayers == 1 ? Actions.StorageViolationSolo : Actions.StorageViolationPair, at: new Placement(tower.Position, 0f));
    }

    // A tower on the 22.5°-offset ring is that spot's layout EObj, bound to the director. Its Arg2
    // numbers it from the rolled north (`arg2Base` + 0..7). Off the ring it stays unbound.
    private EventObjectSpawnConfig BindTowerLayout(EventObjectSpawnConfig config, uint arg2Base)
    {
        const float step = MathF.PI / 4f;
        var position = config.Placement.Position;
        var angle = MathF.Atan2(position.X, -position.Z) - step / 2f;
        var spot = MathF.Round(angle / step);
        if (MathF.Abs(angle - spot * step) > 0.01f) return config;
        var ring = ((int)spot % 8 + 8) % 8;
        var fromNorth = ((ring - (int)MathF.Round(rolls.AdjustedNorthA.RadiansFromNorth / step)) % 8 + 8) % 8;
        return config with
        {
            LayoutId = EObjId.TowerRingLayoutIds[ring],
            EventId = EObjId.TowerEventId,
            TargetableStatus = 5,
            Arg2 = (arg2Base + (uint)fromNorth) << 16 | 3,
        };
    }

    private void Run_Rear_Power_Unit_4000A641()
    {
        SimEnemy? rear_Power_Unit_4000A641 = null;
        world.Events.Add(1f, () => rear_Power_Unit_4000A641 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.RearPowerUnit, NameId: BNpcNameId.RearPowerUnit, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.RearPowerUnit, Placement: rolls.NewNorthB.Apply(new Placement(new Vector3(0.000f, -0.000f, 0.000f), 0f)))));
        world.Events.Add(45.97f, () => rear_Power_Unit_4000A641?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(47.88f, () => rear_Power_Unit_4000A641?.AttachLockonVfx(rolls.Spinner.LockonId));
        world.Events.Add(54.97f, () => rear_Power_Unit_4000A641?.Cast(Actions.RearLasersCharging, rolls.NewNorthB.Apply(new Vector3(0f, 0f, -25f))));
        for (int i = 0; i < 13; i++)
        {
            var placement = rolls.NewNorthB.Apply(new Placement(new Vector3(0.000f, 0.000f, 0.000f), rolls.Spinner.Mul * (i + 1) * MathF.PI / 20));
            world.Events.Add(58.54f + i * 0.58f, () => rear_Power_Unit_4000A641?.SetPosition(placement));
            world.Events.Add(58.59f + i * 0.58f, () => rear_Power_Unit_4000A641?.Cast(Actions.RearLasersShoot, placement.MoveForward(-25f).Position));
        }
        world.Events.Add(66.13f, () => rear_Power_Unit_4000A641?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    private void Run_Omega_F_4000A40B_2()
    {
        if (rolls.OmegaF == OmegaAttack.Legs)
            world.Events.Add(59.66f, () => omegaM?.CastFromHelper(Actions.SuperliminalSteelR, rolls.NewNorthB.Apply(Geometry.SuperliminalSteelOmenTargetR),
                at: rolls.NewNorthB.Apply(Geometry.SuperliminalSteelOmenPlacement)));
    }

    private void Run_Omega_F_4000A40C_2()
    {
        if (rolls.OmegaF == OmegaAttack.Legs)
            world.Events.Add(59.66f, () => omegaM?.CastFromHelper(Actions.SuperliminalSteelL, rolls.NewNorthB.Apply(Geometry.SuperliminalSteelOmenTargetL),
                at: rolls.NewNorthB.Apply(Geometry.SuperliminalSteelOmenPlacement)));
    }

    private Tower?[] Towers
        => (rolls.Glitch == GlitchType.Mid ? MidGlitchTowers : FarGlitchTowers)
           .Select(t => t == null ? t : t with { Position = rolls.AdjustedNorthA.Apply(t.Position) })
           .ToArray();

    // MidGlitch: 6 towers on the 22.5°-offset inner ring at radius 17, rotated so the two
    // adjacent SOLOs frame compass N (bossmod-canonical: relNorth → N).
    // N half holds only the two SOLOs; S half going E→W is PAIR, SOLO, SOLO, PAIR.
    // 15.706 = 17·cos 22.5°, 6.506 = 17·sin 22.5°.
    private static readonly Tower?[] MidGlitchTowers =
    {
        new(new Vector3(+15.706f, 0f, +6.506f), MinPlayers: 2), // PAIR ESE (112.5°)
        new(new Vector3(-15.706f, 0f, +6.506f), MinPlayers: 2), // PAIR WSW (247.5°)
        new(new Vector3(+6.506f, 0f, -15.706f), MinPlayers: 1), // SOLO NNE (22.5°)
        new(new Vector3(-6.506f, 0f, -15.706f), MinPlayers: 1), // SOLO NNW (337.5°)
        new(new Vector3(+6.506f, 0f, +15.706f), MinPlayers: 1), // SOLO SSE (157.5°)
        new(new Vector3(-6.506f, 0f, +15.706f), MinPlayers: 1), // SOLO SSW (202.5°)
    };

    // FarGlitch: 5 towers, following bossmod P5Sigma.cs (apex pair at rel N, base pairs at
    // rel SE/SW, solos at rel W/E), rotated so the apex pair-tower is at compass N.
    // UNVERIFIED: radius 17 is assumed to match MidGlitch and the positions are placed on
    // true cardinals/intercardinals. Neither is observed; treat both as guesses.
    // 12.021 = 17/√2.
    private static readonly Tower?[] FarGlitchTowers =
    {
        new(new Vector3(0f, 0f, -17f), MinPlayers: 2),           // PAIR apex N (0°)
        new(new Vector3(+12.021f, 0f, +12.021f), MinPlayers: 2), // PAIR base SE (135°)
        new(new Vector3(-12.021f, 0f, +12.021f), MinPlayers: 2), // PAIR base SW (225°)
        new(new Vector3(+17f, 0f, 0f), MinPlayers: 1),           // SOLO E (90°)
        new(new Vector3(-17f, 0f, 0f), MinPlayers: 1),           // SOLO W (270°)
        null
    };
}
