using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Native.Implementations;

namespace AnoMech.Core.UserActions;

public enum StartingResource { Mp, Beast, Oath, Soul, Shroud, Heat, Battery, ConfiteorStep, ConfiteorTime,
    LemureShroud, VoidShroud, MachinistSummonSeconds, MachinistSummonBattery, RattlingCoils, SerpentOffering, AnguineTribute, ElementStance, UmbralHearts, AstralSoul, Paradox, Polyglot, EnochianProgress, Lilies, BloodLily, LilyProgress, Addersgall, Addersting, AddersgallProgress, KardiaTarget, BardSong, BardSongSeconds, BardRepertoire, BardSoulVoice, BardCoda, Aetherflow, FaerieGauge, FaerieSummoned, AstNextDraw, AstCardMask, SmnAetherflow, SmnCarbuncle, SmnOpening, SmnTranceSeconds, SmnRuby, SmnTopaz, SmnEmerald, SmnElement, SmnAttunement, SmnAttunementSeconds, DancerFeathers, DancerEsprit, DancerPartner, DancerDance, DancerProgress, DancerDanceSeconds }
public readonly record struct StartingCharges(int Available, int SecondsToNext);
public readonly record struct StartingStatus(int Remaining, int Stacks = 0);

public sealed class StartingStatePresets<T> where T : class
{
    public string Selected { get; set; } = "";
    public Dictionary<string, T> Presets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    internal T? Active => Presets.GetValueOrDefault(Selected);
}

public sealed record CombatStartingState
{
    public Dictionary<StartingResource, int> Resources { get; init; } = [];
    public Dictionary<uint, StartingCharges> Recasts { get; init; } = [];
    public Dictionary<ushort, StartingStatus> Statuses { get; init; } = [];
    public uint ComboAction { get; set; }
    public int ComboTime { get; set; }

    internal CombatStartingState Copy() => new()
    {
        Resources = new(Resources), Recasts = new(Recasts), Statuses = new(Statuses),
        ComboAction = ComboAction, ComboTime = ComboTime,
    };
}

internal static class JobStartingState
{
    internal static void Apply(TimedGaugeHandler timers, Jobs.BlackMageStateHandler blackMage, Jobs.BardStateHandler bard, Jobs.ScholarStateHandler scholar, Jobs.SummonerStateHandler summoner, Jobs.DancerStateHandler dancer)
    {
        var job = PlayerJob.Current;
        var level = PlayerJob.Level;
        if (Plugin.Game?.Player is not { Dead: false } player ||
            CombatStartingRules.ForJob(job) is not { } rules) return;
        var preset = Plugin.Config.CombatStartingPresets.GetValueOrDefault(job)?.GetValueOrDefault(level)?.Active;
        if (preset == null)
        {
            if (job != JobId.Summoner && (job != JobId.Astrologian || level < 30) &&
                (job != JobId.Dancer || level < 60)) return;
            preset = new CombatStartingState();
        }
        var maxMp = (int)Natives.BattleCharas.LocalPlayer.MaxMana;
        var resources = rules.Resources.Where(rule => level >= rule.Level).ToDictionary(rule => rule.Key,
            rule => Math.Clamp(preset.Resources.GetValueOrDefault(rule.Key, rule.Key == StartingResource.Mp ? maxMp : rule.Default),
                rule.Min, rule.MaxAt(level, maxMp)));
        var statuses = new Dictionary<ushort, StartingStatus>();
        foreach (var rule in rules.Statuses.Where(rule => level >= rule.Level))
        {
            var saved = preset.Statuses.GetValueOrDefault(rule.Id);
            var duration = Math.Clamp(saved.Remaining, 0, rule.Duration);
            var stacks = Math.Clamp(saved.Stacks, 0, rule.Duration == 0 ? 1 : rule.MaxStacks);
            if (rule.Duration == 0 ? stacks > 0 : duration > 0 && (rule.MaxStacks == 0 || stacks > 0))
                statuses[rule.Id] = new(duration, stacks);
        }
        KeepOne(statuses, 1932, 1933);
        KeepOne(statuses, 3901, 3833);
        KeepOne(statuses, 3828, 3827, 1902);
        KeepOne(statuses, 3858, 2587);
        KeepOne(statuses, 2588, 2589);
        KeepOne(statuses, 3860, 3859);
        KeepOne(statuses, 2590, 2591);
        if (resources.GetValueOrDefault(StartingResource.ConfiteorStep) > 0 &&
            resources.GetValueOrDefault(StartingResource.ConfiteorTime) > 0)
            statuses.Remove(3019);
        else if (resources.ContainsKey(StartingResource.ConfiteorStep)) resources[StartingResource.ConfiteorStep] = 0;
        if (resources.TryGetValue(StartingResource.LemureShroud, out var lemure))
        {
            if (lemure == 0) statuses.Remove(2593);
            if (!statuses.ContainsKey(2593)) resources[StartingResource.LemureShroud] = lemure = 0;
            if (resources.TryGetValue(StartingResource.VoidShroud, out var value))
                resources[StartingResource.VoidShroud] = lemure == 0 ? 0 : Math.Min(value, 5 - lemure);
            if (lemure > 0) statuses.Remove(3860);
            else { statuses.Remove(2590); statuses.Remove(2591); statuses.Remove(3857); }
        }
        KeepOne(statuses, 3672, 3772);
        KeepOne(statuses, 3645, 3646, 3647, 3648, 3649, 3650);
        if (resources.TryGetValue(StartingResource.AnguineTribute, out var tribute))
        {
            if (tribute == 0) statuses.Remove(3670);
            if (!statuses.ContainsKey(3670)) resources[StartingResource.AnguineTribute] = 0;
            else statuses.Remove(3671);
        }
        if (job == JobId.Summoner)
        {
            var state = new Jobs.SummonerStartingState
            {
                CarbuncleSummoned = resources.GetValueOrDefault(StartingResource.SmnCarbuncle, 1) != 0,
                Opening = (Jobs.SummonerOpening)resources.GetValueOrDefault(StartingResource.SmnOpening),
                TranceSeconds = resources.GetValueOrDefault(StartingResource.SmnTranceSeconds),
                RubyArcanum = resources.GetValueOrDefault(StartingResource.SmnRuby) != 0,
                TopazArcanum = resources.GetValueOrDefault(StartingResource.SmnTopaz) != 0,
                EmeraldArcanum = resources.GetValueOrDefault(StartingResource.SmnEmerald) != 0,
                Element = resources.GetValueOrDefault(StartingResource.SmnElement) is var element && element > 0
                    ? (Jobs.SummonerElement)(element - 1) : null,
                AttunementStacks = resources.GetValueOrDefault(StartingResource.SmnAttunement),
                AttunementSeconds = resources.GetValueOrDefault(StartingResource.SmnAttunementSeconds),
            }.Normalize(level);
            foreach (var id in statuses.Keys.Where(id => !state.AllowsStatus(id)).ToArray())
                statuses.Remove(id);
            summoner.ApplyStartingState(state, level, resources.GetValueOrDefault(StartingResource.SmnAetherflow));
        }
        JobActions.ApplyStartingGauges(resources, timers);
        if (rules.Combos.Any(rule => rule.Action == preset.ComboAction && rule.Level <= level) && preset.ComboTime > 0)
            PlayerCombo.Seed(preset.ComboAction, Math.Clamp(preset.ComboTime, 1, 30));
        if (resources.TryGetValue(StartingResource.Mp, out var mp)) player.SetMana((uint)mp);
        foreach (var (id, value) in statuses)
        {
            player.RemoveStatus(id);
            player.AddStatus(id, value.Remaining, id == 841 ? unchecked((ushort)-25) : value.Remaining > 0 && value.Stacks > 0 ? (ushort)value.Stacks : null);
        }
        if (job == JobId.Sage)
        {
            Jobs.SageStateHandler.SetEukrasia(statuses.ContainsKey(2606));
            var slot = resources.GetValueOrDefault(StartingResource.KardiaTarget);
            if (slot > 0)
            {
                var recipient = slot == 1 ? player : Plugin.Game?.World.Party.ActiveMembers().FirstOrDefault(member =>
                    member is AnoMech.Core.SimObjects.ISimPartyMember party && (int)party.Role == slot - 2) ?? player;
                Jobs.SageStateHandler.ApplyKardia(player, recipient);
            }
        }
        if (job == JobId.Dancer)
        {
            var slot = resources.GetValueOrDefault(StartingResource.DancerPartner);
            var partner = slot > 0 ? Plugin.Game?.World.Party.ActiveMembers().FirstOrDefault(member =>
                member != player && member is AnoMech.Core.SimObjects.ISimPartyMember party && (int)party.Role == slot - 1) : null;
            var dance = resources.GetValueOrDefault(StartingResource.DancerDance);
            dancer.ApplyStartingState(player, partner, dance * 2, resources.GetValueOrDefault(StartingResource.DancerProgress),
                resources.GetValueOrDefault(StartingResource.DancerDanceSeconds));
        }
        if (job == JobId.Astrologian) Jobs.AstrologianStateHandler.ApplyStartingState(resources);
        if (job == JobId.Scholar) scholar.ApplyStartingState(resources);
        if (job == JobId.Bard) bard.ApplyStartingState(resources);
        if (job == JobId.BlackMage) blackMage.ApplyStartingState(resources, timers);
        if (job == JobId.Viper) Jobs.ViperStateHandler.SeedReawakened(level, statuses.GetValueOrDefault((ushort)3670).Remaining);
        RecastTimes.SeedAfterReset(rules.Recasts.Where(rule => rule.Level <= level)
            .Select(rule =>
            {
                var value = rule.Normalize(preset.Recasts.GetValueOrDefault(rule.Action, new(rule.ChargesAt(level), 0)), level);
                return new RecastSeed(rule.Action, rule.ChargesAt(level), value.Available, rule.RechargeAt(level), value.SecondsToNext);
            }).ToArray());
    }

    private static void KeepOne(Dictionary<ushort, StartingStatus> statuses, params ushort[] priority)
    {
        var active = false;
        foreach (var id in priority)
        {
            if (active) statuses.Remove(id);
            else active = statuses.ContainsKey(id);
        }
    }
}
