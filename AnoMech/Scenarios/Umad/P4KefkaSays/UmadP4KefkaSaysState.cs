using AnoMech.Core.EnemyActions;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P4KefkaSays;

public sealed record KefkaCast(EnemyAction Damage, uint OmenAction, uint Lockon)
{
    public static KefkaCast BlizzardReal = new(UmadActions.BlizzardIIIBlowout, 0, LockonId.ColdTrue);

    public static KefkaCast BlizzardFake = new(UmadActions.BlizzardIIIBlowoutLie,
                                               ActionId.BlizzardIIIBlowout_FakeOmen, LockonId.ColdFalse);

    public static KefkaCast LightningReal = new(UmadActions.ThrummingThunderIII, 0, LockonId.LightningTrue);

    public static KefkaCast LightningFake = new(UmadActions.ThrummingThunderIIILie,
                                                ActionId.ThrummingThunderIII_FakeOmen, LockonId.LightningFalse);
}

public sealed record MysteryCast(KefkaCast Blizzard, KefkaCast Lightning, int BlizzardOffset, int LightningOffset, float LightningOrientation);

public sealed record ChaosCast(EnemyAction Action, EnemyAction Raidwide, ushort Status, float DurationFirst, float DurationSecond, EnemyAction TrueSolution, EnemyAction FakeSolution)
{
    public static ChaosCast Inferno = new(UmadActions.Inferno, UmadActions.InfernoRaidwide, StatusId.Entropy, 60, 45, UmadActions.StrayFlamesChariot, UmadActions.StrayFlamesDonut);
    public static ChaosCast Tsunami = new(UmadActions.Tsunami, UmadActions.TsunamiRaidwide, StatusId.DynamicFluid, 84, 69, UmadActions.StraySprayDonut, UmadActions.StraySprayChariot);
}


public sealed record Antilight(EnemyAction DebuffsTrue, EnemyAction DebuffsLie, EnemyAction FloodReal, EnemyAction FloodFake)
{
   public static Antilight White = new(UmadActions.WhiteAntilight, UmadActions.WhiteAntilightLie, UmadActions.FloodOfNaughtWhiteTrue, UmadActions.FloodOfNaughtBlackFake);
   public static Antilight Black = new(UmadActions.BlackAntilight, UmadActions.BlackAntilightLie, UmadActions.FloodOfNaughtBlackTrue, UmadActions.FloodOfNaughtWhiteFake);
}

public sealed record MysteryAntilight(Antilight Antilight, bool DebuffTrue, bool CastTrue)
{
    public EnemyAction Action => DebuffTrue ? Antilight.DebuffsTrue : Antilight.DebuffsLie;

    public EnemyAction ResolveFloodAction => CastTrue ? Antilight.FloodReal : Antilight.FloodFake;
}

public sealed record ChaosMystery(ChaosCast Cast, bool IsTrue)
{
    public ushort StatusValue => (ushort)(IsTrue ? 1120 : 1119);
    public EnemyAction Solution => IsTrue ? Cast.TrueSolution : Cast.FakeSolution;

    // Circle (run out of the bait) vs donut (stay inside). Inferno's real solution is
    // the Chariot, Tsunami's is the Donut, so this keys on the resolved shape directly
    // rather than on IsTrue.
    public bool SolutionIsChariot => Solution == UmadActions.StrayFlamesChariot || Solution == UmadActions.StraySprayChariot;
}

// Per-run randomized assignments the scenario and AI consume. Filled in the ctor
// (apply override if set, otherwise pick at random) so Run stays deterministic for
// the duration of one play. See UmadP2ForsakenState for the canonical shape.
public sealed class UmadP4KefkaSaysState
{
    private readonly Rng rng = Rng.Detached;

    public IReadOnlyList<ChaosMystery> ChaosMysteries { get; }
    
    public ChaosMystery InfernoMystery { get; }
    public ChaosMystery TsunamiMystery { get; }
    
    public bool Wave1First { get; }
    public bool Wave1True { get; }

    public ushort Wave1TrueVal => (ushort)(Wave1True ? 1122 : 1121);

    public bool Wave2True { get; }

    public ushort Wave2TrueVal => (ushort)(Wave2True ? 1122 : 1121);
    public bool Wave3True { get; }
    public ushort Wave3TrueVal => (ushort)(Wave3True ? 1122 : 1121);
    public bool Wave4True { get; }

    public ushort Wave4TrueVal => (ushort)(Wave4True ? 1122 : 1121);

    public IReadOnlyList<MysteryCast> Mystery { get; }

    public uint ManaReleaseBlizzardLockon => Mystery[3].Blizzard.Lockon == Mystery[4].Blizzard.Lockon ? LockonId.ColdTrue : LockonId.ColdFalse;

    public uint ManaReleaseLightningLockon => Mystery[3].Lightning.Lockon == Mystery[4].Lightning.Lockon ? LockonId.LightningTrue : LockonId.LightningFalse;

    public Direction NeoExdeathDirection { get; }

    public RoleList Wave1 { get; }
    public RoleList Wave2 { get; }
    public RoleList Wave3 { get; }
    
    public IReadOnlyList<RoleList> ElemRoles => Wave1First ? [Wave1, Wave2] : [Wave2, Wave1];
    public IReadOnlyList<bool> ElemTrue => Wave1First ? [Wave1True, Wave2True] : [Wave2True, Wave1True];
    
    public IReadOnlyList<MysteryAntilight> Antilights;
    
    public bool[] Wounds { get; }

    public ushort BeyondDeathStatus => Wave3True ? StatusId.BeyondDeath : StatusId.AllaganField;
    public ushort AllaganFieldStatus => Wave3True ? StatusId.AllaganField : StatusId.BeyondDeath;

    public UmadP4KefkaSaysState(Rng rng, SimParty party, UmadP4KefkaSaysStateOverrides overrides)
    {
        this.rng = rng;
        // Chaos casts are controlled by position: shuffle which element casts first, then
        // apply the per-cast Real/Fake override (or randomize). InfernoMystery / TsunamiMystery
        // point back at the same instances so the later Mana Release resolution
        // (Run_Chaos_400040E2_2, which reads them by element) stays consistent with these casts.
        var chaosOrder = overrides.InfernoFirst switch
        {
            true => [ChaosCast.Inferno, ChaosCast.Tsunami],
            false => [ChaosCast.Tsunami, ChaosCast.Inferno],
            _ => rng.Shuffle(ChaosCast.Inferno, ChaosCast.Tsunami),
        };
        ChaosMysteries =
        [
            new ChaosMystery(chaosOrder[0], overrides.ChaosCast1Real ?? rng.NextBool()),
            new ChaosMystery(chaosOrder[1], overrides.ChaosCast2Real ?? rng.NextBool()),
        ];
        InfernoMystery = ChaosMysteries.First(m => m.Cast == ChaosCast.Inferno);
        TsunamiMystery = ChaosMysteries.First(m => m.Cast == ChaosCast.Tsunami);

        Wave1First = overrides.Wave1First ?? rng.NextBool();
        Wave1True = overrides.ExdeathCast1Real ?? rng.NextBool();
        Wave2True = overrides.ExdeathCast2 switch
        {
            ExdeathCast2Mode.Real => true,
            ExdeathCast2Mode.Fake => false,
            ExdeathCast2Mode.OppositeTo1 => !Wave1True,
            _ => rng.NextBool(),
        };
        Wave3True = overrides.ExdeathCast3Real ?? rng.NextBool();
        Wave4True = overrides.ExdeathCast4Real ?? rng.NextBool();

        Mystery = Enumerable.Range(0, 5)
                            .Select(i => NextMystery(overrides, i))
                            .ToList();

        Wave1 = overrides.Wave1 is { } wave1 ? new RoleList(party, wave1) : RoleList.RandomRoleStable(rng, party);
        Wave2 = CalcWave2(overrides.Wave2Swaps);
        Wave3 = overrides.Wave3 is { } wave3 ? new RoleList(party, wave3) : RoleList.RandomRoleStable(rng, party);
        Wounds = overrides.Wounds ?? Enumerable.Range(0, 8).Select(_ => rng.NextBool()).ToArray();
        NeoExdeathDirection = overrides.NeoExdeathDirection ?? rng.NextDirection();

        var white = new MysteryAntilight(Antilight.White, Wave3True, Wave4True);
        var black = new MysteryAntilight(Antilight.Black, Wave3True, Wave4True);
        Antilights = overrides.Antilight0White switch
        {
            true => [white, black],
            false => [black, white],
            _ => rng.Shuffle(white, black),
        };
    }

    private MysteryCast NextMystery(UmadP4KefkaSaysStateOverrides overrides, int i)
    {
        var blizzard = overrides.BlizzardReal[i] switch
        {
            true => KefkaCast.BlizzardReal,
            false => KefkaCast.BlizzardFake,
            _ => rng.NextObj(KefkaCast.BlizzardReal, KefkaCast.BlizzardFake),
        };
        var lightning = overrides.LightningReal[i] switch
        {
            true => KefkaCast.LightningReal,
            false => KefkaCast.LightningFake,
            _ => rng.NextObj(KefkaCast.LightningReal, KefkaCast.LightningFake),
        };
        return new MysteryCast(
            blizzard,
            lightning,
            overrides.BlizzardOffset[i] ?? rng.NextInt(2),
            overrides.LightningOffset[i] ?? rng.NextInt(2),
            overrides.LightningOrientation[i] ?? rng.NextSign()
        );
    }

    private RoleList CalcWave2(bool?[] swaps)
    {
        List<PartyRole> list = [Wave1[2], Wave1[3], Wave1[0], Wave1[1], Wave1[6], Wave1[7], Wave1[4], Wave1[5]];
        for (int i = 0; i < 4; i++)
            if (swaps[i] ?? rng.NextBool())
                (list[2 * i], list[2 * i + 1]) = (list[2 * i + 1], list[2 * i]);
        return new RoleList(Wave1.Party, list);
    }

    // Network-replay constructor: reconstructs only the fields UmadP4KefkaSaysAi
    // actually reads, from values the host already rolled and broadcast, instead
    // of drawing fresh RNG. Used exclusively by a peer's local "debug: bot
    // controls my character" mode (see MultiplayerManager) so its AI
    // choreography matches what a host-side bot in that role would actually do.
    // Mirrors UmadP3BlackHoleState.FromNetworkReplay. Notably NOT reconstructed
    // (the Ai never reads them): ChaosMysteries (only InfernoMystery/
    // TsunamiMystery are read, set directly below), Wave3True/Wave4True (only
    // feed BeyondDeathStatus/AllaganFieldStatus/Wave*TrueVal, which the Ai
    // doesn't use), and MysteryCast.Blizzard/.Lightning (the Ai only reads
    // BlizzardOffset/LightningOffset/LightningOrientation, never the KefkaCast
    // objects themselves -- placeholder fakes below are never read).
    private UmadP4KefkaSaysState(
        IReadOnlyList<MysteryCast> mystery, bool wave1First, RoleList wave1, bool wave1True,
        RoleList wave2, bool wave2True, bool infernoIsTrue, bool tsunamiIsTrue,
        RoleList wave3, bool[] wounds, bool antilight0IsWhite, Direction neoExdeathDirection)
    {
        ChaosMysteries = [];
        InfernoMystery = new ChaosMystery(ChaosCast.Inferno, infernoIsTrue);
        TsunamiMystery = new ChaosMystery(ChaosCast.Tsunami, tsunamiIsTrue);
        Wave1First = wave1First;
        Wave1True = wave1True;
        Wave2True = wave2True;
        Wave3True = false;
        Wave4True = false;
        Mystery = mystery;
        NeoExdeathDirection = neoExdeathDirection;
        Wave1 = wave1;
        Wave2 = wave2;
        Wave3 = wave3;
        Antilights =
        [
            new MysteryAntilight(antilight0IsWhite ? Antilight.White : Antilight.Black, false, false),
            new MysteryAntilight(antilight0IsWhite ? Antilight.Black : Antilight.White, false, false),
        ];
        Wounds = wounds;
    }

    public static UmadP4KefkaSaysState FromNetworkReplay(
        SimParty party, int[] mysteryBlizzardOffset, int[] mysteryLightningOffset, float[] mysteryLightningOrientation,
        bool wave1First, IReadOnlyList<PartyRole> wave1, bool wave1True, IReadOnlyList<PartyRole> wave2, bool wave2True,
        bool infernoIsTrue, bool tsunamiIsTrue, IReadOnlyList<PartyRole> wave3, bool[] wounds,
        bool antilight0IsWhite, float neoExdeathDirectionRadians)
    {
        var mystery = Enumerable.Range(0, mysteryBlizzardOffset.Length)
            .Select(i => new MysteryCast(KefkaCast.BlizzardFake, KefkaCast.LightningFake,
                mysteryBlizzardOffset[i], mysteryLightningOffset[i], mysteryLightningOrientation[i]))
            .ToList();
        return new(mystery, wave1First, new RoleList(party, wave1), wave1True,
            new RoleList(party, wave2), wave2True, infernoIsTrue, tsunamiIsTrue,
            new RoleList(party, wave3), wounds, antilight0IsWhite, new Direction(neoExdeathDirectionRadians));
    }
}
