using System;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

internal sealed class ManaHandler : IUserActionHandler
{
    private const ushort ThinAir = 1217, Freecure = 155;
    private float tick;
    private static bool UsesMana(JobId job) => job is JobId.Paladin or JobId.WhiteMage or JobId.Sage or JobId.Scholar or JobId.Astrologian or JobId.Summoner;
    public void OnScenarioStart() => tick = 0f;
    public void OnSessionEnd() => tick = 0f;

    public void OnAction(ActionType type, uint actionId)
    {
        var job = PlayerJob.Current;
        if (type != ActionType.Action || !UsesMana(job) ||
            Plugin.Game?.Player is not { Dead: false } player) return;
        var sheet = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        var cost = sheet.TryGetRow(actionId, out var action)
            ? BaseMpCost(action.PrimaryCostType, action.PrimaryCostValue, job) : 0;
        if (job == JobId.Paladin && PlayerJob.Level >= 64) cost /= 2;
        if (job == JobId.WhiteMage && cost > 0)
        {
            if (actionId == 135 && player.HasStatus(Freecure)) cost = 0;
            else if (player.HasStatus(ThinAir))
            {
                player.RemoveStatus(ThinAir);
                cost = 0;
            }
        }
        if (Jobs.ScholarStateHandler.UsesRecitation(player, actionId)) cost = 0;
        var max = (int)Natives.BattleCharas.LocalPlayer.MaxMana;
        var restore = actionId switch
        {
            15 when job == JobId.Paladin && PlayerJob.Level >= 58 && PlayerCombo.IsActiveContinuation(actionId) => 1000,
            16457 when job == JobId.Paladin && PlayerJob.Level >= 72 && PlayerCombo.IsActiveContinuation(actionId) => 1000,
            29 when job == JobId.Paladin && PlayerJob.Level >= 58 => 500,
            16460 or 36918 or 36919 or 25747 when job == JobId.Paladin => 500,
            166 when job == JobId.Scholar => max / 5,
            37017 or 37018 when job == JobId.Astrologian => max / 5,
            3571 when job == JobId.WhiteMage => max / 20,
            24296 or 24298 or 24299 or 24303 when job == JobId.Sage => max * 7 / 100,
            _ => 0,
        };
        AdjustMana(restore - cost);
    }

    internal static int BaseMpCost(int costType, int costValue, JobId job = default) =>
        costType is 3 or 70 || job == JobId.Summoner && costType is 72 or 73 or 74 ? costValue * 100 : 0;

    public void OnTick(float deltaSeconds)
    {
        if (!UsesMana(PlayerJob.Current) || Plugin.Game is not { Player: { Dead: false } player } game)
        {
            tick = 0f;
            return;
        }
        if (game.Paused) return;
        tick += deltaSeconds * game.EventTimeScale;
        var pulses = (int)(tick / 3f);
        if (pulses == 0) return;
        tick %= 3f;
        var lucid = PlayerJob.Current != JobId.Paladin && player.HasStatus(1204) ? 550 : 0;
        AdjustMana(pulses * ((Plugin.Condition[ConditionFlag.InCombat] ? 200 : 600) + lucid));
    }

    private static void AdjustMana(int delta)
    {
        if (delta == 0 || Plugin.Game?.Player is not { } player) return;
        var native = Natives.BattleCharas.LocalPlayer;
        var value = (uint)Math.Clamp((int)native.Mana + delta, 0, (int)native.MaxMana);
        if (value != native.Mana) player.SetMana(value);
    }
}
