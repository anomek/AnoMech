using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Top.P5Sigma;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Top.P5Sigma.TopP5SigmaRolls;

namespace AnoMech.Tests;

// Left is the even slot of a symbol pair in SymbolOrder, the column the lineup puts it in.
public class TopP5SigmaRollsTests
{
    private const int Draws = 4000;

    // Three standard deviations of a fair coin over Draws.
    private static readonly double Tolerance = 3 * Math.Sqrt(0.25 / Draws);

    [Test]
    public void EveryRoleIsLeftHalfTheTime()
    {
        var left = PerRole.All.ToDictionary(role => role, _ => 0);
        foreach (var rolls in DrawMany(new RollPins(), MainTank))
            foreach (var role in PerRole.All)
                if (IsLeft(rolls, role)) left[role]++;
        foreach (var role in PerRole.All) ExpectHalf(left[role], Draws, role.ToString());
    }

    [Test]
    public void SkippedRolesAreLeftHalfTheTime()
    {
        var left = 0;
        var skipped = 0;
        foreach (var rolls in DrawMany(new RollPins(), MainTank))
            foreach (var role in rolls.WaveCannonSkips.Holders())
            {
                skipped++;
                if (IsLeft(rolls, role)) left++;
            }
        ExpectHalf(left, skipped, "skipped roles");
    }

    [Test]
    public void PlayerPinnedToASymbolIsLeftHalfTheTime()
    {
        var pins = new RollPins();
        pins.Pin(Symbols, RegenHealer, PlaystationMarker.Circle);
        ExpectHalf(DrawMany(pins, RegenHealer).Count(rolls => IsLeft(rolls, RegenHealer)), Draws, "pinned symbol");
    }

    [Test]
    public void PlayerPinnedAsSkippedIsLeftHalfTheTime()
    {
        var pins = new RollPins();
        pins.Pin(WaveCannonSkips, RegenHealer, true);
        ExpectHalf(DrawMany(pins, RegenHealer).Count(rolls => IsLeft(rolls, RegenHealer)), Draws, "pinned skip");
    }

    private static IEnumerable<Rolls<TopP5SigmaRolls>> DrawMany(RollPins pins, PartyRole player)
        => Enumerable.Range(0, Draws).Select(seed => RollsDefinition<TopP5SigmaRolls>.Draw(new Rng(seed), pins, player));

    private static bool IsLeft(Rolls<TopP5SigmaRolls> rolls, PartyRole role)
        => rolls.SymbolOrder.ToList().IndexOf(role) % 2 == 0;

    private static void ExpectHalf(int hits, int total, string what)
        => Assert.That((double)hits / total, Is.EqualTo(0.5).Within(Tolerance), $"{what}: left {hits} of {total}");
}
