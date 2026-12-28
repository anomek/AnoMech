using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed unsafe class AstrologianStateHandler : IUserActionHandler
{
    private const uint AstralDraw = 37017, UmbralDraw = 37018, EarthlyStar = 7439, StellarDetonation = 8324;
    private const uint Horoscope = 16557, ReleaseHoroscope = 16558, Macrocosmos = 25874, Microcosmos = 25875;
    private const ushort EarthlyDominance = 1224, GiantDominance = 1248, HoroscopeStatus = 1890, HoroscopeHelios = 1891;
    private const ushort MacrocosmosStatus = 2718, NeutralSect = 1892, NeutralBarrier = 1921;
    private const ushort Intersection = 1889, Spire = 3892;
    private const int MacrocosmosParam = 252, HoroscopePotency = 200, HoroscopeHeliosPotency = 400;
    private const float StarMaturation = 10f, StarLifetime = 20f;
    internal const uint CollectiveUnconscious = 3613, CollectiveAreaObject = 379;
    internal const ushort CollectiveMitigation = 849;
    private const ushort CollectiveChannel = 848, CollectiveLoopTimeline = 3898, WheelOfFortune = 956;
    private const float CollectiveDuration = 18f, CollectiveMitigationDuration = 10f;
    private const float CollectivePulseInterval = 3f, CollectiveRegenDuration = 15f;
    internal const float CollectiveRingRadius = 8f;
    private const float CollectiveFlashVisualSeconds = 0.25f;
    private const uint StarBase = 7245, StarName = 6565;
    private SimEnemy? star;
    private SimPlayer? owner;
    private float starElapsed, despawnStarIn, collectivePulse;
    private ActionChannel? collective;
    private IDisposable? collectiveVisual;
    private float collectiveVisualMinimum;
    private bool starPlaced, starDetonationPending;

    internal static bool OwnsWorld => Plugin.Game?.Mode is (SessionMode.Local or SessionMode.Host) && PlayerJob.Current == JobId.Astrologian;

    internal static bool HandlesActionReply(uint action)
        => action is (Horoscope or ReleaseHoroscope or Macrocosmos or Microcosmos or StellarDetonation) && OwnsWorld;

    internal static bool HandlesWorldStatus(uint action) => action is (Macrocosmos or EarthlyStar) && OwnsWorld;

    public void OnScenarioStart() => OnSessionEnd();

    public void OnSessionEnd()
    {
        if (owner is { } player)
        {
            ClearStar(player);
            ClearPartyStatus(player, HoroscopeStatus, HoroscopeHelios);
            ClearPartyStatus(player, MacrocosmosStatus);
            StopCollective(player);
        }
        ClearCollectiveVisual();
        owner = null;
    }

    public void OnAction(ActionType type, uint actionId, ulong targetId)
    {
        if (PlayerJob.Current != JobId.Astrologian) return;
        if (OwnsWorld && Plugin.Game is { Player: { Dead: false } player } game)
        {
            owner = player;
            if (collective.HasValue && (type != ActionType.Action || actionId != CollectiveUnconscious))
                StopCollective(player);
            if (type == ActionType.Action)
                ResolveWorldAction(game, player, actionId, targetId);
        }
        if (type != ActionType.Action) return;

        using var edit = JobGaugeEdit.Begin();
        var jgm = edit.Gauge;
        if (jgm == null) return;
        ref var g = ref jgm->Astrologian;

        switch (actionId)
        {
            case AstralDraw:
                g.Cards = DrawCards(astral: true, includeArcana: PlayerJob.Level >= 70);
                g.CurrentDraw = AstrologianDraw.Umbral;
                break;
            case UmbralDraw:
                g.Cards = DrawCards(astral: false, includeArcana: PlayerJob.Level >= 70);
                g.CurrentDraw = AstrologianDraw.Astral;
                break;

            // Play I — slot 0. Base id + swapped The Balance / The Spear.
            case 37019 or 37023 or 37026: g.Cards = ClearSlot(g.Cards, 0); break;
            // Play II — slot 1. Base id + swapped The Arrow / The Bole.
            case 37020 or 37024 or 37027: g.Cards = ClearSlot(g.Cards, 1); break;
            // Play III — slot 2. Base id + swapped The Spire / The Ewer.
            case 37021 or 37025 or 37028: g.Cards = ClearSlot(g.Cards, 2); break;
            // Minor Arcana — arcana slot. Base id + swapped Lord / Lady of Crowns.
            case 37022 or 7444 or 7445: g.Cards = ClearSlot(g.Cards, 3); break;
        }
    }

    public void OnCastStart(ActionType type, uint actionId)
    {
        if (collective.HasValue && owner is { } player) StopCollective(player);
    }

    private void ResolveWorldAction(Game.Game game, SimPlayer player, uint actionId, ulong targetId)
    {
        var action = actionId;
        var target = targetId == (ulong)player.GameObjectId
            ? player : ActionTargets.LivingPartyTarget(player, targetId);

        switch (action)
        {
            case EarthlyStar:
                ClearStar(player);
                if (Natives.PlayerInput.ActionLocation is not { } point) break;
                starPlaced = true;
                star = game.World.SpawnEnemy(new EnemySpawnConfig(StarBase, StarName, (byte)PlayerJob.Level,
                    EnemyList: EnemyListMode.Never, DisplayFlags: 0x40008,
                    Placement: new(game.World.Coordinates.ToLocal(point), player.Rotation),
                    Engaged: false, IsHostile: false, PetOwnerId: player.EntityId, PetId: 11));
                if (star == null || star.PacketSpawnFailed) { ClearStar(player); break; }
                Refresh(player, player, EarthlyDominance, StarMaturation);
                break;
            case StellarDetonation:
                Reply(player, action, [new(player.GameObjectId, [ActionEffectEntry.PetCommand()])]);
                DetonateStar(player);
                break;
            case Horoscope:
                var horoscopeTargets = FriendlyAround(player, 30f);
                foreach (var member in horoscopeTargets)
                {
                    Remove(player, member, HoroscopeHelios);
                    Refresh(player, member, HoroscopeStatus, 10f, HoroscopePotency);
                }
                Reply(player, action, horoscopeTargets.Select(member => new ActionEffectTarget(member.GameObjectId,
                    [ActionEffectEntry.StatusGain(HoroscopeStatus, amplitude: HoroscopePotency)])).ToArray(), horoscopeTargets);
                break;
            case ReleaseHoroscope:
                Release(player, action, 30f, HoroscopeStatus, HoroscopeHelios);
                break;
            case Macrocosmos:
                var macroTargets = FriendlyAround(player, 20f);
                foreach (var member in macroTargets)
                    Refresh(player, member, MacrocosmosStatus, 15f, MacrocosmosParam);
                var macroEnemies = ActionTargets.Hostile(action, targetId, player, false);
                Reply(player, action, macroTargets.Select(member => new ActionEffectTarget(member.GameObjectId,
                    [new ActionEffectEntry(0x0E, 0, 127, MacrocosmosParam, 0, 0, MacrocosmosStatus)]))
                    .Concat(macroEnemies
                        .Select(enemy => new ActionEffectTarget(enemy.GameObjectId, [ActionEffectEntry.Damage(0, 5, 0)])))
                    .ToArray(), macroTargets.Concat(macroEnemies).ToArray());
                break;
            case Microcosmos:
                Release(player, action, 20f, MacrocosmosStatus);
                break;
            case 3595 when target != null:
                if (player.HasStatus(NeutralSect)) RefreshBarrier(player, target, NeutralBarrier, PlayerJob.Level >= 85 ? 750f : 600f);
                break;
            case 3600 or 3601 or 37030:
                foreach (var member in FriendlyAround(player, 20f))
                {
                    if (Find(player, member, HoroscopeStatus) != null)
                    {
                        Remove(player, member, HoroscopeStatus);
                        Refresh(player, member, HoroscopeHelios, 30f, HoroscopeHeliosPotency);
                    }
                    if (action != 3600 && player.HasStatus(NeutralSect))
                        RefreshBarrier(player, member, NeutralBarrier, PlayerJob.Level >= 85 ? 375f : 300f);
                }
                break;
            case CollectiveUnconscious:
                ClearCollectiveVisual();
                collective = ActionChannel.From(player);
                collectiveVisual = AreaObjects.Spawn(CollectiveAreaObject, player.EntityId, CollectiveRingRadius,
                    game.World.Coordinates.ToGlobal(player.Position));
                collectiveVisualMinimum = CollectiveFlashVisualSeconds;

                player.RemoveStatus(CollectiveChannel);
                player.AddStatus(CollectiveChannel, CollectiveDuration, CollectiveLoopTimeline).ShownAsFrom(player);
                PartyStatus(player, CollectiveMitigation, CollectiveMitigationDuration);
                PulseCollective(player);
                break;
        }
    }

    public void OnTick(float deltaSeconds)
    {
        if (!OwnsWorld || Plugin.Game is not { Player: { Dead: false } player } game)
        {
            if (owner != null) OnSessionEnd();
            return;
        }
        var delta = game.Paused ? 0f : deltaSeconds * game.EventTimeScale;
        collectiveVisualMinimum = Math.Max(0f, collectiveVisualMinimum - deltaSeconds);
        if (collective is { } channel)
        {
            if (channel.IsInterrupted(player) || !player.HasStatus(CollectiveChannel))
                StopCollective(player);
            else if (delta > 0f && (collectivePulse -= delta) <= 0f)
                PulseCollective(player);
        }
        if (!collective.HasValue && collectiveVisualMinimum <= 0f && collectiveVisual != null)
            ClearCollectiveVisual();
        if (delta <= 0f) return;
        if (starPlaced)
        {
            var wasMature = starElapsed >= StarMaturation;
            starElapsed += delta;
            if (starElapsed >= StarLifetime) DetonateStar(player);
            else if (!wasMature && starElapsed >= StarMaturation)
            {
                Remove(player, player, EarthlyDominance);
                Refresh(player, player, GiantDominance, StarLifetime - starElapsed);
                // Retail sends this transition to the star actor as it matures.
                star?.ActorControl.Send(0x1F, 0, 0, 0, 2);
            }
        }
        if (starDetonationPending)
            PlayStarDetonation(player);
        else if (despawnStarIn > 0f && (despawnStarIn -= delta) <= 0f)
            ClearStar(player);
    }

    public uint? AdjustActionId(uint action) => !OwnsWorld ? null : action switch
    {
        EarthlyStar or StellarDetonation => starPlaced && star is { IsActive: true, PacketSpawnFailed: false } ? StellarDetonation : EarthlyStar,
        Horoscope or ReleaseHoroscope when Plugin.Game?.Player is { } player =>
            player.HasStatus(HoroscopeStatus) || player.HasStatus(HoroscopeHelios) ? ReleaseHoroscope : Horoscope,
        _ => Plugin.Game?.Player is { } player ? AdjustMacrocosmosButton(action, player) : null,
    };

    internal static uint? AdjustMacrocosmosButton(uint action, SimCharacter player)
        => action == Macrocosmos ? (player.HasStatus(MacrocosmosStatus) ? Microcosmos : Macrocosmos) : null;


    public uint? AdjustStatefulActionStatus(ActionType type, uint action, bool checkRecast, uint native)
    {
        if (!OwnsWorld || type != ActionType.Action || Plugin.Game?.Player is not { Dead: false } player ||
            native is not (572 or 579 or 635 or 636)) return null;
        var adjusted = AdjustActionId(action) ?? action;
        if (!(adjusted switch
            {
                StellarDetonation => starPlaced && star is { IsActive: true, PacketSpawnFailed: false },
                ReleaseHoroscope => player.HasStatus(HoroscopeStatus) || player.HasStatus(HoroscopeHelios),
                Microcosmos => player.HasStatus(MacrocosmosStatus),
                _ => false,
            })) return null;
        var manager = ActionManager.Instance();
        return manager != null && (!checkRecast || !manager->IsRecastTimerActive(type, adjusted)) ? 0u : null;
    }

    private void DetonateStar(SimPlayer player)
    {
        if (!starPlaced) return;
        starPlaced = false;
        Remove(player, player, EarthlyDominance);
        Remove(player, player, GiantDominance);
        starDetonationPending = true;
    }

    private void PlayStarDetonation(SimPlayer player)
    {
        if (star is { PacketSpawnPending: true }) return;
        if (star is not { IsActive: true, PacketSpawnFailed: false })
        {
            ClearStar(player);
            return;
        }

        var action = StarEffect(starElapsed);
        var center = star.Position;
        var party = ActionTargets.FriendlyAt(center, 20f).ToList();
        if (!party.Contains(player) && new Placement(center, 0f).DistanceSq(player) <= 20f * 20f)
            party.Add(player);
        var enemies = ActionTargets.Hostile(action, 0, star, false);
        var recipients = enemies.Cast<SimCharacter>().Concat(party).ToArray();
        var targets = enemies.Select(enemy => new ActionEffectTarget(enemy.GameObjectId,
                [ActionEffectEntry.Damage(0, 5, 0), ActionEffectEntry.ActionMarker(action)]))
            .Concat(party.Select(member => new ActionEffectTarget(member.GameObjectId, [ActionEffectEntry.Heal(0)])))
            .ToArray();
        if (targets.Length == 0) targets = [new(star.GameObjectId, [ActionEffectEntry.ActionMarker(action)])];
        var sequence = star.Casting.NativeActionEffect(action, 0.6f, (ushort)action, 0, ActionType.Action, 0,
            position: center, animationTargetId: star.GameObjectId, targets: targets);
        ConfirmEffects(sequence, recipients);
        starDetonationPending = false;
        despawnStarIn = 1f;
    }

    private void ClearStar(SimPlayer player)
    {
        Remove(player, player, EarthlyDominance);
        Remove(player, player, GiantDominance);
        star?.Despawn();
        star = null;
        starPlaced = starDetonationPending = false;
        starElapsed = despawnStarIn = 0f;
    }

    private void PulseCollective(SimPlayer player)
    {
        foreach (var member in FriendlyAround(player, CollectiveRingRadius))
            RefreshCollectiveRegen(player, member);
        collectivePulse = CollectivePulseInterval;
    }

    internal static void RefreshCollectiveRegen(SimPlayer player, SimCharacter member)
    {
        member.AddStatus(WheelOfFortune, CollectiveRegenDuration, sourceObject: member == player ? default : player.GameObjectId).ShownAsFrom(player);
    }

    private void StopCollective(SimPlayer player)
    {
        if (!collective.HasValue) return;
        collective = null;
        collectivePulse = 0f;
        player.RemoveStatus(CollectiveChannel);
        // A quick flash still needs time to render; the channel and its pulses end immediately.
        if (collectiveVisualMinimum <= 0f) ClearCollectiveVisual();
    }

    private void ClearCollectiveVisual()
    {
        collectiveVisual?.Dispose();
        collectiveVisual = null;
        collectiveVisualMinimum = 0f;
    }

    internal static ActionEffectData CollectiveEffect(GameObjectId self, Vector3 position, float rotation, ushort sequence)
    {
        var mitigation = ActionEffectEntry.StatusGain(CollectiveMitigation, amplitude: -10);
        var channel = new ActionEffectEntry(0x0F, 0, 0, (byte)(CollectiveLoopTimeline & 0xFF), 0, 0x80, CollectiveChannel);
        return new(CollectiveUnconscious, ActionType.Action, 0.6f, (ushort)CollectiveUnconscious, 0, 0,
            rotation, position, AnimationTarget: self, Targets: [new(self, [mitigation, channel])],
            SourceSequence: sequence);
    }


    private static void PartyStatus(SimPlayer player, ushort status, float duration, float range = 30f)
    {
        foreach (var member in FriendlyAround(player, range))
            Refresh(player, member, status, duration);
    }

    private static SimCharacter[] FriendlyAround(SimPlayer player, float range)
        => ActionTargets.FriendlyAt(player.Position, range).Prepend(player).Distinct().ToArray();

    internal void OnStatusExpired(SimCharacter target, SimStatus expired)
    {
        var status = expired.StatusId;
        if (!OwnsWorld || owner is not { } player || target.Dead || expired.SourceObject != (target == player ? default : player.GameObjectId) ||
            status is not (HoroscopeStatus or HoroscopeHelios or MacrocosmosStatus)) return;

        // Retail reports the timed release as a status heal, even if the owner is mid-cast.
        target.ActorControl.Send(0x604, status, 0, player.EntityId, status == MacrocosmosStatus ? 0u : 1u);
    }

    private static void Release(SimPlayer player, uint action, float range, ushort status, ushort upgraded = 0)
    {
        var recipients = FriendlyAround(player, range).Where(member => Find(player, member, status) != null ||
            upgraded != 0 && Find(player, member, upgraded) != null).ToArray();
        foreach (var member in recipients)
        {
            Remove(player, member, status);
            if (upgraded != 0) Remove(player, member, upgraded);
        }
        Reply(player, action, recipients.Select(member =>
            new ActionEffectTarget(member.GameObjectId, [ActionEffectEntry.Heal(0)])).ToArray(), recipients);
    }

    private static void Reply(SimPlayer player, uint action, ActionEffectTarget[] targets,
        SimCharacter[]? recipients = null)
    {
        var chara = player.Proxy;
        var manager = ActionManager.Instance();
        if (manager == null || chara == null) return;
        var sequence = chara.ReceiveActionEffect(new ActionEffectData(action, ActionType.Action, 0.6f, (ushort)action,
            0, 0, chara.Rotation, chara.Position, AnimationTarget: chara.GameObjectId,
            Targets: targets.Length > 0 ? targets : [new(chara.GameObjectId)], SourceSequence: manager->LastUsedActionSequence));
        if (recipients != null) ConfirmEffects(sequence, recipients);
    }

    private static void ConfirmEffects(uint sequence, SimCharacter[] recipients)
    {
        if (sequence == 0) return;
        for (byte i = 0; i < Math.Min(recipients.Length, 32); i++)
            if (recipients[i].Proxy is { } chara) chara.ReceiveEffectResult(sequence, i, chara.Health);
    }

    private static void ClearPartyStatus(SimPlayer player, ushort status, ushort other = 0)
    {
        Remove(player, player, status);
        if (other != 0) Remove(player, player, other);
        if (Plugin.Game is not { } game) return;
        foreach (var member in game.World.Party.AllMembers())
        {
            if (member == player) continue;
            Remove(player, member, status);
            if (other != 0) Remove(player, member, other);
        }
    }

    private static SimStatus? Find(SimPlayer player, SimCharacter member, ushort status) =>
        member.FindStatus(status, member == player ? default : player.GameObjectId);

    private static void Remove(SimPlayer player, SimCharacter member, ushort status) =>
        member.RemoveStatus(status, sourceObject: member == player ? default : player.GameObjectId);

    private static void RefreshBarrier(SimPlayer player, SimCharacter member, ushort status, float potency)
        => HealerShield.Apply(member, member == player ? default : player.GameObjectId, status, (ushort)MathF.Round(potency));

    private static SimStatus Refresh(SimPlayer player, SimCharacter member, ushort status, float duration, int param = 0)
    {
        Remove(player, member, status);
        return member.AddStatus(status, duration, (ushort)param, member == player ? default : player.GameObjectId).ShownAsFrom(player);
    }

    internal static void ApplyStartingState(IReadOnlyDictionary<StartingResource, int> resources)
    {
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        var astralNext = resources.GetValueOrDefault(StartingResource.AstNextDraw) == 0;
        var mask = resources.GetValueOrDefault(StartingResource.AstCardMask);
        ref var gauge = ref edit.Gauge->Astrologian;
        gauge.CurrentDraw = astralNext ? AstrologianDraw.Astral : AstrologianDraw.Umbral;
        gauge.Cards = StartingCards(astralNext, mask, PlayerJob.Level);
    }

    internal static short StartingCards(bool astralNext, int mask, int level)
    {
        var cards = DrawCards(!astralNext, level >= 70);
        for (var i = 0; i < 4; i++)
            if ((mask & (1 << i)) == 0) cards = ClearSlot(cards, i);
        return cards;
    }

    internal static uint StarEffect(float elapsed) => elapsed >= StarMaturation ? 7441u : 7440u;

    internal static short DrawCards(bool astral, bool includeArcana) => astral
        ? Pack(AstrologianCard.Balance, AstrologianCard.Arrow, AstrologianCard.Spire, includeArcana ? AstrologianCard.Lord : default)
        : Pack(AstrologianCard.Spear, AstrologianCard.Bole, AstrologianCard.Ewer, includeArcana ? AstrologianCard.Lady : default);

    private static short Pack(AstrologianCard slot0, AstrologianCard slot1, AstrologianCard slot2, AstrologianCard arcana)
        => unchecked((short)((int)slot0 | ((int)slot1 << 4) | ((int)slot2 << 8) | ((int)arcana << 12)));

    internal static short ClearSlot(short cards, int slot) => (short)(cards & ~(0xF << (4 * slot)));
}
