using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Gauge;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed unsafe class SummonerStateHandler : IUserActionHandler
{
    private const uint Carbuncle = 25798, Aegis = 25799, Aethercharge = 25800, Dreadwyrm = 3581;
    private const uint Bahamut = 7427, Phoenix = 25831, Solar = 36992;
    private const uint AstralFlow = 25822, EnkindleBahamut = 7429;
    private const uint Cyclone = 25835, Strike = 25885, MountainBuster = 25836, Slipstream = 25837;
    private const uint Deathflare = 3582, Rekindle = 25830, Sunflare = 36996;
    private const uint EnkindlePhoenix = 16516, EnkindleSolar = 36998, LuxSolaris = 36997;
    internal const uint SlipstreamAction = Slipstream, LuxSolarisAction = LuxSolaris, SearingLightAction = 25801;
    internal const uint RadiantAegisAction = Aegis;
    internal const uint SunflareAction = Sunflare, SolarEnkindleAction = EnkindleSolar;
    private const uint SlipstreamAreaObject = 691;
    private const ushort RadiantAegis = 2702;
    private const ushort AetherflowStatus = 304;
    private const ushort IfritFavor = 2724, GarudaFavor = 2725, TitanFavor = 2853, StrikeReady = 4403;
    private const ushort DreadwyrmTrance = 3228, FirebirdTrance = 3229, RefulgentLux = 3874, RubyGlimmer = 3873;
    internal const ushort RekindleStatus = 2704;
    private const AetherFlags Gems = AetherFlags.IfritReady | AetherFlags.TitanReady | AetherFlags.GarudaReady;

    private readonly SummonerPet pet = new();
    private readonly SummonerRotation rotation = new();
    private bool initialized;
    private IDisposable? slipstreamField;
    private float slipstreamRemaining;

    private static bool OwnsWorld => Plugin.Game?.Mode is SessionMode.Local or SessionMode.Host;
    private static bool IsSummoner => PlayerJob.Current == JobId.Summoner;

    public void OnScenarioStart()
    {
        OnSessionEnd();
        if (IsSummoner && Plugin.Game?.Player is { Dead: false })
        {
            rotation.Reset(carbuncleSummoned: true);
            initialized = true;
            WriteGauge();
        }
    }

    public void OnSessionEnd()
    {
        pet.Clear();
        ClearSlipstream();
        rotation.Reset(carbuncleSummoned: false);
        initialized = false;
    }

    internal void ApplyStartingState(SummonerStartingState state, int level, int aetherflow)
    {
        if (!IsSummoner || Plugin.Game is not { Player: { Dead: false } player } game) return;
        rotation.Seed(state, level, aetherflow);
        initialized = true;
        SyncAetherflow(player);
        if (rotation.ActiveDemi is { } demi)
        {
            if (demi == SummonerDemi.Bahamut) Refresh(player, DreadwyrmTrance, rotation.MainRemaining);
            if (demi == SummonerDemi.Phoenix) Refresh(player, FirebirdTrance, rotation.MainRemaining);
            if (level >= 70 && OwnsWorld)
                pet.StartDemi(game.World, player, (byte)level, demi, null, rotation.MainRemaining, carryIn: true);
        }
        WriteGauge();
    }

    public void OnTick(float deltaSeconds)
    {
        if (!IsSummoner || Plugin.Game is not { Player: { } player } game)
        {
            if (initialized) OnSessionEnd();
            return;
        }
        if (player.Dead)
        {
            if (initialized)
            {
                OnSessionEnd();
                ClearFavors(player);
                player.RemoveStatus(AetherflowStatus);
                WriteGauge();
            }
            return;
        }
        if (!initialized) initialized = true;
        if (game.Paused) return;

        var dt = deltaSeconds * game.EventTimeScale;
        rotation.Tick(dt);
        if (slipstreamRemaining > 0f && (slipstreamRemaining -= dt) <= 0f) ClearSlipstream();
        if (OwnsWorld) pet.Tick(game.World, player, (byte)PlayerJob.Level, rotation.CarbuncleAvailable, dt);
        WriteGauge();
    }

    public void OnAction(ActionType type, uint actionId, ulong targetId)
    {
        if (type != ActionType.Action || !IsSummoner || Plugin.Game is not { Player: { Dead: false } player } game)
            return;

        var level = PlayerJob.Level;
        if (MainAction(actionId) && (!rotation.CarbuncleAvailable || rotation.MainRemaining > 0f ||
            rotation.MainButton(level) != actionId)) return;
        if (SummonedElement(actionId) is { } gem && !rotation.CanSummonElement(gem)) return;
        if (UsedElement(actionId) is { } element && (rotation.Element != element || rotation.Stacks == 0)) return;
        var enemy = rotation.ActiveDemi != null || MainAction(actionId) || SummonedElement(actionId) != null || actionId is Cyclone or Slipstream
            ? game.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.IsActive && e.Targetable &&
                !e.Dead && e.SpawnConfig.IsHostile && (ulong)e.GameObjectId == targetId)
            : null;

        if (MainAction(actionId))
        {
            ClearFavors(player);
            rotation.StartMain(level, actionId);
            if (actionId is Bahamut or Dreadwyrm) Refresh(player, DreadwyrmTrance, 15f);
            if (actionId == Phoenix) Refresh(player, FirebirdTrance, 15f);
            if (actionId == Solar) Refresh(player, RefulgentLux, 30f);
            if (OwnsWorld && level >= 70 && rotation.ActiveDemi is { } demi)
                pet.StartDemi(game.World, player, (byte)level, demi, enemy);
        }
        else if (SummonedElement(actionId) is { } summoned)
        {
            ClearFavors(player);
            rotation.SummonElement(summoned, level);
            if (level >= 86)
            {
                if (summoned == SummonerElement.Fire) Refresh(player, IfritFavor);
                if (summoned == SummonerElement.Wind) Refresh(player, GarudaFavor);
            }
            if (OwnsWorld) pet.StartPrimal(game.World, player, (byte)level, summoned, rotation.PetAway, enemy);
        }
        else if (UsedElement(actionId) is { } spent)
        {
            rotation.SpendAttunement();
            if (spent == SummonerElement.Earth && level >= 86) Refresh(player, TitanFavor);
        }
        else
        {
            switch (actionId)
            {
                case Carbuncle:
                    ClearFavors(player);
                    rotation.CarbuncleSummoned = true;
                    if (OwnsWorld) pet.Tick(game.World, player, (byte)level, carbuncleAvailable: true, delta: 0f);
                    break;
                case Aegis when OwnsWorld && rotation.CarbuncleAvailable && pet.IsAvailable:
                    HealerShield.Apply(player, default, RadiantAegis, 200);
                    pet.Command(25841, player);
                    break;
                case 16508 or 16510:
                    rotation.Aetherflow = 2;
                    SyncAetherflow(player);
                    break;
                case 181 or 3578 or 36990:
                    if (rotation.Aetherflow > 0) rotation.Aetherflow--;
                    SyncAetherflow(player);
                    break;
                case Cyclone:
                    player.RemoveStatus(IfritFavor);
                    Refresh(player, StrikeReady);
                    break;
                case Strike:
                    player.RemoveStatus(StrikeReady);
                    break;
                case MountainBuster:
                    player.RemoveStatus(TitanFavor);
                    break;
                case Slipstream:
                    player.RemoveStatus(GarudaFavor);
                    Refresh(player, 2706, 15f);
                    if (OwnsWorld && enemy != null)
                    {
                        ClearSlipstream();
                        slipstreamRemaining = 15f;
                        slipstreamField = AreaObjects.Spawn(SlipstreamAreaObject, player.EntityId, 5f,
                            game.World.Coordinates.ToGlobal(enemy.Position));
                    }
                    break;
                case Rekindle when OwnsWorld:
                    var recipient = ActionTargets.FriendlyWithin(player, 30f)
                        .FirstOrDefault(member => !member.Dead && (ulong)member.GameObjectId == targetId) ?? player;
                    recipient.AddStatus(RekindleStatus, 30f, sourceObject: player.GameObjectId);
                    break;
                case EnkindleBahamut or EnkindlePhoenix or EnkindleSolar:
                    if (OwnsWorld && enemy != null) pet.CommandEnkindle(enemy);
                    break;
            }
        }

        if (enemy != null && rotation.ActiveDemi is not null &&
            !MainAction(actionId) && actionId is not (EnkindleBahamut or EnkindlePhoenix or EnkindleSolar))
            pet.Attack(enemy);
        WriteGauge();
    }

    internal static void OnRekindleExpired(SimCharacter target, SimStatus status)
    {
        if (!target.Dead && status.StatusId == RekindleStatus)
            target.AddStatus(2705, 15f, sourceObject: status.SourceObject);
    }

    private void SyncAetherflow(SimPlayer player)
    {
        player.RemoveStatus(AetherflowStatus);
        if (rotation.Aetherflow > 0) player.AddStatus(AetherflowStatus, 0f, rotation.Aetherflow);
    }

    private void ClearSlipstream()
    {
        slipstreamField?.Dispose();
        slipstreamField = null;
        slipstreamRemaining = 0f;
    }

    private static bool MainAction(uint action) => action is Aethercharge or Dreadwyrm or Bahamut or Phoenix or Solar;
    private static SummonerElement? SummonedElement(uint action) => action switch
    {
        25802 or 25805 or 25838 => SummonerElement.Fire,
        25803 or 25806 or 25839 => SummonerElement.Earth,
        25804 or 25807 or 25840 => SummonerElement.Wind,
        _ => null,
    };

    private static SummonerElement? UsedElement(uint action) => action switch
    {
        25808 or 25811 or 25814 or 25817 or 25823 or 25827 or 25832 => SummonerElement.Fire,
        25809 or 25812 or 25815 or 25818 or 25824 or 25828 or 25833 => SummonerElement.Earth,
        25810 or 25813 or 25816 or 25819 or 25825 or 25829 or 25834 => SummonerElement.Wind,
        _ => null,
    };

    private static void ClearFavors(SimPlayer player)
    {
        player.RemoveStatus(IfritFavor);
        player.RemoveStatus(TitanFavor);
        player.RemoveStatus(GarudaFavor);
        player.RemoveStatus(StrikeReady);
    }

    private static void Refresh(SimCharacter member, ushort status, float duration = 0f)
    {
        member.RemoveStatus(status);
        member.AddStatus(status, duration);
    }

    private void WriteGauge()
    {
        var summonTimer = (ushort)MathF.Ceiling(rotation.MainRemaining * 1000f);
        using var edit = JobGaugeEdit.Begin();
        if (edit.Gauge == null) return;
        ref var gauge = ref edit.Gauge->Summoner;
        gauge.SummonTimer = summonTimer;
        gauge.AttunementTimer = (ushort)MathF.Ceiling(rotation.AttunementRemaining * 1000f);
        gauge.AttunementCount = rotation.Stacks;
        gauge.AttunementType = rotation.Element is { } element ? (byte)((int)element + 1) : (byte)0;
        gauge.ReturnSummon = rotation.CarbuncleSummoned ? (byte)23 : (byte)0;
        gauge.AetherFlags = (gauge.AetherFlags & ~(Gems | AetherFlags.Aetherflow |
            AetherFlags.SolarBahamutSecondPrimed)) | rotation.GaugeFlags(PlayerJob.Level);
    }
}

public enum SummonerElement { Fire, Earth, Wind }
internal enum SummonerDemi { Solar, Bahamut, SecondSolar, Phoenix }

internal sealed class SummonerRotation
{
    internal const int TranceDurationSeconds = 15;
    private int next;
    private AetherFlags arcanum;
    public SummonerElement? Element { get; private set; }
    public byte Stacks { get; private set; }
    public byte Aetherflow { get; set; }
    public float MainRemaining { get; private set; }
    public float AttunementRemaining { get; private set; }
    public float PetAway { get; private set; }
    public bool CarbuncleSummoned { get; set; }
    public bool CarbuncleAvailable => CarbuncleSummoned && PetAway <= 0f;
    public SummonerDemi? ActiveDemi { get; private set; }
    public int DemiHudPhase => ActiveDemi switch
    {
        SummonerDemi.Bahamut => 4,
        SummonerDemi.Phoenix => 6,
        SummonerDemi.Solar or SummonerDemi.SecondSolar => 8,
        _ => 0,
    };

    public void Reset(bool carbuncleSummoned)
    {
        next = 0;
        arcanum = 0;
        Aetherflow = 0;
        MainRemaining = PetAway = 0f;
        ActiveDemi = null;
        CarbuncleSummoned = carbuncleSummoned;
        ClearAttunement();
    }

    internal void Seed(SummonerStartingState draft, int level, int aetherflow)
    {
        var state = draft.Normalize(level);
        Reset(state.CarbuncleSummoned);
        Aetherflow = (byte)(level >= 10 ? Math.Clamp(aetherflow, 0, 2) : 0);
        next = state.Opening switch
        {
            SummonerOpening.Bahamut when level >= 100 => 1,
            SummonerOpening.SecondSolarBahamut => 2,
            SummonerOpening.Phoenix => level >= 100 ? 3 : 1,
            _ => 0,
        };
        if (state.TranceSeconds > 0)
        {
            StartMain(level, MainButton(level));
            MainRemaining = state.TranceSeconds;
            if (level >= 70) PetAway = MainRemaining;
            return;
        }

        if (state.RubyArcanum) arcanum |= AetherFlags.IfritReady;
        if (state.TopazArcanum) arcanum |= AetherFlags.TitanReady;
        if (state.EmeraldArcanum) arcanum |= AetherFlags.GarudaReady;
        Element = state.Element;
        Stacks = (byte)state.AttunementStacks;
        AttunementRemaining = state.AttunementSeconds;
    }

    public uint MainButton(int level) => level switch
    {
        < 58 => 25800,
        < 70 => 3581,
        < 80 => 7427,
        < 100 => next == 0 ? 7427u : 25831u,
        _ => next switch { 1 => 7427u, 3 => 25831u, _ => 36992u },
    };

    public void StartMain(int level, uint action)
    {
        MainRemaining = TranceDurationSeconds;
        ActiveDemi = action switch
        {
            3581 or 7427 => SummonerDemi.Bahamut,
            25831 => SummonerDemi.Phoenix,
            36992 => next == 2 ? SummonerDemi.SecondSolar : SummonerDemi.Solar,
            _ => null,
        };
        if (level >= 70) PetAway = MainRemaining;
        next = level >= 100 ? (next + 1) % 4 : level >= 80 ? 1 - next : 0;
        arcanum = AetherFlags.IfritReady;
        if (level >= 15) arcanum |= AetherFlags.TitanReady;
        if (level >= 22) arcanum |= AetherFlags.GarudaReady;
        ClearAttunement();
    }

    public AetherFlags GaugeFlags(int level)
    {
        var cycleFlags = ActiveDemi ?? (level >= 100 ? (SummonerDemi)next
            : level >= 80 && next == 1 ? SummonerDemi.Phoenix : SummonerDemi.Bahamut);
        var summon = cycleFlags switch
        {
            SummonerDemi.Solar => AetherFlags.SolarBahamutFirstPrimed,
            SummonerDemi.SecondSolar => AetherFlags.SolarBahamutSecondPrimed,
            SummonerDemi.Phoenix => AetherFlags.PhoenixPrimed,
            _ => AetherFlags.None,
        };
        return arcanum | summon | (Aetherflow switch
        {
            2 => AetherFlags.Aetherflow2,
            1 => AetherFlags.Aetherflow1,
            _ => AetherFlags.None,
        });
    }

    private static AetherFlags Gem(SummonerElement element) => element switch
    {
        SummonerElement.Fire => AetherFlags.IfritReady,
        SummonerElement.Earth => AetherFlags.TitanReady,
        _ => AetherFlags.GarudaReady,
    };

    public bool HasGem(SummonerElement element) => (arcanum & Gem(element)) != 0;

    public bool CanSummonElement(SummonerElement element) =>
        HasGem(element) && CarbuncleAvailable && MainRemaining <= 0f;

    public void SummonElement(SummonerElement element, int level)
    {
        arcanum &= ~Gem(element);
        Element = element;
        Stacks = element == SummonerElement.Fire ? (byte)2 : (byte)4;
        AttunementRemaining = 30f;
        PetAway = level >= 90 ? 6.5f : 3f;
    }

    public void SpendAttunement()
    {
        if (Stacks > 0 && --Stacks == 0) ClearAttunement();
    }

    public void Tick(float delta)
    {
        MainRemaining = Math.Max(0f, MainRemaining - delta);
        AttunementRemaining = Math.Max(0f, AttunementRemaining - delta);
        PetAway = Math.Max(0f, PetAway - delta);
        if (MainRemaining <= 0f) ActiveDemi = null;
        if (AttunementRemaining <= 0f) ClearAttunement();
    }

    private void ClearAttunement()
    {
        Element = null;
        Stacks = 0;
        AttunementRemaining = 0f;
    }
}
