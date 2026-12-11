using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;

namespace AnoMech.Scenarios.Dsr.P6WrothFlames;

public enum WrothFlame
{
    Spreading,
    Entangled,
    None,
}

// Four take Spreading Flames, two Entangled Flames, two nothing. Three waves of three Scarlet Price
// orbs: the first around the centre, the second in any corner, the third in the opposite one. Each
// wave sits on a 6y grid, one orb per row and column. Nidhogg follows with Hot Tail or Hot Wing,
// Hraesvelgr dives down the west, centre or east lane, from the north or the south. The MT comes in
// holding Mortal Vow, passed on from a DPS who keeps Mortal Atonement.
public sealed class DsrP6WrothFlamesState
{
    private const float OrbSpacing = 6f;
    private const float CornerWaveOffset = 13f;

    // Row (-1 north, 0, 1 south) of the orb in each column, west to east.
    private static readonly int[][] OrbRows =
        [[-1, 0, 1], [-1, 1, 0], [0, -1, 1], [0, 1, -1], [1, -1, 0], [1, 0, -1]];

    private static readonly WrothFlame[] Flames =
    [
        WrothFlame.Spreading, WrothFlame.Spreading, WrothFlame.Spreading, WrothFlame.Spreading,
        WrothFlame.Entangled, WrothFlame.Entangled, WrothFlame.None, WrothFlame.None,
    ];

    public IReadOnlyDictionary<PartyRole, WrothFlame> Flame { get; }
    public PartyRole Atonement { get; }
    public Direction SecondWave { get; }
    public Direction ThirdWave => SecondWave.Flip();
    public bool HotWing { get; }
    public bool CauterizeFromNorth { get; }
    // -1 west, 0 centre, 1 east.
    public int CauterizeLane { get; }
    public IReadOnlyList<PartyRole> AkhMornTargets { get; }
    private readonly IReadOnlyList<int> orbPatterns;

    public DsrP6WrothFlamesState(Rng rng, PartyRole playerRole, DsrP6WrothFlamesStateOverrides overrides)
    {
        Flame = DealFlames(rng, overrides.Flame.Resolve(playerRole));
        Atonement = overrides.Atonement ?? rng.NextDpsRole();
        SecondWave = overrides.SecondWave ?? rng.NextIntercardinal();
        orbPatterns = [rng.Next(OrbRows.Length), rng.Next(OrbRows.Length), rng.Next(OrbRows.Length)];
        HotWing = overrides.HotWing ?? rng.NextBool();
        CauterizeFromNorth = overrides.CauterizeFromNorth ?? rng.NextBool();
        CauterizeLane = overrides.CauterizeLane ?? rng.Next(3) - 1;
        AkhMornTargets = [rng.NextRole(), rng.NextRole(), rng.NextRole(), rng.NextRole()];
    }

    private static IReadOnlyDictionary<PartyRole, WrothFlame> DealFlames(Rng rng, IReadOnlyList<(PartyRole Role, WrothFlame Flame)> forced)
    {
        var pool = Flames.ToList();
        var dealt = new Dictionary<PartyRole, WrothFlame>();
        foreach (var (role, flame) in forced)
            if (pool.Remove(flame)) dealt[role] = flame;
        var open = rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => !dealt.ContainsKey(r)));
        foreach (var (role, flame) in open.Zip(rng.Shuffle(pool))) dealt[role] = flame;
        return dealt;
    }

    public IEnumerable<PartyRole> Holding(WrothFlame flame) =>
        Enum.GetValues<PartyRole>().Where(r => Flame[r] == flame);

    // Unit signs of a corner: +1 east / south.
    public static Vector2 CornerSign(Direction corner)
    {
        var p = corner.Apply(new Vector3(0f, 0f, -1f));
        return new Vector2(MathF.Sign(MathF.Round(p.X, 3)), MathF.Sign(MathF.Round(p.Z, 3)));
    }

    public IReadOnlyList<Vector3> Orbs(int wave)
    {
        var centre = wave switch
        {
            0 => Vector2.Zero,
            1 => CornerSign(SecondWave) * CornerWaveOffset,
            _ => CornerSign(ThirdWave) * CornerWaveOffset,
        };
        var rows = OrbRows[orbPatterns[wave]];
        return [.. Enumerable.Range(0, 3).Select(col => new Vector3(centre.X + (col - 1) * OrbSpacing, 0f, centre.Y + rows[col] * OrbSpacing))];
    }
}
