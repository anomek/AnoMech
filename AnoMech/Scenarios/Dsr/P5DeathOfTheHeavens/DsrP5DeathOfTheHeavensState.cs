using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public enum PlaystationMarker
{
    Circle,
    Triangle,
    Square,
    Cross,
}

// The dragons land in one shape turned to Darkscale's cardinal, the knights in another turned to
// Guerrique's. Thordan lands on any of the eight points, the eye across from him or 45° off that.
// Any four take Doom. The two Dooms standing farthest apart get the circles, the other two a
// triangle and a square; the non-Dooms a triangle, a square and both crosses.
public sealed class DsrP5DeathOfTheHeavensState
{
    // Cardinals; Guerrique is Darkscale's or across from it.
    public Direction Darkscale { get; }
    public Direction Guerrique { get; }
    public Direction Thordan { get; }
    public Direction Eye { get; }
    // The first four are spared, the last four doomed; each half takes its markers in order.
    public IReadOnlyList<PartyRole> Order { get; }

    public DsrP5DeathOfTheHeavensState(Rng rng, PartyRole playerRole, DsrP5DeathOfTheHeavensStateOverrides overrides)
    {
        Darkscale = overrides.Darkscale ?? rng.NextCardinal();
        Guerrique = overrides.GuerriqueNearDarkscale ?? rng.NextBool() ? Darkscale : Darkscale.Flip();
        Thordan = overrides.Thordan ?? rng.NextDirection();
        Eye = Thordan.Flip().Rotate(overrides.EyeOffset ?? rng.Next(3) - 1);
        Order = Shuffle(rng, overrides.Doomed.Resolve(playerRole));
    }

    private static readonly PlaystationMarker[] SparedMarkers =
        [PlaystationMarker.Triangle, PlaystationMarker.Square, PlaystationMarker.Cross, PlaystationMarker.Cross];
    private static readonly PlaystationMarker[] DoomedMarkers = [PlaystationMarker.Triangle, PlaystationMarker.Square];

    private static IReadOnlyList<PartyRole> Shuffle(Rng rng, IReadOnlyList<(PartyRole Role, bool Doomed)> picks)
    {
        var forced = picks.ToDictionary(p => p.Role, p => p.Doomed);
        var open = rng.Shuffle(Enum.GetValues<PartyRole>().Where(r => !forced.ContainsKey(r)));
        var doomed = forced.Where(f => f.Value).Select(f => f.Key).Concat(open).Take(4).ToList();
        var spared = Enum.GetValues<PartyRole>().Except(doomed);
        return [.. rng.Shuffle(spared), .. rng.Shuffle(doomed)];
    }

    public IReadOnlySet<PartyRole> Doomed => Order.Skip(4).ToHashSet();

    public bool IsDoomed(PartyRole role) => Order.Skip(4).Contains(role);

    // `circles` are the two Dooms the markers find farthest apart.
    public IReadOnlyDictionary<PartyRole, PlaystationMarker> Markers(IReadOnlyCollection<PartyRole> circles)
    {
        var markers = Order.Take(4).Zip(SparedMarkers).ToDictionary(e => e.First, e => e.Second);
        foreach (var (role, marker) in Order.Skip(4).Except(circles).Zip(DoomedMarkers)) markers[role] = marker;
        foreach (var role in circles) markers[role] = PlaystationMarker.Circle;
        return markers;
    }
}
