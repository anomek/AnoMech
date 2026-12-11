using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Scenarios;
using Dalamud.Game.Text;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

public enum SessionMode
{
    // Single player.
    Local,
    // Runs the scenario for a multiplayer lobby.
    Host,
    // Sets the same stage but never runs or ticks the scenario's own logic; the host's packets
    // drive the run.
    Peer,
}

// One scenario run inside an InstanceSession, from Start to the reset, restart or leave that Ends
// it. Owns everything a restart has to redo: seating the party, the scenario's spawns and
// timeline, the run's death/mistake bookkeeping and its music.
public sealed class ScenarioSession
{
    // How long Events has to stay empty before it counts as "reached the end cleanly". Covers a
    // death whose failure check trails a few frames behind the scenario's own last scheduled
    // action.
    private const float MechanicResultSettleSeconds = 1f;
    private const float MistakeMarkCooldownSeconds = 1f;

    // Bardam's Mettle's Success/Failure marks (Checkmark/X): unnamed actions whose AnimationEnd
    // gimmick timeline plays the mark on the target. Every player in the party gets the run's.
    public const uint MechanicSuccessActionId = 9450;
    public const uint MechanicFailureActionId = 9451;

    // The dungeon's invisible helper, which casts both marks at each player.
    public const uint MarkHelperBNpcBase = 0x18D6;
    private const float FreezeDelaySeconds = 5f;
    private static readonly EnemySpawnConfig MarkHelper = new(BNpcBaseId: MarkHelperBNpcBase, Level: 1,
        EnemyList: EnemyListMode.Never, Visibility: SpawnVisibility.InvisibleHelper);

    private readonly SimWorld world;
    private readonly InstanceSession instance;
    private readonly RunScenarioParams run;
    private readonly IReadOnlyList<PartySlot?> roster;

    private float elapsed;
    private float? finishedElapsed;
    private bool resultReported;
    private bool firstDeathShown;
    private bool freezeScheduled;
    // Godmode deaths never set deathOccurred, so this is the only mistake signal spanning both modes.
    private float? lastMistakeElapsed;
    // With mechanicFailed, the source of truth for "did this run fail": a queue running dry says
    // nothing about either.
    private bool deathOccurred;
    private bool mechanicFailed;
    private readonly List<RunIssue> issues = [];
    private SimEnemy? markHelper;

    public IScenario Scenario => run.Scenario;
    public SessionMode Mode { get; }

    // Set once the post-first-death freeze timer fires; Game stops ticking the sim while true.
    public bool Paused { get; private set; }

    // Deaths (godmode's too) and failed mechanics, in the order they happened.
    public IReadOnlyList<RunIssue> Issues => issues;
    public bool Ended { get; private set; }

    private bool HasFailed => deathOccurred || mechanicFailed;

    public SessionStatus Status =>
        Paused ? SessionStatus.Frozen
        : HasFailed ? (resultReported ? SessionStatus.CompletedFailed : SessionStatus.Failed)
        : resultReported ? (lastMistakeElapsed is null ? SessionStatus.Succeeded : SessionStatus.CompletedWithMistake)
        : lastMistakeElapsed is null ? SessionStatus.Running
        : SessionStatus.RunningWithMistake;

    // Raised once, when the timeline ran dry and stayed so with the run not failed. clean: no
    // mistake marked either.
    public event Action<bool>? Finished;
    // Raised once, when a failed run is over: frozen after a death, or its timeline ran dry.
    public event Action? FailureSettled;
    public event Action<string>? MechanicFailed;

    private ScenarioSession(SimWorld world, InstanceSession instance, RunScenarioParams run, IReadOnlyList<PartySlot?> roster)
    {
        this.world = world;
        this.instance = instance;
        this.run = run;
        this.roster = roster;
        Mode = instance.Mode;
    }

    // Null, with why, when the run can't start in `instance`. Touches nothing, so a refused restart
    // leaves the current run playing.
    public static ScenarioSession? Create(SimWorld world, InstanceSession instance, RunScenarioParams run, out string? refusal)
    {
        refusal = Refusal(instance, run, out var roster);
        if (refusal is null) return new ScenarioSession(world, instance, run, roster!);
        Plugin.Log.Warning($"ScenarioSession: refusing to start {run.Scenario.Name} -- {refusal}.");
        return null;
    }

    private static string? Refusal(InstanceSession instance, RunScenarioParams run, out IReadOnlyList<PartySlot?>? roster)
    {
        roster = null;
        var scenario = run.Scenario;
        if (!instance.IsLoaded || instance.Zone != scenario.Phase.Zone) return $"not in {scenario.Phase.Zone.Name}";
        // A deferred start may land in a state the click didn't see.
        if (Natives.Zone.StartBlockedReason(out _) is { } blocked) return blocked;

        // Per-player settings the fight can't produce together. Empty for a peer and for solo,
        // so only a host's own setup is refused here; this is the funnel every entry point
        // (both windows, /ano start) passes through.
        if (scenario.SettingsConflicts is { Count: > 0 } conflicts)
        {
            foreach (var conflict in conflicts)
                Plugin.Log.Warning($"ScenarioSession: {scenario.Name} settings conflict -- {conflict}");
            return "impossible scenario settings";
        }

        var player = Natives.BattleCharas.LocalPlayer;
        if (!player.Exists) return "no local player";

        roster = run.Party.Roster(player.ClassJob);
        if (instance.Mode != SessionMode.Peer && roster.Any(slot => slot is null))
        {
            if (!scenario.SupportsSolo) return $"{scenario.Name} does not support Solo mode";
            if (run.SelectedAi is not null) return "a strat needs a full party";
        }
        return null;
    }

    public void Start()
    {
#if DEBUG
        // Here rather than in scenario.Run (which peers skip).
        DiagnosticLog.Clear();
#endif
        // The run's clock starts at 0, as EventScheduler.FromRunStart's offsets assume: a stay's
        // first run follows no End to have cleared it.
        world.Events.Clear();
        var phase = Scenario.Phase;
        var zone = phase.Zone;
        world.PlaceWaymarks(ResolveWaymarks(zone, run.SelectedWaymark));
        var seed = run.Seed ?? Random.Shared.Next();
        world.Reseed(seed);
        world.Failed += OnMechanicFailed;
        Plugin.Log.Info($"Game: {Scenario.Name} seed {seed}");
        world.ApplyParty(roster);
        instance.ApplyPhase(phase);
        Natives.Director.Commence();
        // zone.Run also creates the arena boundary PlacePlayer's out-of-arena check reads, so that
        // check no-ops for a peer.
        if (Mode != SessionMode.Peer)
        {
            // Log-and-rethrow, so the exception reaches our own log too.
            world.SimEvents.Listener = Scenario;
            world.SpawnHelperPool(zone.DutyInitData.HelperPool);
            try
            {
                zone.Run(world);
                phase.Run(world);
                Scenario.Run(world, run.SelectedAi);
            }
            catch (Exception e)
            {
                DiagnosticLog.Warn($"[ScenarioSession.Start] zone/phase/scenario.Run threw -- scenario load aborted here: {e}");
                throw;
            }
            if (Plugin.Config.EnableMechanicResultMarks) markHelper = world.SpawnEnemy(MarkHelper);
        }
        // Both host and peer: RunInstanceEvents carries no RNG/AI/damage-check dependency.
        Scenario.RunInstanceEvents(world);
        instance.PlacePlayer();
        Natives.UserActions.OnScenarioStart();
        StartMusic();
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[AnoMech] Starting: {Scenario.FullName()}{(Mode != SessionMode.Peer && roster.Any(slot => slot is null) ? " (Solo)" : "")}" });
    }

    public void Tick(float deltaSeconds)
    {
        if (Mode == SessionMode.Peer) return;
        elapsed += deltaSeconds;
        Scenario.Tick(deltaSeconds, elapsed);
        UpdateMechanicResult(deltaSeconds);
    }

    // Infers a clean run from Events running dry and staying empty, rather than needing each
    // scenario to report its own completion.
    private void UpdateMechanicResult(float deltaSeconds)
    {
        if (resultReported) return;
        if (!world.Events.IsEmpty)
        {
            finishedElapsed = null;
            return;
        }
        finishedElapsed = (finishedElapsed ?? 0f) + deltaSeconds;
        if (finishedElapsed < MechanicResultSettleSeconds) return;
        resultReported = true;
        if (HasFailed)
        {
            SettleFailure();
            return;
        }
        var clean = lastMistakeElapsed is null;
        if (clean) PlayMark(MechanicSuccessActionId);
        Finished?.Invoke(clean);
    }

    // A death reported in this run, godmode or not: the first one's overlay, and the mistake mark.
    public void OnDeathReported(string describedTarget, string cause)
    {
        issues.Add(new RunIssue(elapsed, $"{describedTarget} died: {cause}"));
        if (!firstDeathShown)
        {
            firstDeathShown = true;
            Plugin.ToastGui.ShowError($"{describedTarget} died: {cause}");
        }
        MarkMistake();
    }

    private void OnMechanicFailed(string reason, bool freeze)
    {
        mechanicFailed = true;
        issues.Add(new RunIssue(elapsed, reason));
        DiagnosticLog.Warn($"[ScenarioSession] Mechanic failed at t={elapsed:F2}: {reason}");
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[AnoMech] Mechanic failed: {reason}" });
        MarkMistake();
        MechanicFailed?.Invoke(reason);
        if (freeze) ScheduleFreeze();
    }

    private void MarkMistake()
    {
        if (lastMistakeElapsed is { } last && elapsed - last <= MistakeMarkCooldownSeconds) return;
        lastMistakeElapsed = elapsed;
        PlayMark(MechanicFailureActionId);
    }

    private void SettleFailure()
    {
        var lines = string.Join("; ", issues.Select(i => $"{i.Description} ({i.Time:F1}s)"));
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.SystemMessage, Message = $"[AnoMech] Run failed: {lines}" });
        FailureSettled?.Invoke();
    }

    private void PlayMark(uint actionId)
    {
        if (Plugin.Config.EnableMechanicResultMarks && markHelper is { IsActive: true } helper)
            foreach (var player in world.Party.Players()) helper.Cast(actionId, player, animationLock: 0f);
    }

    // A death that took a member down; the first one freezes the run 5s later.
    public void OnKilled()
    {
        deathOccurred = true;
        ScheduleFreeze();
    }

    private void ScheduleFreeze()
    {
        if (freezeScheduled) return;
        freezeScheduled = true;
#if DEBUG
        AnoMech.Windows.DamageDebugWindow.Instance?.Freeze();
#endif
        world.Events.Add(FreezeDelaySeconds, () =>
        {
            Paused = true;
            SettleFailure();
        });
    }

    public void End()
    {
        Ended = true;
        world.Failed -= OnMechanicFailed;
        world.Events.Clear();
        world.Despawn();
#if DEBUG
        AnoMech.Windows.DamageDebugWindow.Instance?.ResetFreeze();
#endif
    }

    private void StartMusic()
    {
        var phase = Scenario.Phase;
        DiagnosticLog.Info($"[Bgm] Suppress scenario BGM: {(Plugin.Config.SuppressBgm ? "on" : "off")}.");
        if (!Plugin.Config.SuppressBgm && phase.Bgm != 0)
            world.PlayBgm(phase.Bgm, Scenario.BgmSecondsAtStart);
    }

    // The selected preset, or [0] as the default.
    private static IReadOnlyList<Waymark> ResolveWaymarks(IZone zone, int selectedWaymark)
    {
        var presets = zone.WaymarkPresets;
        if (selectedWaymark >= 0 && selectedWaymark < presets.Count)
            return presets[selectedWaymark].Markers;
        return presets[0].Markers;
    }
}

public sealed record RunIssue(float Time, string Description);
