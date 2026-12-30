using System;
using AnoMech.Core.UserActions;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace AnoMech.Core.Native.Implementations;

internal sealed unsafe class SummonerGaugeHud : IDisposable
{
    private const string PopulateGaugeSignature =
        "4C 8B DC 49 89 53 10 53 56 48 83 EC 48 48 8B 1D ?? ?? ?? ?? 48 8B F2 48 85 DB 0F 84 ?? ?? ?? ?? 0F B6 05 ?? ?? ?? ?? 2C 1A 3C 01";

    private const int PhaseIndex = 5, TimeLeftIndex = 6, TimeMaxIndex = 7;
    private delegate void PopulateGaugeDelegate(void* context, NumberArrayData* values);
    private Hook<PopulateGaugeDelegate>? hook;
    private bool installAttempted;
    private int phase, timeLeft, timeMax;

    public void SetCountdown(int activePhase, int remainingMs, int durationMs)
    {
        (phase, timeLeft, timeMax) = (activePhase, remainingMs, durationMs);
        if (phase == 0 || installAttempted) return;
        installAttempted = true;
        if (!Plugin.SigScanner.TryScanText(PopulateGaugeSignature, out var address))
        {
            Plugin.Log.Warning("Could not locate the Summoner trance gauge HUD updater.");
            return;
        }
        hook = Plugin.GameInterop.HookFromAddress<PopulateGaugeDelegate>(address, PopulateGauge);
        hook.Enable();
    }

    private void PopulateGauge(void* context, NumberArrayData* values)
    {
        hook!.Original(context, values);
        if (phase == 0 || timeLeft <= 0 || values == null || values->Size <= TimeMaxIndex ||
            PlayerJob.Current != JobId.Summoner || Plugin.Game?.World.Map.IsInInstance != true) return;

        // The native HUD checks the client pet slot before it selects the active demi plate.
        values->SetValueIfDifferent(PhaseIndex, phase);
        values->SetValueIfDifferent(TimeLeftIndex, timeLeft);
        values->SetValueIfDifferent(TimeMaxIndex, timeMax);
    }

    public void Dispose() => hook?.Dispose();
}
