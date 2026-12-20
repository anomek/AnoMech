using System;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

internal sealed class ManaHandler : IUserActionHandler
{
    private float tick;
    public void OnScenarioStart() => tick = 0f;
    public void OnSessionEnd() => tick = 0f;

    public void OnAction(ActionType type, uint actionId)
    {
        if (type != ActionType.Action || PlayerJob.Current != JobId.Paladin ||
            Plugin.Game?.Player is not { Dead: false }) return;
        var sheet = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        var cost = sheet.TryGetRow(actionId, out var action)
            ? BaseMpCost(action.PrimaryCostType, action.PrimaryCostValue) : 0;
        if (PlayerJob.Level >= 64) cost /= 2;
        var restore = actionId switch
        {
            15 when PlayerJob.Level >= 58 && PlayerCombo.IsActiveContinuation(actionId) => 1000,
            16457 when PlayerJob.Level >= 72 && PlayerCombo.IsActiveContinuation(actionId) => 1000,
            29 when PlayerJob.Level >= 58 => 500,
            16460 or 36918 or 36919 or 25747 => 500,
            _ => 0,
        };
        AdjustMana(restore - cost);
    }

    internal static int BaseMpCost(int costType, int costValue) => costType is 3 or 70 ? costValue * 100 : 0;

    public void OnTick(float deltaSeconds)
    {
        if (PlayerJob.Current != JobId.Paladin || Plugin.Game is not { Player: { Dead: false } } game)
        {
            tick = 0f;
            return;
        }
        if (game.Paused) return;
        tick += deltaSeconds * game.EventTimeScale;
        var pulses = (int)(tick / 3f);
        if (pulses == 0) return;
        tick %= 3f;
        AdjustMana(pulses * (Plugin.Condition[ConditionFlag.InCombat] ? 200 : 600));
    }

    private static void AdjustMana(int delta)
    {
        if (delta == 0 || Plugin.Game?.Player is not { } player) return;
        var native = Natives.BattleCharas.LocalPlayer;
        var value = (uint)Math.Clamp((int)native.Mana + delta, 0, (int)native.MaxMana);
        if (value != native.Mana) player.SetMana(value);
    }
}
