using System;
using System.Collections.Generic;
using AnoMech.Core.Native.Implementations;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// A gauge with time-based behavior (on top of action-driven writes), ticked each frame
// while the player is on `Job`:
//  - regen (decay=false): +Amount every Seconds, capped at the gauge Max (WHM Lily, SGE Addersgall).
//  - decay (decay=true):  reset to 0 Seconds after the last action write (GNB combo timer).
// Both are server-driven in the real game (the ActorGauge packet the sim firewalls), so we
// run them here and send the ActorGauge ourselves. `writeTimer` (optional) is the gauge's own countdown field
// (WhiteMage.LilyTimer, Sage.AddersgallTimer) — the visible fill ring; kept in sync as ms.
internal unsafe delegate bool GaugeCondition(JobGaugeManager* jgm);

internal sealed unsafe class TimedGauge(JobId job, ResourceGauge gauge, float seconds, bool decay, int amount = 1,
    GaugeWriter? writeTimer = null, GaugeCondition? isActive = null, bool continueAtCap = false,
    bool countdown = false, bool useScenarioTime = false, bool pauseWhenInactive = false)
{
    public JobId Job => job;
    public ResourceGauge Gauge => gauge;
    public float Seconds => seconds;
    public bool Decay => decay;
    public int Amount => amount;
    public GaugeWriter? WriteTimer => writeTimer;
    public GaugeCondition? IsActive => isActive;
    public bool ContinueAtCap => continueAtCap;
    public bool Countdown => countdown;
    public bool UseScenarioTime => useScenarioTime;
    public bool PauseWhenInactive => pauseWhenInactive;
}

internal sealed unsafe class TimedGaugeHandler : IUserActionHandler
{
    internal sealed class Tracker { public float Timer; public int LastValue = -1; }
    private readonly Dictionary<TimedGauge, Tracker> trackers = new();

    public void OnScenarioStart() => trackers.Clear();
    public void OnSessionEnd() => trackers.Clear();

    internal void SeedDecay(TimedGauge gauge, JobGaugeManager* jgm, float remaining)
    {
        var timer = Math.Clamp(remaining, 0f, gauge.Seconds);
        if (timer == 0f) gauge.Gauge.Set(jgm, 0);
        trackers[gauge] = new Tracker { LastValue = gauge.Gauge.Read(jgm), Timer = timer };
        gauge.WriteTimer?.Invoke(jgm, (int)(timer * 1000f));
    }

    internal void SeedRegen(TimedGauge gauge, JobGaugeManager* jgm, float elapsed)
    {
        var tracker = new Tracker { Timer = Math.Clamp(elapsed, 0f, gauge.Seconds) };
        TickRegen(gauge, tracker, jgm, 0f);
        trackers[gauge] = tracker;
    }

    public void OnTick(float deltaSeconds)
    {
        var job = PlayerJob.Current;
        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;

        foreach (var tg in JobActions.TimedGauges)
        {
            if (tg.Job != job) continue;
            if (!trackers.TryGetValue(tg, out var tr)) trackers[tg] = tr = new Tracker();
            var dt = tg.UseScenarioTime && Plugin.Game is { } game
                ? (game.Paused ? 0f : deltaSeconds * game.EventTimeScale) : deltaSeconds;
            if (tg.Decay) TickDecay(tg, tr, jgm, dt);
            else TickRegen(tg, tr, jgm, dt);
        }
    }

    internal static void TickRegen(TimedGauge tg, Tracker tr, JobGaugeManager* jgm, float dt)
    {
        var cap = tg.Gauge.Capacity(PlayerJob.Level);
        if (tg.IsActive?.Invoke(jgm) == false && tg.PauseWhenInactive) dt = 0f;
        if ((!tg.PauseWhenInactive && tg.IsActive?.Invoke(jgm) == false) || (!tg.ContinueAtCap && tg.Gauge.Read(jgm) >= cap))
        {
            tr.Timer = 0f;
            tg.WriteTimer?.Invoke(jgm, 0);
            return;
        }
        tr.Timer += Math.Max(0f, dt);
        while (tg.Seconds > 0f && tr.Timer >= tg.Seconds)
        {
            tr.Timer -= tg.Seconds;
            tg.Gauge.Add(jgm, tg.Amount);
            if (!tg.ContinueAtCap && tg.Gauge.Read(jgm) >= cap)
            {
                tr.Timer = 0f;
                tg.WriteTimer?.Invoke(jgm, 0);
                return;
            }
        }
        var displayed = tg.Countdown ? tg.Seconds - tr.Timer : tr.Timer;
        tg.WriteTimer?.Invoke(jgm, (int)(Math.Max(0f, displayed) * 1000f));
    }

    private static void TickDecay(TimedGauge tg, Tracker tr, JobGaugeManager* jgm, float dt)
    {
        var value = tg.Gauge.Read(jgm);
        if (value != tr.LastValue)
        {
            if (value > 0) tr.Timer = tg.Seconds;
            tr.LastValue = value;
        }
        if (value <= 0)
        {
            tr.Timer = 0f;
            tg.WriteTimer?.Invoke(jgm, 0);
            return;
        }
        tr.Timer = Math.Max(0f, tr.Timer - Math.Max(0f, dt));
        tg.WriteTimer?.Invoke(jgm, (int)(tr.Timer * 1000f));
        if (tr.Timer == 0f) { tg.Gauge.Set(jgm, 0); tr.LastValue = 0; }
    }
}
