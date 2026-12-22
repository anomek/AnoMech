using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P25Intermission.FruP25IntermissionState;
using static AnoMech.Scenarios.Fru.P25Intermission.FruP25IntermissionTimeline;

namespace AnoMech.Scenarios.Fru.P25Intermission;

public sealed class FruP25IntermissionScenario : IScenario
{
    public string Name => "Ice Veil / 水晶階段";
    public IPhase Phase => FruZone.P25;
    public IReadOnlyList<IScenarioAi> AiStrats => [new FruP25IntermissionJpAi()];
    public object SettingsOverrides => settings;
    private readonly FruP25IntermissionSettings settings = new();
    private SimWorld world = null!;
    private FruP25IntermissionState state = null!;
    private IScenarioAi<FruP25IntermissionState>? ai;
    private readonly List<SimEnemy> lights = [];
    private readonly List<SimEnemy> darks = [];
    private readonly List<SimTether> lightLinks = [];
    private readonly List<(SimEnemy Crystal, SimCharacter Target)> rayTargets = [];
    private uint puddleIndex;
    private SimEnemy ice = null!;
    private SimEnemy gaia = null!;
    private SimEnemy usurper = null!;

    public void DrawSettings()
    {
        var speed = settings.CrystalBreakSpeed;
        string[] labels = ["Fast (15s after spawn)", "Normal (19s after spawn)", "Slow (23s / three rays)"];
        if (ImGui.Combo("Light crystals##fru25", ref speed, labels, labels.Length)) settings.CrystalBreakSpeed = speed;
        ImGui.TextWrapped("JP 野團：MT 北／ST 南／D1 西／D2 東處理光水晶；D3 西北／H2 東北／H1 西南／D4 東南負責闇水晶，持續向場外誘導扇形。");
        ImGui.TextWrapped("中央起步 → 絕對零度 → 擊退 10 碼並冰凍 → 解除冰凍後可移動 → 水晶生成。坦克／近戰處理光水晶，補師／遠程誘導闇水晶。");
        ImGui.TextWrapped("Yoruha：自動定時破晶走位練習，非 DPS 檢查。轉場不播放完整過場影片；首輪攻擊的細部對齊及原生特效仍待遊戲內校準。");
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new(settings);
        lights.Clear();
        darks.Clear();
        lightLinks.Clear();
        rayTargets.Clear();
        puddleIndex = 0;
        ai = selectedAi is { } index ? (IScenarioAi<FruP25IntermissionState>)AiStrats[index] : null;
        world.Events.Add(0f, BeginOpening);
        world.Events.Add(0f, () => ai?.Run(state, world));
        world.Events.Add(AbsoluteZeroAt, () => usurper.CastFromHelper(FruP25IntermissionActions.AbsoluteZero, at: new(Vector3.Zero, 0)));
        world.Events.Add(KnockbackAt, () => usurper.CastFromHelper(FruP25IntermissionActions.SwellingFrost, at: new(Vector3.Zero, 0)));
        world.Events.Add(14.2f, SpawnCentralActors);
        world.Events.Add(ThawAt, Thaw);
        world.Events.Add(CrystalsAt, SpawnCrystals);
        world.Events.Add(EndlessIceAgeAt, () => ice.Cast(FruP25IntermissionActions.EndlessIceAge));
        var attacks = new List<(float At, Action Run)>();
        for (var at = FirstBlizzardAt; at + 3.3f < FinishAt; at += 5.2f) attacks.Add((at, Blizzard));
        for (var at = FirstStormAt; at < state.BreakAt; at += 3.2f) attacks.Add((at, Storm));
        attacks.Add((RayTethersAt, RayTethers));
        attacks.Add((FirstRayAt, RayDrop));
        attacks.Add((FirstRayAt + 2, RayDrop));
        attacks.Add((FirstRayAt + 4, RayDrop));
        attacks.Add((state.BreakAt, BreakLights));
        foreach (var attack in attacks.OrderBy(a => a.At)) world.Events.Add(attack.At, attack.Run);
        world.Events.Add(FinishAt, Icecrusher);
    }

    private void BeginOpening()
    {
        foreach (var member in world.Party.AllMembers())
        {
            member.StopMoving();
            member.SetPosition(new Vector3(0, 0, -0.25f));
        }
        usurper = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.UsurperP2, BNpcNameId.Usurper, Level,
            Targetable: false, Placement: new(Vector3.Zero, MathF.PI), ModelCharaId: ModelCharaId.UsurperLight))!;
        usurper.Cast(FruP25IntermissionActions.AbsoluteZeroCastId);
        world.Announce("P2.5 JP / Yoruha — 中央等待擊退；冰凍解除後再去各自水晶位置。");
    }

    private void SpawnCentralActors()
    {
        usurper.Despawn();
        ice = Spawn(17829, 9358, Vector3.Zero, false);
        gaia = Spawn(17830, BNpcNameId.Gaia, new(0, 0, 6), false);
        world.Tether(gaia, ice, 112, FinishAt - world.Events.Elapsed);
    }

    private void Thaw()
    {
        foreach (var member in world.Party.AllMembers()) member.RemoveStatus(FruP25IntermissionActions.DeepFreezeId);
        state.SpreadReady = true;
        world.Announce("冰凍解除 — 現在可移動；水晶尚未生成。坦近準備光水晶，遠補準備闇水晶誘導。");
    }

    private SimEnemy Spawn(uint npc, uint name, Vector3 position, bool targetable = true)
        => world.SpawnEnemy(new EnemySpawnConfig(npc, name, Level, Targetable: targetable, Placement: new(position, 0)))!;

    private void SpawnCrystals()
    {
        for (var i = 0; i < 4; i++)
        {
            var light = Spawn(17827, 13555, At(i * 2, 15));
            var dark = Spawn(17828, 13556, At(i * 2 + 1, 8), false);
            lights.Add(light);
            darks.Add(dark);
            lightLinks.Add(world.Tether(light, ice, 8));
            world.Tether(dark, ice, 8, FinishAt - world.Events.Elapsed);
        }
        world.Announce("水晶生成 — 坦近光水晶／遠補闇水晶向外誘導（定時破晶練習，非 DPS 檢查）。");
    }

    private SimCharacter? Nearest(SimEnemy crystal)
        => world.Party.AllMembers().Where(p => p.IsAlive()).MinBy(p => Vector3.DistanceSquared(p.Position, crystal.Position));

    private void Blizzard()
    {
        foreach (var dark in darks)
        {
            if (Nearest(dark) is not { } target) continue;
            var offset = target.Position - dark.Position;
            var rotation = MathF.Atan2(offset.X, offset.Z);
            dark.Face(target.Position);
            dark.Cast(40258, target);
            dark.CastFromHelper(FruP25IntermissionActions.Blizzard, at: new(dark.Position, rotation));
            state.Hazards.Add(new(dark.Position, rotation, 50, world.Events.Elapsed + 3, world.Events.Elapsed + 3.3f, Cone: true));
        }
    }

    private void Storm()
    {
        if (state.LightsBroken) return;
        foreach (var light in lights)
        {
            if (Nearest(light) is not { } target) continue;
            var position = target.Position;
            light.Cast(40255, target);
            light.CastFromHelper(FruP25IntermissionActions.Storm, position, at: new(position, 0));
            state.Hazards.Add(new(position, 0, 7, world.Events.Elapsed + 3, world.Events.Elapsed + 3.3f));
        }
    }

    private void RayTethers()
    {
        if (state.LightsBroken) return;
        foreach (var light in lights)
            if (Nearest(light) is { } target)
            {
                rayTargets.Add((light, target));
                lightLinks.Add(world.Tether(light, target, 84, 5.7f));
            }
    }

    private void RayDrop()
    {
        if (state.LightsBroken) return;
        foreach (var (light, target) in rayTargets)
        {
            if (!target.IsAlive()) continue;
            var position = target.Position;
            state.Hazards.Add(new(position, 0, 4, world.Events.Elapsed + 0.7f, FinishAt + 2, Puddle: true));
            world.Events.Add(0.7f, () =>
            {
                light.CastFromHelper(FruP25IntermissionActions.Ray, position, at: new(position, 0));
                // UNVERIFIED in-client: use the active spawn state of FRU's other persistent light puddles.
                world.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = 0x1EA1CB, Placement = new(position, 0), EventId = DirectorEventId,
                    TargetableStatus = 5, Arg2 = ((0x50 + puddleIndex++) << 16) | 3,
                });
            });
        }
    }

    private void BreakLights()
    {
        state.LightsBroken = true;
        foreach (var link in lightLinks) link.Despawn();
        foreach (var light in lights) light.Defeat();
        ice.SetTargetable(true);
        world.Announce("光水晶擊破 — 近戰／坦克回中央；遠程／補師留外側誘導闇扇形。");
    }

    private void Icecrusher()
    {
        if (!state.LightsBroken) return;
        ice.CancelCast(CastCancelReason.Interrupted);
        gaia.Cast(40121, ice);
        ice.Defeat();
        foreach (var dark in darks) dark.Despawn();
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId != FruP25IntermissionActions.BlizzardId) return;
        if (resolved.NpcHits.Any(npc => (ReferenceEquals(npc, ice) || lights.Contains(npc) && !state.LightsBroken || darks.Contains(npc))
                                      && Vector3.DistanceSquared(npc.Position, resolved.Origin.Position) > 0.01f))
            world.Fail("闇水晶扇形打中水晶／永久冰晶：請由最近玩家向外誘導。");
    }

    public void Tick(float delta, float elapsed)
    {
        state.Hazards.RemoveAll(h => h.EndsAt < elapsed);
        foreach (var member in world.Party.AllMembers().Where(p => p.IsAlive()).ToArray())
            if (!member.HasStatus(StatusId.Bleeding) && state.Hazards.Any(h => h.Puddle && elapsed >= h.ActiveAt && h.Contains(member.Position)))
            {
                member.AddStatus(StatusId.Bleeding, 30);
                world.Events.Add(1.5f, () => member.DieOfStatus(StatusId.Bleeding, "entered a Hiemal Ray puddle"));
            }
        ai?.Tick(state, world, delta);
    }
}
