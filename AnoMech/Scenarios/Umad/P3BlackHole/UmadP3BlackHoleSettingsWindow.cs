using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P3BlackHole;

// ImGui panel rendered in the main window's "Scenario config" pane when this scenario is
// active. Owns the StateOverrides instance and writes user choices into it.
public sealed class UmadP3BlackHoleSettingsWindow
{
    internal bool TraditionalChinese { get; set; }
    private string Ui(string original, string chinese) => TraditionalChinese ? chinese : original;

    public UmadP3BlackHoleStateOverrides Overrides { get; } = new();

    // Which seat the per-player rows are showing. UI state only; never broadcast.
    private PartyRole editingSeat = PartyRole.MainTank;

    // Solo, the player's own picks sit in this panel; a host assigns seats from the Multiplayer
    // window.
    public void Draw()
    {
        var solo = !PerRole.SeatsActive;
        if (ImGui.Button(Ui("Auto", "全部隨機")))
        {
            ResetBranches();
            if (solo) ResetMine();
        }
        DrawBranches();
#if !DEBUG
        if (!solo)
        {
            ImGui.TextDisabled(Ui("Per-player assignments: use the button below.", "按下方按鈕設定個人分配。"));
            return;
        }
#endif
        if (SettingsGrid.Begin("##umadp3blackhole"))
        {
            if (solo)
            {
                DrawLineNumber();
                DrawAccretion();
            }
#if DEBUG
            if (solo) DrawFirstSlapTarget();
#endif
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (ImGui.Button(Ui("Auto", "全部隨機"))) ResetPerPlayer();
        if (SettingsGrid.Begin("##umadp3blackholeplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##bhseat", editingSeat);
            DrawLineNumber();
            DrawAccretion();
#if DEBUG
            DrawFirstSlapTarget();
#endif
            SettingsGrid.ForcedRecapRow(Ui("Lines set:", "指定接線"), Overrides.LineNumber);
            SettingsGrid.ForcedRecapRow(Ui("Accretion set:", "指定吸積"), Overrides.Accretion);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    // Forces the seat into the slot carrying that line number (Auto = the fight's own roll).
    private void DrawLineNumber()
    {
        var v = Overrides.LineNumber.Effective(editingSeat);
        SettingsGrid.PlayerRow(Ui("line:", "接線順序"));
        if (ImGui.RadioButton(Ui("Auto##line", "隨機##line"),   v == null)) Overrides.LineNumber.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("First##line", "第一##line"),  v == 1))    Overrides.LineNumber.Set(editingSeat, 1);
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Second##line", "第二##line"), v == 2))    Overrides.LineNumber.Set(editingSeat, 2);
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Third##line", "第三##line"),  v == 3))    Overrides.LineNumber.Set(editingSeat, 3);
    }

    // Yes is dropped for tanks and third-in-line, which never carry Accretion in the fight.
    private void DrawAccretion()
    {
        var v = Overrides.Accretion.Effective(editingSeat);
        SettingsGrid.PlayerRow(Ui("Accretion:", "吸積"));
        if (ImGui.RadioButton(Ui("Auto##accretion", "隨機##accretion"), v == null))  Overrides.Accretion.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("Yes##accretion", "有##accretion"),  v == true))  Overrides.Accretion.Set(editingSeat, true);
        ImGui.SameLine();
        if (ImGui.RadioButton(Ui("No##accretion", "無##accretion"),   v == false)) Overrides.Accretion.Set(editingSeat, false);
    }

#if DEBUG
    private void DrawFirstSlap()
    {
        var v = Overrides.SlapAttacks[0];
        SettingsGrid.Row("1st Slap:");
        if (ImGui.RadioButton(Ui("Auto##firstslap", "隨機##firstslap"),  v == null))                     Overrides.SlapAttacks[0] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Left##firstslap",  v == ActionId.SlapHappy_Left))  Overrides.SlapAttacks[0] = ActionId.SlapHappy_Left;
        ImGui.SameLine();
        if (ImGui.RadioButton("Right##firstslap", v == ActionId.SlapHappy_Right)) Overrides.SlapAttacks[0] = ActionId.SlapHappy_Right;
    }

    private void DrawFirstSlapTarget()
    {
        var v = Overrides.FirstSlapAllOnMe.Effective(editingSeat);
        SettingsGrid.Row(PerRole.SeatsActive ? "1st Slap at:" : "1st Slap Target:");
        if (ImGui.RadioButton(Ui("Auto##firstslaptarget", "隨機##firstslaptarget"), v != true)) Overrides.FirstSlapAllOnMe.Set(editingSeat, null);
        ImGui.SameLine();
        if (ImGui.RadioButton($"{(PerRole.SeatsActive ? "This seat" : "Player")}##firstslaptarget", v == true))
            Overrides.FirstSlapAllOnMe.Set(editingSeat, true);
    }
#endif

    public void DrawThunderIIIPlan()
    {
        ImGui.TextWrapped("暴雷：每組 MT 第一下 → ST 第二下。無需減傷；連食兩下且沒有無敵才會失敗。");
    }
    public void DrawBlizzard()
    {
        ImGui.TextWrapped("暴冰前全員到場地正中央繞小圈，第一輪地火定位後向四個斜角散開，第二輪定位後回中分傷或踩塔。");
        DrawStackOrder();
        DrawDirection(Ui("Kefka", "卡夫卡"), Overrides.KefkaPositions[4], false, value => Overrides.KefkaPositions[4] = value);
    }

    private void DrawStackOrder()
    {
        var stack = Overrides.SupportsStackFirst switch { true => 1, false => 2, _ => 0 };
        if (ImGui.Combo("踩塔：先分傷組", ref stack, new[] { Ui("Auto", "隨機"), "坦補先分傷 → DPS", "DPS先分傷 → 坦補" }, 3))
        {
            Overrides.SupportsStackFirst = stack switch { 1 => true, 2 => false, _ => null };
            Overrides.StackTargets = null;
        }
    }

    private void DrawBranches()
    {
        if (TraditionalChinese) ImGui.TextWrapped("日服打法 Yoruha：按負面狀態分組，組內隨機分配攻擊 1–3／綁 1–3／止 1–2，自動標在頭上，模擬各自按巨集 的先後；沒有職業優先。第一條線反時針，其後順時針。");
        for (var i = 0; i < 3; i++)
        {
            var choice = Overrides.SlapAttacks[i] switch { ActionId.SlapHappy_Left => 1, ActionId.SlapHappy_Right => 2, _ => 0 };
            if (ImGui.Combo($"巴掌 {i + 1}", ref choice, new[] { Ui("Auto", "隨機"), "面向王：左手 → 右安地＋8人分傷", "面向王：右手 → 左安地＋職能分傷" }, 3))
                Overrides.SlapAttacks[i] = choice switch { 1 => ActionId.SlapHappy_Left, 2 => ActionId.SlapHappy_Right, _ => null };
        }
        var implosion = Overrides.ImplosionAttack switch { ActionId.LatitudinalImplosion => 1, ActionId.LongitudinalImplosion => 2, _ => 0 };
        if (ImGui.Combo(Ui("Implosion", "內爆"), ref implosion, new[] { Ui("Auto", "隨機"), "水平：左右先 → 前後", "垂直：前後先 → 左右" }, 3))
            Overrides.ImplosionAttack = implosion switch { 1 => ActionId.LatitudinalImplosion, 2 => ActionId.LongitudinalImplosion, _ => null };
        ImGui.TextWrapped("內爆每段只有一條軸的兩個對向扇形；約兩秒後換另一軸。前後／左右以卡歐斯當時面向為準。");
        DrawStackOrder();
        if (!ImGui.CollapsingHeader("王位置／黑洞配置／半場刀誘導對象")) return;
        for (var i = 0; i < 5; i++)
        {
            var index = i;
            DrawDirection($"卡夫卡 {i + 1}", Overrides.KefkaPositions[i], false, value => Overrides.KefkaPositions[index] = value);
        }
        for (var i = 0; i < 4; i++)
        {
            var index = i;
            DrawDirection($"黑洞 {i + 1}：缺口", Overrides.BlackHoleDirections[i], true, value => Overrides.BlackHoleDirections[index] = value);
        }
        var angle = (Overrides.MiniBlackHoleInitialAngle ?? -1) + 1;
        if (ImGui.Combo("小黑洞內圈", ref angle, new[] { Ui("Auto", "隨機"), "十字", "斜十字" }, 3))
            Overrides.MiniBlackHoleInitialAngle = angle == 0 ? null : angle - 1;
        var chirality = Overrides.MiniBlackHoleChirality switch { 1 => 1, -1 => 2, _ => 0 };
        if (ImGui.Combo("小黑洞中圈傾斜", ref chirality, new[] { Ui("Auto", "隨機"), "配置 A", "配置 B" }, 3))
            Overrides.MiniBlackHoleChirality = chirality switch { 1 => 1, 2 => -1, _ => null };
        string[] roles = [Ui("Auto", "隨機"), "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];
        for (var i = 0; i < 2; i++)
        {
            var role = (int?)(Overrides.EdictTargets[i] ?? Overrides.EdictTarget) + 1 ?? 0;
            if (ImGui.Combo($"半場刀 {i + 1}：誘導對象", ref role, roles, roles.Length))
            {
                Overrides.EdictTargets[i] = role == 0 ? null : (PartyRole)(role - 1);
                Overrides.EdictTarget = null;
            }
        }
    }

    private void DrawDirection(string label, Direction? direction, bool cardinal, Action<Direction?> set)
    {
        var count = cardinal ? 4 : 8;
        var selected = direction is { } d ? ((int)MathF.Round(d.RadiansFromNorth / (MathF.Tau / count)) + count) % count + 1 : 0;
        string[] labels = cardinal ? [Ui("Auto", "隨機"), Ui("N", "北"), Ui("E", "東"), Ui("S", "南"), Ui("W", "西")] : [Ui("Auto", "隨機"), Ui("N", "北"), Ui("NE", "東北"), Ui("E", "東"), Ui("SE", "東南"), Ui("S", "南"), Ui("SW", "西南"), Ui("W", "西"), Ui("NW", "西北")];
        if (ImGui.Combo(label, ref selected, labels, labels.Length))
            set(selected == 0 ? null : new Direction((selected - 1) * MathF.Tau / count));
    }

    private void ResetBranches()
    {
        Array.Clear(Overrides.SlapAttacks);
        Array.Clear(Overrides.KefkaPositions);
        Array.Clear(Overrides.BlackHoleDirections);
        Array.Clear(Overrides.EdictTargets);
        Overrides.ImplosionAttack = null;
        Overrides.MiniBlackHoleInitialAngle = null;
        Overrides.MiniBlackHoleChirality = null;
        Overrides.EdictTarget = null;
        Overrides.StackTargets = null;
        Overrides.SupportsStackFirst = null;
    }

    private void ResetPerPlayer()
    {
        Overrides.LineNumber.Clear();
        Overrides.Accretion.Clear();
        Overrides.FirstSlapAllOnMe.Clear();
    }

    // Solo's own picks only: a host's seat assignments are kept apart.
    private void ResetMine()
    {
        Overrides.LineNumber.Mine = null;
        Overrides.Accretion.Mine = null;
        Overrides.FirstSlapAllOnMe.Mine = null;
    }
}
