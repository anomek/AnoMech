using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens.DsrP5DeathOfTheHeavensRolls;

namespace AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;

public sealed record GuerriqueLanding(string Label, bool WithDarkscale) : IRollValue
{
    public static readonly GuerriqueLanding FarSide = new("Far side", false);
    public static readonly GuerriqueLanding DarkscalesSide = new("Darkscale's side", true);

    public Direction From(Direction darkscale) => WithDarkscale ? darkscale : darkscale.Flip();
}

public sealed record EyeLanding(string Label, int EighthsClockwise) : IRollValue
{
    public static readonly EyeLanding AcrossThordan = new("Across Thordan", 0);
    public static readonly EyeLanding Counterclockwise = new("45° counterclockwise", -1);
    public static readonly EyeLanding Clockwise = new("45° clockwise", 1);

    public Direction From(Direction thordan) => thordan.Flip().Rotate(EighthsClockwise);
}

// The dragons land in one shape turned to Darkscale's cardinal, the knights in another turned to
// Guerrique's. The two Dooms standing farthest apart get the circles, the other two a triangle and
// a square; the non-Dooms a triangle, a square and both crosses.
public sealed class DsrP5DeathOfTheHeavensRolls : RollsDefinition<DsrP5DeathOfTheHeavensRolls>
{
    public static readonly Roll<Direction> Darkscale = Roll.AnyCardinal().Ui("Darkscale");

    public static readonly Roll<GuerriqueLanding> GuerriqueSide = Roll.AnyOf<GuerriqueLanding>().Ui("Guerrique");

    public static readonly Roll<Direction> Thordan = Roll.AnyDirection().Ui("Thordan");

    public static readonly Roll<EyeLanding> EyeOffset = Roll.AnyOf<EyeLanding>().Ui("Eye");

    public static readonly Assignment<Picked> Doom = Roll.PickRoles(4).Ui("Doom");

    public static readonly Assignment<PlaystationMarker> NonDoomMarkers =
        Roll.Assign(PlaystationMarker.Triangle, PlaystationMarker.Square, PlaystationMarker.Cross, PlaystationMarker.Cross)
            .Except(Doom);
}

public static class DsrP5DeathOfTheHeavensRollsExtensions
{
    private static readonly PlaystationMarker[] DoomedMarkers = [PlaystationMarker.Triangle, PlaystationMarker.Square];

    extension(Rolls<DsrP5DeathOfTheHeavensRolls> rolls)
    {
        public Direction Darkscale => rolls.Get(Darkscale);
        public GuerriqueLanding GuerriqueSide => rolls.Get(GuerriqueSide);
        public Direction Thordan => rolls.Get(Thordan);
        public EyeLanding EyeOffset => rolls.Get(EyeOffset);
        public Assigned<Picked> Doom => rolls.Get(Doom);
        public Assigned<PlaystationMarker> NonDoomMarkers => rolls.Get(NonDoomMarkers);

        public Direction Guerrique => rolls.GuerriqueSide.From(rolls.Darkscale);
        public Direction Eye => rolls.EyeOffset.From(rolls.Thordan);

        // `circles` are the two Dooms the markers find farthest apart.
        public IReadOnlyDictionary<PartyRole, PlaystationMarker> Markers(IReadOnlyCollection<PartyRole> circles)
        {
            var markers = new Dictionary<PartyRole, PlaystationMarker>();
            foreach (var role in Enum.GetValues<PartyRole>())
                if (rolls.NonDoomMarkers.TryGet(role, out var marker))
                    markers[role] = marker;
            foreach (var (role, marker) in rolls.Doom.Holders().Except(circles).Zip(DoomedMarkers)) markers[role] = marker;
            foreach (var role in circles) markers[role] = PlaystationMarker.Circle;
            return markers;
        }
    }
}
