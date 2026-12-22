using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed unsafe class ScholarStateHandler : IUserActionHandler
{
    private const uint SummonEos = 17215, SummonSeraph = 16545, Consolation = 16546;
    private const uint Aetherpact = 7437, DissolveUnion = 7869, Dissipation = 3587;
    private const ushort Galvanize = 297, Catalyze = 1918, EmergencyTactics = 792, Recitation = 1896, FeyUnion = 1223;
    private const ushort Seraphism = 3884, SoilMitigation = 299, SoilRegen = 1944;
    private const float UnionInterval = 3f, SeraphDuration = 22f, DissipationDuration = 30f;
    private const uint SoilAreaObject = 1770;
    private const float SoilRadius = 15f, SoilDuration = 15f, SoilActivationDelay = 0.65f;
    private const float SoilInterval = 3f, SoilMitigationDuration = 5f;
    private const int FairyCost = 10, FairyMax = 100;
    private readonly ScholarPet pet = new();
    private bool initialized;
    private float seraph, dissipation, unionTick, soilTime, soilUntilPulse;
    private int fairy;
    private SimCharacter? unionTarget;
    private SimPlayer? owner;
    private Vector3 soil;
    private IDisposable? soilVisual;
    private bool soilAwaitingActivation;

    private static bool OwnsWorld => Plugin.Game?.Mode is SessionMode.Local or SessionMode.Host;
    private static bool IsScholar => PlayerJob.Current == JobId.Scholar;
    internal static bool RecitationApplies(uint action, bool seraphism)
        => action is 3583 or 7434 || (!seraphism && action is 185 or 186 or 37013);

    internal static bool UsesRecitation(SimPlayer player, uint action)
        => IsScholar && PlayerJob.Level >= 74 && player.HasStatus(Recitation) && RecitationApplies(action, player.HasStatus(Seraphism));
    internal static bool IsAetherflowSpender(uint action) => action is 167 or 188 or 189 or 3583 or 7434;

    public void OnScenarioStart()
    {
        OnSessionEnd();
        if (IsScholar && OwnsWorld && Plugin.Game?.Player is { Dead: false } player)
        {
            Initialize(player);
            var preset = Plugin.Config.CombatStartingPresets.GetValueOrDefault(JobId.Scholar)?.GetValueOrDefault(PlayerJob.Level)?.Active;
            if (preset?.Resources.GetValueOrDefault(StartingResource.FaerieSummoned, 1) != 0)
                pet.Spawn(Plugin.Game.World, player, seraph: false);
        }
    }

    internal void ApplyStartingState(IReadOnlyDictionary<StartingResource, int> resources)
    {
        if (!IsScholar || !OwnsWorld) return;
        fairy = resources.GetValueOrDefault(StartingResource.FaerieGauge);
        if (resources.GetValueOrDefault(StartingResource.FaerieSummoned, 1) == 0)
        {
            pet.Clear();
        }
        WriteGauge();
    }

    public void OnSessionEnd()
    {
        StopUnion();
        pet.Clear();
        ClearSoil();
        initialized = false;
        seraph = dissipation = 0f;
        fairy = 0;
        owner = null;
    }

    public void OnAction(ActionType type, uint action, ulong targetId)
    {
        if (!IsScholar || !OwnsWorld || type != ActionType.Action ||
            Plugin.Game is not { Player: { Dead: false } player } game) return;
        Initialize(player);
        var target = ActionTargets.LivingPartyTarget(player, targetId);
        var recited = UsesRecitation(player, action);

        if (IsAetherflowSpender(action) && PlayerJob.Level >= 70 && Plugin.Condition[ConditionFlag.InCombat])
        {
            using var edit = JobGaugeEdit.Begin();
            if (edit.Gauge != null)
                fairy = ResolveFairyGain(fairy, pet.IsAvailable && dissipation <= 0f, !recited && edit.Gauge->Scholar.Aetherflow > 0);
        }

        switch (action)
        {
            case SummonEos when dissipation <= 0f && seraph <= 0f:
                pet.Spawn(game.World, player, seraph: false);
                break;
            case SummonSeraph when pet.IsAvailable && dissipation <= 0f && seraph <= 0f:
                StopUnion();
                seraph = SeraphDuration;
                if (!pet.Spawn(game.World, player, seraph: true)) seraph = 0f;
                break;
            case Dissipation when pet.IsAvailable && seraph <= 0f && dissipation <= 0f:
                StopUnion();
                dissipation = DissipationDuration;
                pet.Clear();
                Refresh(player, 791, DissipationDuration);
                break;
            case Aetherpact when pet.IsAvailable && seraph <= 0f && dissipation <= 0f && fairy >= FairyCost && target != null &&
                Vector3.DistanceSquared(target.Position, pet.Position(player)) <= 30f * 30f:
                StopUnion();
                unionTarget = target;
                pet.SetUnion(target);
                pet.Command(7438, target);
                PulseUnion(player);
                break;
            case DissolveUnion:
                StopUnion();
                break;
            case 16537 when pet.IsAvailable && dissipation <= 0f:
                StopUnion();
                pet.Command(seraph > 0f ? 16550u : 803u);
                PartyStatusAt(player, seraph > 0f ? (ushort)1874 : (ushort)315, 21f);
                break;
            case 16538 when pet.IsAvailable && dissipation <= 0f:
                StopUnion();
                pet.Command(seraph > 0f ? 16551u : 805u);
                PartyStatusAt(player, seraph > 0f ? (ushort)1875 : (ushort)317, 20f);
                break;
            case 16543 when pet.IsAvailable && seraph <= 0f && dissipation <= 0f:
                StopUnion();
                pet.Command(16544);
                break;
            case Consolation when pet.IsAvailable && seraph > 0f:
                pet.Command(16547);
                foreach (var member in ActionTargets.FriendlyAt(pet.Position(player), 30f))
                    ApplyShield(member, player, 1917, 250f);
                break;
            case 185 or 37015 when target != null:
                if (!ConsumeEmergency(player))
                {
                    var potency = action == 37015 ? 648f : PlayerJob.Level >= 85 ? 540f : 375f;
                    if (recited) potency *= 1.5f;
                    ApplyShield(target, player, Galvanize, potency);
                    if (recited) ApplyShield(target, player, Catalyze, potency);
                }
                break;
            case 186 or 37013 or 37016:
                if (!ConsumeEmergency(player))
                {
                    var potency = action switch { 186 => PlayerJob.Level >= 85 ? 320f : 250f, 37013 => 360f, _ => 432f };
                    if (recited) potency *= 1.5f;
                    foreach (var member in ActionTargets.FriendlyAt(player.Position, 20f))
                        ApplyShield(member, player, Galvanize, potency);
                }
                break;
            case 3585 when target != null:
                DeployGalvanize(player.GameObjectId, target, ActionTargets.FriendlyWithin(target, 30f));
                break;
            case 3586 or 37037:
                Refresh(player, EmergencyTactics, 15f);
                break;
            case 188 when Natives.PlayerInput.ActionLocation is { } location:
                ClearSoil();
                soil = game.World.Coordinates.ToLocal(location);
                soilUntilPulse = SoilActivationDelay;
                soilTime = SoilActivationDelay + SoilDuration;
                soilAwaitingActivation = true;
                break;
            case 7434 when target != null:
                Refresh(target, 1220, 45f, source: player);
                break;
            case 25867 when target != null:
                Refresh(target, 2710, 10f, source: player);
                break;
            case 25868:
                foreach (var member in ActionTargets.FriendlyAt(player.Position, 30f))
                {
                    Refresh(member, 2711, 20f);
                    Refresh(member, 2712, 10f, 30, player);
                }
                break;
            case 37014:
                RecastTimes.Advance(3586, 15f);
                foreach (var member in ActionTargets.FriendlyAt(player.Position, 50f))
                    Refresh(member, 3885, 20f, source: player);
                break;

        }
        WriteGauge();
    }

    public void OnTick(float deltaSeconds)
    {
        if (!IsScholar || !OwnsWorld || Plugin.Game is not { Player: { Dead: false } player } game)
        {
            if (initialized) OnSessionEnd();
            return;
        }
        if (!initialized) return;
        var delta = game.Paused ? 0f : deltaSeconds * game.EventTimeScale;
        if (delta <= 0f) return;
        if ((seraph > 0f && (seraph = Math.Max(0f, seraph - delta)) == 0f) ||
            (dissipation > 0f && (dissipation = Math.Max(0f, dissipation - delta)) == 0f))
            pet.Spawn(game.World, player, seraph: false);

        if (unionTarget is { } member)
        {
            if (!pet.IsAvailable || !member.IsActive || member.Dead ||
                Vector3.DistanceSquared(member.Position, pet.Position(player)) > 30f * 30f)
                StopUnion();
            else if ((unionTick -= delta) <= 0f)
                PulseUnion(player);
        }
        TickSoil(game.World, player, delta);
        pet.Tick(player, unionTarget);
        WriteGauge();
    }

    private void TickSoil(SimWorld world, SimPlayer player, float delta)
    {
        if (soilTime <= 0f) return;
        soilTime -= delta;
        if (soilTime <= 0f)
        {
            ClearSoil();
            return;
        }
        soilUntilPulse -= delta;
        if (soilUntilPulse > 0f) return;

        if (soilAwaitingActivation)
        {
            soilAwaitingActivation = false;
            soilVisual = AreaObjects.Spawn(SoilAreaObject, player.EntityId, SoilRadius, world.Coordinates.ToGlobal(soil));
        }
        soilUntilPulse = SoilInterval + soilUntilPulse % SoilInterval;
        foreach (var recipient in ActionTargets.FriendlyAt(soil, SoilRadius))
            ApplySoilPulse(recipient, player.GameObjectId, Math.Min(soilTime, SoilDuration), PlayerJob.Level >= 78);
    }

    private void ClearSoil()
    {
        soilVisual?.Dispose();
        soilVisual = null;
        soilAwaitingActivation = false;
        soilTime = soilUntilPulse = 0f;
    }

    public uint? AdjustActionId(uint action) => !IsScholar || !OwnsWorld ? null : action switch
    {
        Aetherpact or DissolveUnion => unionTarget != null ? DissolveUnion : Aetherpact,
        SummonSeraph or Consolation => pet.IsAvailable && seraph > 0f ? Consolation : SummonSeraph,
        3586 or 37037 when Plugin.Game?.Player?.HasStatus(Seraphism) == true => 37037u,
        _ => null,
    };

    internal uint? AdjustStatus(ActionType type, uint action, bool checkRecast, uint native)
    {
        if (!IsScholar || !OwnsWorld || Plugin.Game?.Player is not { Dead: false }) return null;
        if (type == ActionType.PetAction && action is 2 or 3)
            return pet.IsAvailable ? native is 635 or 636 ? 0u : null : 579u;
        if (type != ActionType.Action) return null;
        action = AdjustActionId(action) ?? action;
        var ready = action switch
        {
            SummonEos => dissipation <= 0f && seraph <= 0f,
            SummonSeraph or 16543 => pet.IsAvailable && dissipation <= 0f && seraph <= 0f,
            Dissipation => pet.IsAvailable && dissipation <= 0f && seraph <= 0f && Plugin.Game?.Player?.HasStatus(Seraphism) != true && Plugin.Condition[ConditionFlag.InCombat],
            16537 or 16538 => pet.IsAvailable && dissipation <= 0f,
            Aetherpact => pet.IsAvailable && dissipation <= 0f && seraph <= 0f && fairy >= FairyCost,
            Consolation => pet.IsAvailable && seraph > 0f,
            DissolveUnion => unionTarget != null,
            37014 => dissipation <= 0f,
            _ => (bool?)null,
        };
        if (ready == false) return 579u;
        if (ready != true || action is SummonEos or 37014 || native is not (572 or 579 or 635 or 636) ||
            Natives.Data.Action(action) is not { ClassJobLevel: > 0 } row || row.ClassJobLevel > PlayerJob.Level)
            return null;
        var manager = ActionManager.Instance();
        if (manager == null) return null;
        if (!checkRecast) return 0u;
        var charged = action == Consolation ? manager->GetCurrentCharges(action) > 0 : !manager->IsRecastTimerActive(type, action);
        return charged ? 0u : null;
    }


    internal bool HandlePetOrder(uint action, Vector3? position)
    {
        if (!IsScholar || !OwnsWorld || !pet.IsAvailable || Plugin.Game is not { Player: { Dead: false } } game) return false;
        if (action == 3 && position is { } location)
            pet.Place(game.World.Coordinates.ToLocal(location));
        else if (action == 2)
            pet.Heel();
        else
            return false;
        return true;
    }

    private void Initialize(SimPlayer player)
    {
        if (initialized) return;
        initialized = true;
        owner = player;
        WriteGauge();
    }

    private void PulseUnion(SimPlayer player)
    {
        if (unionTarget == null || fairy < FairyCost)
        {
            StopUnion();
            return;
        }
        fairy -= FairyCost;
        if (fairy == 0) StopUnion();
        else
        {
            Refresh(unionTarget, FeyUnion, 0f, source: player);
            unionTick = UnionInterval;
        }
    }

    private void StopUnion()
    {
        if (unionTarget != null)
        {
            if (owner != null) unionTarget.RemoveStatus(FeyUnion, sourceObject: owner.GameObjectId);
            pet.SetUnion(null);
        }
        unionTarget = null;
        unionTick = 0f;
    }

    private void PartyStatusAt(SimPlayer player, ushort status, float seconds, float radius = 30f)
    {
        foreach (var member in ActionTargets.FriendlyAt(pet.Position(player), radius))
            Refresh(member, status, seconds, source: player);
    }

    private static bool ConsumeEmergency(SimPlayer player)
    {
        if (!player.HasStatus(EmergencyTactics)) return false;
        player.RemoveStatus(EmergencyTactics);
        return true;
    }

    internal static void DeployGalvanize(FFXIVClientStructs.FFXIV.Client.Game.Object.GameObjectId sourceId,
        SimCharacter origin, IEnumerable<SimCharacter> recipients)
    {
        var source = origin.FindStatus(Galvanize, sourceId);
        if (source is not { RemainingTime: > 0f }) return;
        foreach (var member in recipients)
            if (member != origin && !member.Dead)
            {
                HealerShield.Apply(member, sourceId, Galvanize, source.StatusParam, source.RemainingTime);
            }
    }

    internal static void ApplySoilPulse(SimCharacter target,
        FFXIVClientStructs.FFXIV.Client.Game.Object.GameObjectId sourceId, float remaining, bool enhanced)
    {
        if (target.FindStatus(SoilMitigation, sourceId) is not { RemainingTime: > 2f })
            target.AddStatus(SoilMitigation, SoilMitigationDuration, sourceObject: sourceId);
        if (enhanced && target.FindStatus(SoilRegen, sourceId) == null)
            target.AddStatus(SoilRegen, remaining, sourceObject: sourceId);
    }

    private static void ApplyShield(SimCharacter target, SimPlayer player, ushort status, float potency)
        => HealerShield.Apply(target, player.GameObjectId, status, (ushort)MathF.Round(potency));

    private static SimStatus Refresh(SimCharacter target, ushort status, float duration, int param = 0, SimPlayer? source = null)
    {
        var id = source?.GameObjectId ?? default;
        target.RemoveStatus(status, sourceObject: id);
        return target.AddStatus(status, duration, (ushort)param, id);
    }

    internal static int ResolveFairyGain(int current, bool hasFairy, bool spentFlow)
        => hasFairy && spentFlow ? Math.Min(FairyMax, current + FairyCost) : current;

    private unsafe void WriteGauge()
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        edit.Gauge->Scholar.FairyGauge = (byte)fairy;
        // The client counts the displayed timer down. Restart it only if drift is visible.
        var remaining = (short)MathF.Ceiling(seraph * 1000f);
        if (remaining == 0 || Math.Abs(edit.Gauge->Scholar.SeraphTimer - remaining) > 80)
            edit.Gauge->Scholar.SeraphTimer = remaining;
    }
}
