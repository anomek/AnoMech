using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Dsr.DsrConstants;
using Actions = AnoMech.Scenarios.Dsr.DsrActions;

namespace AnoMech.Scenarios.Dsr.P7ExaflaresEdge;

// DSR P7's first Exaflare's Edge: three exaflares erupt where they start, Flames or Ice of Ascalon
// goes off around Thordan, then the exaflares roll out across the arena. Trinity's autos are left out.
public sealed class DsrP7ExaflaresEdgeScenario : IScenario
{
    public string Name => "Exaflare's Edge";
    public IPhase Phase => DsrZone.P7;
    public bool SupportsSolo => true;

    public IReadOnlyList<IScenarioAi> AiStrats => [new DsrP7ExaflaresEdgeAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DsrP7ExaflaresEdgeSettingsWindow settingsWindow = new();

    private SimWorld world = null!;
    private DsrP7ExaflaresEdgeState state = null!;
    private SimEnemy? thordan;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new DsrP7ExaflaresEdgeState(world.Rng, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DsrP7ExaflaresEdgeState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0.00f, PlacePlayersUnderThordan);
        world.Events.Add(0.00f, SpawnThordan);
        world.Events.Add(1.93f, () => thordan?.BattleTalk(BattleTalkId.ExaflaresEdge, 4000));
        world.Events.Add(2.00f, () => thordan?.Cast(ActionId.ExaflaresEdge, animationLock: 4.1f));
        world.Events.Add(2.00f, MarkExaflares);
        world.Events.Add(2.97f, GlowSword);
        world.Events.Add(9.08f, () => thordan?.RemoveStatus(StatusId.AscalonGlow));
        world.Events.Add(9.13f, () => thordan?.CastFromHelper(state.FlamesOfAscalon ? Actions.FlamesOfAscalon : Actions.IceOfAscalon));
        world.Events.Add(10.87f, () => RollExaflares(1));
        world.Events.Add(12.72f, () => RollExaflares(2));
        world.Events.Add(14.57f, () => RollExaflares(3));
        world.Events.Add(16.49f, () => RollExaflares(4));
        world.Events.Add(18.32f, () => RollExaflares(5));
    }

    private void PlacePlayersUnderThordan()
    {
        foreach (var player in world.Party.Players().ToList())
            if (player.IsAlive()) player.TeleportTo(new Placement(Vector3.Zero, MathF.PI));
    }

    private void SpawnThordan()
    {
        thordan = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.DragonKingThordan,
            NameId: BNpcNameId.DragonKingThordan,
            Level: Level,
            Targetable: true,
            Placement: new Placement(Vector3.Zero, DsrP7ExaflaresEdgeState.RotationOf(DsrP7ExaflaresEdgeState.ThordanFacing)),
            LayoutId: LayoutId.DragonKingThordan));
    }

    private void GlowSword() =>
        thordan?.AddStatus(StatusId.AscalonGlow, statusParam: state.FlamesOfAscalon ? StatusId.FlamesOfAscalonGlow : StatusId.IceOfAscalonGlow);

    private void MarkExaflares()
    {
        foreach (var exaflare in state.Exaflares)
            thordan?.CastFromHelper(Actions.ExaflaresEdgeHit, at: exaflare.Start);
    }

    private void RollExaflares(int step)
    {
        foreach (var line in state.Exaflares.SelectMany(e => e.Lines).Where(l => l.Steps.Count >= step))
            thordan?.CastFromHelper(Actions.ExaflaresEdgeFollowUp, at: new Placement(line.Steps[step - 1], line.Rotation));
    }
}
