using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Core.Game;

// Solo practice affordances that span runs: the clean-run streak and auto-restart.
public sealed class PracticeLoop
{
    private readonly Game game;
    private RunScenarioParams? lastRun;
    private IScenario? lastScenario;

    private RunScenarioParams[] set = [];
    private bool starting;
    public int SetIndex { get; private set; }
    public int SetCount => set.Length;
    public bool InSet => set.Length != 0;
    public string? SetMessage { get; private set; }
    public event Action<RunScenarioParams>? SetStepStarted;

    public void StartSet(RunScenarioParams[] steps)
    {
        if (steps.Length == 0 || steps.Any(s => s.Scenario.Phase.Zone != steps[0].Scenario.Phase.Zone))
            throw new ArgumentException("練習必須屬於同一副本。");
        AutoRestart = false;
        set = steps.ToArray();
        SetIndex = 0;
        SetMessage = null;
        LaunchStep();
    }

    private void LaunchStep()
    {
        starting = true;
        var current = set;
        var step = current[SetIndex];
        game.EnterAndStart(step, SessionMode.Local, error =>
        {
            if (current == set && error != null) CancelSet($"第 {SetIndex + 1} 段未能開始：{error}");
        }, () => current == set);
    }

    public void CancelSet(string? message = null)
    {
        set = [];
        starting = false;
        SetMessage = message;
    }

    public bool AutoRestart { get; set; }
    public int Streak { get; private set; }

    public PracticeLoop(Game game)
    {
        this.game = game;
        game.InstanceExited += () => CancelSet();
        game.RunStarted += OnRunStarted;
        game.RunFinished += OnRunFinished;
        game.PartyMemberKilled += OnPartyMemberKilled;
        game.MechanicFailed += _ => EndStreak();
    }

    private void OnRunStarted(RunScenarioParams p, bool local)
    {
        if (InSet && starting && local && p.Party == set[SetIndex].Party && p.Scenario == set[SetIndex].Scenario)
        {
            starting = false;
            SetStepStarted?.Invoke(p);
        }
        else CancelSet();
        // Restarting the same scenario is the normal way to extend a streak.
        if (p.Scenario != lastScenario)
            Streak = 0;
        lastScenario = p.Scenario;
        // A host rerunning on its own would desync the session.
        lastRun = local ? p : null;
    }

    private void OnRunFinished(bool clean)
    {
        if (InSet && starting) return;
        if (clean) Streak++;
        if (InSet)
        {
            if (++SetIndex < set.Length) LaunchStep();
            else CancelSet($"已完成全部 {set.Length} 段練習。");
            return;
        }
        if (AutoRestart && lastRun is { } p)
            game.StartScenario(p);
    }

    private void OnPartyMemberKilled(PartyRole role, string cause, uint? actionId, ushort? statusId) => EndStreak();

    private void EndStreak()
    {
        if (InSet && !starting) CancelSet($"第 {SetIndex + 1} 段失敗，已停止連續練習。");
        Streak = 0;
        AutoRestart = false;
    }
}
