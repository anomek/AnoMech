using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants;
using Actions = AnoMech.Scenarios.Top.TopActions;

namespace AnoMech.Scenarios.Top.P2PartySynergy;

public sealed class TopP2PartySynergyScenario : IScenario<TopP2PartySynergyRolls>
{
    public string Name => "Party Synergy";
    public IPhase Phase => TopZone.P2;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new TopP2PartySynergyAi(), new TopP2PartySynergyLpduAi()];

    private SimWorld world = null!;
    private SimParty party = null!;
    private Rolls<TopP2PartySynergyRolls> rolls = null!;
    private SimEnemy? omegaM, omegaF, omegaFClone;

    public void Run(SimWorld worldParam, Rolls<TopP2PartySynergyRolls> rollsParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        rolls = rollsParam;
        var solo = selectedAi is null;
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<Rolls<TopP2PartySynergyRolls>>)AiStrats[idx]).Run(rolls, world);

        Run_Omega_4000A4E9(solo);
        Run_Omega_4000A4E8(solo);
        Run_Omega_F_4000A4FD();
        Run_Omega_M_4000A4FE();
        if (!solo) Run_Omega_M_4000A4FF();
        if (!solo) Run_Optical_Unit_4000A3E7();
        Run_SuperliminalSteel();
        Run_Superfluid(solo);
        if (!solo) Run_Spotlight();
        if (!solo) Run_OptimizedFire();
        Run_InstanceEvents(solo);
        Run_PlayerTethers(solo);
        Run_PlayerLockons();
    }

    private void Run_InstanceEvents(bool solo)
    {
        var index = (byte)(rolls.NewNorthA.Index() + 1);
        world.Events.Add(7.93f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: index));
        world.Events.Add(17.95f, () => world.Map.AddEffect(packetFlags: 0x00800040U, index: index));
        if (solo) return;
        world.Events.Add(20.67f, () => world.Map.AddEffect(packetFlags: 0x10000001U, index: index));
        world.Events.Add(26.82f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: index));
    }

    private void Run_PlayerTethers(bool solo)
    {
        if (solo)
        {
            world.Events.Add(7.93f, () => party.ForEachActive(p => p.AddStatus(rolls.Glitch.StatusId, duration: 27f)));
            return;
        }
        world.Events.Add(7.93f, () =>
        {
            foreach (var marker in PlaystationMarker.All)
                if (rolls.Symbols.Holders(marker) is [var a, var b])
                    world.Tether(party.Living(a), party.Living(b), TetherId.Glitch, duration: 27.000f, debuffStatusId: rolls.Glitch.StatusId)
                         .SetConditionalStatus(StatusId.VulnerabilityUp, rolls.Glitch.Condition);
        });
    }

    private void Run_PlayerLockons()
    {
        world.Events.Add(7.93f, () =>
        {
            foreach (var (role, marker) in rolls.Symbols)
                party.Living(role)?.AttachLockonVfx(marker.Lockon(LockonId.PlaystationO));
        });
        world.Events.Add(22.63f, () =>
        {
            foreach (var role in rolls.Stacks.Holders()) 
                party.Living(role)?.AttachLockonVfx(LockonId.Stack);
        });
    }

    public void Tick(float delta, float elapsed) { }

    private void Run_Omega_4000A4E9(bool solo)
    {
        world.Events.Add(0f, () => omegaM = world.SpawnEnemy(new EnemySpawnConfig(InitialModeAttributeFlags: 0x10, BNpcBaseId: BNpcBaseId.OmegaM, NameId: BNpcNameId.OmegaM_1DD3, Level: 90, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.OmegaM, Placement: new Placement(new Vector3(-3f, 0f, 0f), MathF.PI))));
        world.Events.Add(1f, () => omegaM?.AddStatus(StatusId.OmegaM_D7E, statusParam: 490));
        world.Events.Add(1.88f, () => omegaM?.Cast(ActionId.PartySynergyM, animationLock: 3.1f));
        world.Events.Add(7.93f, () => omegaM?.SetTargetable(false));
        world.Events.Add(8.02f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(10.07f, () => omegaM?.SetPosition(new Placement(new Vector3(0.000f, 0.000f, 0.000f), -0.000f)));
        world.Events.Add(10.16f, () => omegaM?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(14.48f, () => omegaM?.Cast(Actions.SubjectSimulationF));
        world.Events.Add(16.61f, () => omegaM?.Cast(Actions.SubjectSimulationFWarpDown));
        if (solo) return;
        world.Events.Add(20.72f, () => omegaM?.Cast(Actions.SubjectSimulationFWarpUp));
        world.Events.Add(24.82f, () => omegaM?.Cast(Actions.Unknown7b20));
        world.Events.Add(28.93f, () => omegaM?.Cast(Actions.Discharger));
        world.Events.Add(36.50f, () => omegaM?.SetTargetable(true));
    }

    private void Run_Omega_4000A4E8(bool solo)
    {
        world.Events.Add(0f, () => omegaF = world.SpawnEnemy(new EnemySpawnConfig(InitialModeAttributeFlags: 0x10, BNpcBaseId: BNpcBaseId.OmegaF, NameId: BNpcNameId.OmegaM_1DD3, Level: 90, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.OmegaF, Placement: new Placement(new Vector3(3f, 0f, 0f), MathF.PI))));
        world.Events.Add(1f, () => omegaF?.AddStatus(StatusId.OmegaF, statusParam: 491));
        world.Events.Add(1.88f, () => omegaF?.BattleTalk(BattleTalkId.PartyMemberGeneration, 6000));
        world.Events.Add(1.92f, () => omegaF?.Cast(ActionId.PartySynergyF, animationLock: 3.1f));
        world.Events.Add(7.98f, () => omegaF?.SetTargetable(false));
        world.Events.Add(8.02f, () => omegaF?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(10.07f, () => omegaF?.SetPosition(rolls.NewNorthB.Apply(new Placement(new Vector3(0f, -0.000f, -13.000f), 0f))));
        world.Events.Add(10.16f, () => omegaF?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(14.48f, () => omegaF?.Cast(Actions.SubjectSimulationM));
        world.Events.Add(16.61f, () => omegaF?.Cast(Actions.Unknown7b17));
        if (solo) return;
        world.Events.Add(20.72f, () => omegaF?.Cast(Actions.Unknown7b1d));
        world.Events.Add(24.82f, () => omegaF?.Cast(Actions.Unknown7b1f));
        world.Events.Add(31.82f, () => omegaF?.Cast(Actions.EfficientBladework));
        world.Events.Add(36.50f, () => omegaF?.SetTargetable(true));
    }

    private void Run_Omega_F_4000A4FD()
    {
        world.Events.Add(2.23f, () => omegaFClone = world.SpawnEnemy(new EnemySpawnConfig(InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags, BNpcBaseId: BNpcBaseId.OmegaFClone, NameId: BNpcNameId.OmegaF, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OmegaFClone, Placement: new Placement(new Vector3(0.000f, -0.000f, 0.000f), 3.140f))));
        world.Events.Add(10.07f, () => rolls.AttackF.Reshape(omegaFClone));
        world.Events.Add(10.07f, () => omegaFClone?.SetPosition(rolls.CloneDirection.Apply(new Placement(new Vector3(0f, 0f, -10f), 0))));
        world.Events.Add(10.16f, () => omegaFClone?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(13.81f, () => omegaFClone?.Cast(rolls.AttackF.Action));
        world.Events.Add(18.44f, () => omegaFClone?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(20.66f, () => omegaFClone?.Despawn());
    }

    private void Run_Omega_M_4000A4FE()
    {
        SimEnemy? omega_M_4000A4FE = null;
        world.Events.Add(2.23f, () => omega_M_4000A4FE = world.SpawnEnemy(new EnemySpawnConfig(InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags, BNpcBaseId: BNpcBaseId.OmegaMClone, NameId: BNpcNameId.OmegaM, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OmegaMClone, Placement: new Placement(new Vector3(0.000f, -0.000f, 0.000f), 3.140f))));
        world.Events.Add(10.07f, () => rolls.AttackM.Reshape(omega_M_4000A4FE));
        world.Events.Add(10.07f, () => omega_M_4000A4FE?.SetPosition(rolls.CloneDirection.Flip().Apply(new Placement(new Vector3(0, 0, -10f), 0f))));
        world.Events.Add(10.16f, () => omega_M_4000A4FE?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(13.81f, () => omega_M_4000A4FE?.Cast(rolls.AttackM.Action));
        world.Events.Add(18.44f, () => omega_M_4000A4FE?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(20.66f, () => omega_M_4000A4FE?.Despawn());
    }

    private void Run_Omega_M_4000A4FF()
    {
        for (int i = 0; i < 4; i++) {
            SimEnemy? omega_M_4000A4FF = null;
            var position = rolls.NewNorthB.Rotate(1 + i * 2).Apply(new Placement(new Vector3(0, 0, -13), 0));
            world.Events.Add(2.23f, () => omega_M_4000A4FF = world.SpawnEnemy(new EnemySpawnConfig(InitialModeAttributeFlags: OmegaAttack.SpawnAttributeFlags, BNpcBaseId: BNpcBaseId.OmegaMClone, NameId: BNpcNameId.OmegaM, Level: 90, Targetable: false, EnemyList: EnemyListMode.OnlyWhenVisible, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OmegaMClone, Placement: new Placement(new Vector3(0.000f, -0.000f, 0.000f), 3.140f))));
            world.Events.Add(10.07f, () => omega_M_4000A4FF?.SetPosition(position));
            world.Events.Add(16.17f, () => omega_M_4000A4FF?.PlayActionTimeline(ActionTimelineId.WarpEnd));
            world.Events.Add(31.82f, () => omega_M_4000A4FF?.Cast(Actions.EfficientBladework));
            world.Events.Add(36.45f, () => omega_M_4000A4FF?.PlayActionTimeline(ActionTimelineId.WarpStart));
            world.Events.Add(38.71f, () => omega_M_4000A4FF?.Despawn());
        }
    }

    private void Run_Optical_Unit_4000A3E7()
    {
        SimEnemy? optical_Unit_4000A3E7 = null;
        world.Events.Add(0f, () => optical_Unit_4000A3E7 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.OpticalUnit, NameId: BNpcNameId.OpticalUnit, Level: 90, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.OpticalUnit, Placement: new Placement(new Vector3(0.150f, 0.000f, -0.600f), -0.000f))));
        world.Events.Add(7.93f, () => optical_Unit_4000A3E7?.SetPosition(rolls.NewNorthA.Apply(new Placement(new Vector3(0f, 0f, 45f), MathF.PI))));
        world.Events.Add(20.76f, () => optical_Unit_4000A3E7?.Cast(Actions.OpticalLaser));
        
    }

    private void Run_SuperliminalSteel()
    {
        if (rolls.AttackF != OmegaAttack.Legs) return;
        world.Events.Add(13.81f, () => omegaFClone?.CastFromHelper(Actions.SuperliminalSteelR, rolls.CloneDirection.Apply(Geometry.SuperliminalSteelOmenTargetR),
            at: rolls.CloneDirection.Apply(Geometry.SuperliminalSteelOmenPlacement)));
        world.Events.Add(13.81f, () => omegaFClone?.CastFromHelper(Actions.SuperliminalSteelL, rolls.CloneDirection.Apply(Geometry.SuperliminalSteelOmenTargetL),
            at: rolls.CloneDirection.Apply(Geometry.SuperliminalSteelOmenPlacement)));
    }

    private void Run_Superfluid(bool solo)
    {
        world.Events.Add(15.46f, () => omegaM?.CastFromHelper(ActionId.SuperfluidAnimationM, animationLock: 2.1f));
        world.Events.Add(15.95f, () => omegaF?.CastFromHelper(ActionId.SuperfluidAnimationF, animationLock: 2.1f));
        if (solo) return;
        world.Events.Add(23.88f, () => omegaF?.CastFromHelper(ActionId.SuperfluidAnimationM, animationLock: 2.1f));
        world.Events.Add(24.28f, () => omegaM?.CastFromHelper(ActionId.SuperfluidAnimationF, animationLock: 2.1f));
    }

    private void Run_Spotlight()
    {
        foreach (var role in rolls.Stacks.Holders())
            world.Events.Add(33.25f, () => omegaF?.CastFromHelper(Actions.Spotlight, role));
    }

    private void Run_OptimizedFire()
    {
        foreach (var role in PerRole.All)
            world.Events.Add(21.74f, () => omegaM?.CastFromHelper(Actions.OptimizedFireIII, role, at: new Placement(new Vector3(0f, 0f, -10f), 0f)));
    }
}
