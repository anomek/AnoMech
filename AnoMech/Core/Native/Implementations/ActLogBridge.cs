using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Plugin.Ipc;
using Lumina.Excel.Sheets;

namespace AnoMech.Core.Native.Implementations;

// Writes the sim's packets into IINACT's network log as FFXIV_ACT_Plugin lines, so log readers (cactbot)
// see the fight: the packets go straight to the game's per-opcode handlers, past IINACT's packet hook.
// Needs IINACT's "IINACT.WriteLogLine" IPC; without it every call is a no-op. IINACT adds the type,
// timestamp and hash, so each line here is the fields after the timestamp.
internal static class ActLogBridge
{
    private const uint NoTarget = 0xE0000000;
    private const int StartsCasting = 20;
    private const int Ability = 21;
    private const int AoeAbility = 22;
    private const int GainsEffect = 26;
    private const int HeadMarker = 27;
    private const int LosesEffect = 30;
    private const int Tether = 35;
    private const int DirectorControl = 33;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static ICallGateSubscriber<int, string, bool>? writer;
    private static bool unavailable;
    private static DateTime retryAfter = DateTime.MinValue;

    // Last status list seen per entity: (status id, source) -> remaining time.
    private static readonly Dictionary<uint, Dictionary<(ushort, uint), float>> statuses = new();

    private static void Write(int type, string line)
    {
        if (unavailable && DateTime.UtcNow < retryAfter) return;
        try
        {
            writer ??= Plugin.PluginInterface.GetIpcSubscriber<int, string, bool>("IINACT.WriteLogLine");
            writer.InvokeFunc(type, line);
            unavailable = false;
        }
        catch (Exception)
        {
            // IINACT missing, too old, or not loaded yet: try again in a few seconds.
            unavailable = true;
            retryAfter = DateTime.UtcNow.AddSeconds(5);
        }
    }

    // The director's wipe line (ActorControl 4000000F). Cactbot only resets its per-pull data on entering
    // combat, and a wipe line seen in combat only ends it; the sim restarts without leaving combat, so the
    // second line is what resets it.
    public static void NewPull()
    {
        statuses.Clear();
        Write(DirectorControl, "80030000|4000000F|00|00|00|00");
        Write(DirectorControl, "80030000|4000000F|00|00|00|00");
    }

    // ── Lookups ─────────────────────────────────────────────────────────────

    private static string Clean(string s) => s.Replace('|', '❘').Replace('\r', ' ').Replace('\n', ' ');

    private static string ActorName(uint entityId)
    {
        if (entityId == 0 || entityId == NoTarget) return "";
        var obj = Plugin.ObjectTable.SearchByEntityId(entityId);
        return obj == null ? "" : Clean(obj.Name.TextValue);
    }

    private static (Vector3 Pos, float Heading, uint Hp, uint MaxHp, uint Mp, uint MaxMp) ActorState(uint entityId)
    {
        if (entityId == 0 || entityId == NoTarget) return default;
        var obj = Plugin.ObjectTable.SearchByEntityId(entityId);
        if (obj == null) return default;
        if (obj is Dalamud.Game.ClientState.Objects.Types.ICharacter c)
            return (obj.Position, obj.Rotation, c.CurrentHp, c.MaxHp, c.CurrentMp, c.MaxMp);
        return (obj.Position, obj.Rotation, 0, 0, 0, 0);
    }

    private static string ActionName(uint id)
        => Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(id, out var row)
            ? Clean(row.Name.ExtractText()) : "";

    private static string StatusName(uint id)
        => Plugin.DataManager.GetExcelSheet<Status>().TryGetRow(id, out var row)
            ? Clean(row.Name.ExtractText()) : "";

    // ACT's x/y are the ground plane (game X/Z), z is height.
    private static string Pos(Vector3 p, float heading)
        => string.Format(Inv, "{0:0.00}|{1:0.00}|{2:0.00}|{3:0.00}", p.X, p.Z, p.Y, heading);

    // ── Lines ───────────────────────────────────────────────────────────────

    public static void Cast(uint sourceId, ActorCastData cast)
    {
        var targetId = cast.Target?.ObjectId ?? NoTarget;
        if (targetId == 0) targetId = NoTarget;
        var src = ActorState(sourceId);
        Write(StartsCasting, string.Format(Inv, "{0:X8}|{1}|{2:X}|{3}|{4:X8}|{5}|{6:0.000}|{7}",
            sourceId, ActorName(sourceId), cast.ActionId, ActionName(cast.ActionId),
            targetId, ActorName(targetId), cast.CastTime, Pos(cast.Position, cast.Rotation == 0 ? src.Heading : cast.Rotation)));
    }

    public static void Effect(uint sourceId, ActionEffectData effect, uint sequence)
    {
        var targets = effect.Targets;
        var name = ActionName(effect.ActionId);
        var src = ActorState(sourceId);
        var srcState = string.Format(Inv, "{0}|{1}|{2}|{3}|||{4}", src.Hp, src.MaxHp, src.Mp, src.MaxMp, Pos(src.Pos, src.Heading));
        var count = targets?.Count ?? 0;
        if (count == 0)
        {
            WriteAbility(Ability, sourceId, effect.ActionId, name, NoTarget, srcState, sequence, 0, 0);
            return;
        }
        for (var i = 0; i < count; i++)
            WriteAbility(count > 1 ? AoeAbility : Ability, sourceId, effect.ActionId, name,
                targets![i].Id.ObjectId, srcState, sequence, i, count);
    }

    private static void WriteAbility(int type, uint sourceId, uint actionId, string name, uint targetId,
                                     string srcState, uint sequence, int index, int count)
    {
        var tgt = ActorState(targetId);
        var tgtState = targetId == NoTarget
            ? "|||||||||"
            : string.Format(Inv, "{0}|{1}|{2}|{3}|||{4}", tgt.Hp, tgt.MaxHp, tgt.Mp, tgt.MaxMp, Pos(tgt.Pos, tgt.Heading));
        // 8 flag/value pairs: no damage numbers, consumers only key on ids, names and positions.
        const string effects = "0|0|0|0|0|0|0|0|0|0|0|0|0|0|0|0";
        Write(type, string.Format(Inv, "{0:X8}|{1}|{2:X}|{3}|{4:X8}|{5}|{6}|{7}|{8}|{9:X8}|{10}|{11}",
            sourceId, ActorName(sourceId), actionId, name, targetId, ActorName(targetId),
            effects, tgtState, srcState, sequence, index, count));
    }

    public static void StatusList(uint entityId, IReadOnlyList<StatusSlot> list)
    {
        var now = new Dictionary<(ushort, uint), float>();
        foreach (var s in list)
            if (s.StatusId != 0) now[(s.StatusId, s.SourceEntityId)] = s.RemainingTime;
        statuses.TryGetValue(entityId, out var before);
        before ??= new Dictionary<(ushort, uint), float>();
        var target = ActorState(entityId);

        foreach (var s in list)
        {
            if (s.StatusId == 0) continue;
            var key = (s.StatusId, s.SourceEntityId);
            // New, or reapplied (the timer jumped up).
            if (before.TryGetValue(key, out var old) && s.RemainingTime <= old + 0.5f) continue;
            var source = ActorState(s.SourceEntityId);
            Write(GainsEffect, string.Format(Inv, "{0:X}|{1}|{2:0.00}|{3:X8}|{4}|{5:X8}|{6}|{7:X2}|{8}|{9}",
                s.StatusId, StatusName(s.StatusId), s.RemainingTime, s.SourceEntityId, ActorName(s.SourceEntityId),
                entityId, ActorName(entityId), s.Param & 0xFF, target.MaxHp, source.MaxHp));
        }
        foreach (var (key, _) in before)
        {
            if (now.ContainsKey(key)) continue;
            Write(LosesEffect, string.Format(Inv, "{0:X}|{1}|0.00|{2:X8}|{3}|{4:X8}|{5}|00",
                key.Item1, StatusName(key.Item1), key.Item2, ActorName(key.Item2), entityId, ActorName(entityId)));
        }
        statuses[entityId] = now;
    }

    // ActorControl categories that have a log line of their own.
    public static void ActorControl(uint entityId, uint category, uint arg1, uint arg2, uint arg3)
    {
        switch (category)
        {
            case 0x22: // head marker: arg1 = lockon id
                Write(HeadMarker, string.Format(Inv, "{0:X8}|{1}|0000|0000|{2:X4}|0000|0000|0000",
                    entityId, ActorName(entityId), arg1));
                break;
            case 0x23: // tether: arg2 = tether id, arg3 = target
                Write(Tether, string.Format(Inv, "{0:X8}|{1}|{2:X8}|{3}|0000|0000|{4:X4}|{2:X8}|000F|0000",
                    entityId, ActorName(entityId), arg3, ActorName(arg3), arg2));
                break;
        }
    }
}
