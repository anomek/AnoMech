using AnoMech.Core.EnemyActions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.Scenarios;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;
using AnoMech.Scenarios.Umad.P2Forsaken.Ai;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P2Forsaken;

public sealed class UmadP2ForsakenScenario : IMultiplayerReplayable
{
    public string Name => "Forsaken";
    public IPhase Phase => UmadZone.P2;
    public bool SupportsMultiplayer => true;

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly UmadP2ForsakenSettingsWindow settingsWindow = new();

    public IReadOnlyList<IScenarioAi> AiStrats =>
    [
        new UmadP2ForsakenKroxyRinonAi(),
        new UmadP2ForsakenSouthFlexAi(),
        new UmadP2ForsakenLpduBuddiesAi(),
        new UmadP2ForsakenP3ZBuddyMeowAi(),
        new UmadP2ForsakenZP6SouthAdjustAi(),
        new UmadP2ForsakenYanAi(),
    ];

    // NA holds the existing strats; EU holds this branch's new strats — isolated copies
    // of NA strats over their own forked helpers ("p3Z Buddy Meow" from Kroxy-Rinon 341,
    // "zP6 South adjust" from South Flex 341).

    private UmadP2ForsakenState state = null!;
    private SimWorld world = null!;
    private SimParty party = null!;

    // The current run's randomized per-run assignments, exposed so
    // MultiplayerManager can read them after a host Start and broadcast them --
    // lets a peer's local "debug: bot controls my character" mode replay the
    // same choreography a host-side bot in that role would produce. Mirrors
    // UmadP3BlackHoleScenario.LastState.
    public UmadP2ForsakenState? LastState { get; private set; }

    // Edge-triggers BuildMidRunUpdateMessage -- see IMultiplayerReplayable.BuildMidRunUpdateMessage.
    private string? lastBroadcastLockonsKey;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        state = new UmadP2ForsakenState(world.Rng, party, settingsWindow.Overrides);
        LastState = state;
        lastBroadcastLockonsKey = null;
        if (selectedAi is { } idx && idx >= 0 && idx < AiStrats.Count)
            ((IScenarioAi<UmadP2ForsakenState>)AiStrats[idx]).Run(state, world);
        Run_Kefka_40004FD3();
        Run_Kefka_40004FAC();
        Run_Kefka_40004FD0();
        Run_InstanceEvents();
        Run_OtherDebuffs();
        Run_PlayerLockons();
    }

    private void RunTower(float timeBase, Direction direction)
    {
        
        world.Events.Add(timeBase, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: (byte)(direction.Index() + 1)));
        world.Events.Add(timeBase + 3f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: (byte)(direction.Index() + 1)));
    }
    
    private void Run_InstanceEvents()
    {
        world.Events.Add(2.37f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: (byte)0x11));
        world.Events.Add(9.43f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: (byte)0x11));
        world.Events.Add(11.04f, () => world.Map.AddEffect(packetFlags: 0x00040001U, index: (byte)0x12));
        
        Direction d1, d2;
        (d1, d2) = state.GetTowers(0);
        RunTower(12.51f, d1);
        RunTower(12.51f, d2);
        (d1, d2) = state.GetTowers(1);
        RunTower(22.53f, d1);
        RunTower(22.53f, d2);
        (d1, d2) = state.GetTowers(2);
        RunTower(33.56f, d1);
        RunTower(33.56f, d2);
        (d1, d2) = state.GetTowers(3);
        RunTower(43.58f, d1);
        RunTower(43.58f, d2);
        (d1, d2) = state.GetTowers(4);
        RunTower(54.61f, d1);
        RunTower(54.61f, d2);
        (d1, d2) = state.GetTowers(5);
        RunTower(64.63f, d1);
        RunTower(64.63f, d2);
        (d1, d2) = state.GetTowers(6);
        RunTower(75.67f, d1);
        RunTower(75.67f, d2);
        (d1, d2) = state.GetTowers(7);
        RunTower(85.68f, d1);
        RunTower(85.68f, d2);
    }

    private void Run_OtherDebuffs()
    {
        
        world.Events.Add(11.04f, () => party.ForEachActive(p => p.AddStatus(StatusId.SpellsTrouble, duration: 999f, statusParam: 4)));
        world.Events.Add(11.04f, () => party.ForEachActive(p => p.AddStatus(StatusId.Unknown13DC)));
    }

    private void Run_PlayerLockons()
    {
        world.Events.Add(11.04f, () => party.ForEachActive(c => c.AttachLockonVfx(state.Lockons[((ISimPartyMember)c).Role]))); 
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        Towers.ResolveTower(world, resolved, ActionId.ThePathOfLight, UmadActions.TheRiverOfLight, minSoakers: 2);
        ResolveSoakers(resolved);
    }

    public void Tick(float delta, float elapsed) { }
    
    private SimEnemy? kefka;

    private void Run_Kefka_40004FD3()
    {
        kefka = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.GodKefka, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible, LayoutId: BNpcLayoutId.GodKefka, Placement: new Placement(new Vector3(0.000f, 0.000f, 0.000f), 0.000f)));
        foreach (var at in new[] { 1.30f, 11.35f, 14.39f, 17.43f, 20.47f, 24.50f })
            world.Events.Add(at, () => kefka?.Cast(UmadActions.AutoAttack, party.Get(PartyRole.OffTank)));
        world.Events.Add(2.46f, () => kefka?.Cast(UmadActions.Forsaken));
        world.Events.Add(10.38f, () => world.Map.SetWeather(89, transition: 2f));
        
        RunKefkaEndAttack(kefka, 0, 25.61f);
        RunKefkaEndAttack(kefka, 1, 46.75f);
        RunKefkaEndAttack(kefka, 2, 67.76f);
        RunKefkaEndAttack(kefka, 3, 88.81f);
        
        world.Events.Add(109.47f, () => kefka?.Cast(UmadActions.AutoAttack, party.Get(PartyRole.OffTank)));
        world.Events.Add(110.84f, () => kefka?.Cast(UmadActions.LightOfJudgment));
        world.Events.Add(116.40f, () => world.Map.SetWeather(79, transition: 0f));
    }
    
   private IReadOnlyList<SimCharacter> EndAttackTargets = [];
    
    private void RunKefkaEndAttack(SimEnemy? kefka, int index, float start)
    {
        var end = state.EndAttacks[index];
        world.Events.Add(start, () => kefka?.Cast(end.CastBarAction, animationLock: 0.2f));
        world.Events.Add(start + 6.7f, () =>
        {
            if (kefka == null) return;
            EndAttackTargets = party.Find.ClosestN(kefka.Position, 4);
            if (EndAttackTargets.Count > 0) kefka.Cast(end.KefkaHit, EndAttackTargets[0]);
        });
        world.Events.Add(start + 12.8f, () => kefka?.Face(party.Player));
        world.Events.Add(start + 12.9f, () => kefka?.Cast(end.AllThingsEnding));
        world.Events.Add(start + 18f, () => kefka?.Face(party.Get(PartyRole.OffTank)));
    }

    private void RunTower(float start, int index)
    {
        world.Events.Add(start, () =>
        {
            towerRound = index;
            kefka?.CastFromHelper(UmadActions.ThePathOfLight, at: TowerSpot(index, 0));
            kefka?.CastFromHelper(UmadActions.ThePathOfLight, at: TowerSpot(index, 1));
        });
    }

    private Placement TowerSpot(int round, int tower)
    {
        var (d1, d2) = state.GetTowers(round);
        return (tower == 0 ? d1 : d2).Apply(new Placement(new Vector3(0.000f, 0.000f, -8.000f), 0));
    }

    // The round whose towers resolve next: each tower's soakers take its lockons from the state.
    private int towerRound;

    // UNVERIFIED: a tower resolves whatever its pair does; no pull fails one tower alone.
    private void ResolveSoakers(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != ActionId.ThePathOfLight || resolved.Hits.Count != 2) return;
        var tower = Vector3.DistanceSquared(resolved.Origin.Position, TowerSpot(towerRound, 0).Position) < 1f ? 0 : 1;
        for (var i = 0; i < resolved.Hits.Count; i++) ResolveTower(resolved.Hits[i]);
        var lockons = state.TowerLockons[towerRound * 2 + tower];
        foreach (var (soaker, lockon) in resolved.Hits.OrderBy(h => ((ISimPartyMember)h).Role).Zip(lockons))
            world.Events.Add(0.6f, () => ReassignLockon(soaker, lockon));
    }

    private void ReassignLockon(SimCharacter soaker, uint lockon)
    {
        var role = ((ISimPartyMember)soaker).Role;
        soaker.RemoveStatus(StatusId.SpellsTrouble, stacks: 1);
        state.Lockons[role] = soaker.HasStatus(StatusId.SpellsTrouble) ? lockon : 0;
        if (state.Lockons[role] != 0) soaker.AttachLockonVfx(lockon);
        DiagnosticLog.Info($"Lockon reassignment {role}={state.Lockons[role]}");
    }
    
    private void ResolveTower(SimCharacter character)
    {
        var lockon = state.Lockons[((ISimPartyMember)character).Role];
        world.Events.Add(0.6f, () =>
        {
            switch (lockon)
            {
                case LockonId.ForsakenStack:
                    kefka?.CastFromHelper(UmadActions.Spelldriver, character);
                    break;
                case LockonId.ForsakenChariot:
                    kefka?.CastFromHelper(UmadActions.Spellscatter, character);
                    break;
                case LockonId.ForsakenCone:
                    var position = character.Placement();
                    var closest = party.Find.Closest(character.Position, character);
                    if (closest != null) position = position.Face(closest.Position);
                    kefka?.CastFromHelper(UmadActions.Spellwave, at: position, originator: character);
                    break;
            }
        });
    }

    private void Run_Kefka_40004FAC()
    {
        RunTower(22.66f, 0);
        RunTower(32.67f, 1);
        RunTower(43.71f, 2);
        RunTower(53.72f, 3);
        RunTower(64.76f, 4);
        RunTower(74.77f, 5);
        RunTower(85.81f, 6);
        RunTower(95.82f, 7);
    }
    
    // Based on logs, clones end up 4y away from their target
    // TODO: verify in simulator
    private void RunCloneEndAttack(SimEnemy? enemy, float start, int number, int index)
    {
        var end = state.EndAttacks[number];
        world.Events.Add(start - 0.5f, () => enemy?.SetPosition(new Vector3(0, 0, 0)));
        world.Events.Add(start, () =>
        {
            if (EndAttackTargets.Count > index + 1) enemy?.Cast(end.CloneHit, EndAttackTargets[index + 1]);
        });
        world.Events.Add(start + 6f, () => enemy?.Face(party.Player));
        world.Events.Add(start + 6.1f, () => enemy?.Cast(end.AllThingsEnding));
        world.Events.Add(start + 14.1f, () => enemy?.PlayActionTimeline(ActionTimelineId.WarpStart));
    }

    
    private void Run_Kefka_40004FD0()
    {
        for (int i = 0; i < 3; i++)
        {
            SimEnemy? kefka_40004FD0 = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId: BNpcBaseId.KefkaClone, NameId: BNpcNameId.Kefka, Level: 100, Targetable: false, EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.HiddenUntilShown, LayoutId: BNpcLayoutId.KefkaClone, Placement: new Placement(new Vector3(0.000f, 0.000f, 0.000f), 0.000f)));
            RunCloneEndAttack(kefka_40004FD0, 32.35f, 0, i);
            RunCloneEndAttack(kefka_40004FD0, 53.59f, 1, i);
            RunCloneEndAttack(kefka_40004FD0, 74.61f, 2, i);
            RunCloneEndAttack(kefka_40004FD0, 95.51f, 3, i);
        }
    }

    public MpMessage? BuildReplayStateMessage()
        => LastState is { } s ? new P2AiReplayStateMessage(s.EndAttacks, s.NewNorth.RadiansFromNorth, s.Rotation, s.Lockons) : null;

    public object? StartReplay(MpMessage message, int aiIndex, PartyRole myRole, SimWorld replayWorld)
    {
        if (message is not P2AiReplayStateMessage msg) return null;
        var shadowState = UmadP2ForsakenState.FromNetworkReplay(msg.EndAttacks, msg.NewNorthRadians, msg.Rotation, msg.Lockons);
        ((IScenarioAi<UmadP2ForsakenState>)AiStrats[aiIndex]).Run(shadowState, replayWorld);
        return shadowState;
    }

    public MpMessage? BuildMidRunUpdateMessage()
    {
        if (LastState is not { } s) return null;
        var lockonsKey = string.Join(",", s.Lockons.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));
        if (lastBroadcastLockonsKey == lockonsKey) return null;
        lastBroadcastLockonsKey = lockonsKey;
        DiagnosticLog.Info($"[Multiplayer] Host: broadcasting P2 Lockons update -- [{lockonsKey}].");
        return new P2LockonsUpdateMessage(new Dictionary<PartyRole, uint>(s.Lockons));
    }

    public void ApplyMidRunUpdate(object shadowStateObj, MpMessage message)
    {
        if (shadowStateObj is UmadP2ForsakenState shadowState && message is P2LockonsUpdateMessage update)
            shadowState.Lockons = update.Lockons;
    }
}
