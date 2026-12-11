using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using static AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens.DsrP5WrathOfTheHeavensRolls;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Every roll is pinned: Vedrfolnir north, Grinnaux north of Thordan and Charibert south; MT takes
// Ignasse's tether, OT Vellguine's, R1 the blue marker and Altar Flare; H2 and M1 Thunderstruck, R2
// the Cauterize marker, M2 Liquid Heaven, H1 nothing.
//
//   17.53  Twisting Dive snapshots, a 10y-wide line south from Vedrfolnir (0,-23). By 17.6 MT is at
//          (-10,17.3), OT (10,17.3), R1 (-18.1,-8.5), and the stack at x=19: H1 z=-3, H2 -1.5, M1 0,
//          M2 1.5, R2 3.
//   17.87  Spiral Pierce snapshots, 16y-wide lines from Ignasse (11.5,-19.9) and Vellguine
//          (-11.5,-19.9), lethal within 40y; Skyward Leap, 24y around R1, lands 0.13s before them.
//   18.45  Twisters snapshot under everyone; they show at 19.09 and fade at 22.83. Proteans: MT
//          (-18,0), OT (-12.7,12.7), H1 (11.3,-4.1), H2 (11.8,2.1), M1 (9.8,6.9), M2 (6,10.4),
//          R1 (-15.6,-9), R2 (0,19.5).
//   24.17  Ascalon's Mercy Revealed snapshots, a cone at each player. 24.22 Liquid Heaven's first drop
//          on M2 (6,10.3), lands 25.30. 24.3 the group heads for (2,-5), H2 (-3,-12.5), M1 (4.5,-11.5).
//   27.88  Altar Flare's first circle, at R1's 24.16 spot.
//   30.73  Cauterize snapshots from Darkscale (-23,0) and Vidofnir (23,0), 20y-wide lines aimed at
//          R2's protean spot; 31.00 Empty Dimension under Grinnaux (0,-9); 31.48 Thunderstruck runs out.
//
// A run pauses 5s after its first death.
public class DsrP5WrathOfTheHeavensScenarioTests
{
    internal static void Pin(RollPins o)
    {
        o.Pin(Vedrfolnir, Direction.N);
        o.Pin(GrinnauxSide, GrinnauxLanding.VedrfolnirsSide);
        o.Pin(Main, MainTank, WrathMarker.Tether, index: 0);
        o.Pin(Main, OffTank, WrathMarker.Tether, index: 1);
        o.Pin(Main, PhysRangedDps, WrathMarker.SkywardLeap);
        o.Pin(Main, ShieldHealer, WrathMarker.Thunderstruck);
        o.Pin(Main, MeleeDpsA, WrathMarker.Thunderstruck);
        o.Pin(Drops, CasterDps, WrathDrop.Cauterize);
        o.Pin(Drops, MeleeDpsB, WrathDrop.LiquidHeaven);
        o.Pin(AltarFlare, PhysRangedDps, true);
    }

    private static NegativeRun<DsrP5WrathOfTheHeavensScenario> Wrath(PartyRole player, Action<RollPins>? tweak = null)
        => Negative<DsrP5WrathOfTheHeavensScenario>(player)
            .Overrides<RollPins>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    // Far enough south that both Spiral Pierce lines pass either side.
    [Test]
    public void StandingInTwistingDiveDies()
        => Wrath(RegenHealer)
            .TeleportAt(17.0f, to: new(0, 17))
            .ShouldKill(ActionId.TwistingDive, RegenHealer);

    [Test]
    public void StayingPutAfterTwistingDiveDies()
        => Wrath(RegenHealer)
            .FreezeAt(18.4f)
            .ShouldKill(ActionId.Twister, RegenHealer);

    // Clear of every twister itself but within 8y of H1's, which M2 walks into. The throw lands
    // before the twister's own hit.
    [Test]
    public void BystanderNextToSetOffTwisterIsThrownIntoTheWall()
        => Wrath(RegenHealer)
            .TeleportAt(21.0f, to: new(14, -4))
            .MoveBotAt(21.5f, MeleeDpsB, to: new(19.1f, -2.9f))
            .ShouldKill(TheEnvironment, RegenHealer)
            .ShouldKill(ActionId.Twister, MeleeDpsB);

    // Under 40y from the knight, and off the other knight's line.
    [TestCase(MainTank, -4f)]
    [TestCase(OffTank, 4f)]
    public void TetheredStayingNearTheKnightDies(PartyRole tethered, float x)
        => Wrath(tethered)
            .TeleportAt(17.6f, to: new(x, 13))
            .ShouldKill(ActionId.SpiralPierce, tethered);

    [Test]
    public void StandingInSpiralPierceLineDies()
        => Wrath(RegenHealer)
            .TeleportAt(17.6f, to: new(7.2f, -12.5f))
            .ShouldKill(ActionId.SpiralPierce, RegenHealer);

    [Test]
    public void SkywardLeapOnTetheredPlayerDies()
        => Wrath(PhysRangedDps)
            .TeleportAt(17.6f, to: new(-17, -1))
            .ShouldKill(ActionId.SkywardLeap, MainTank);

    // Just north of the stack, out of the OT's reach; M1 stands inside M2's first drop.
    [Test]
    public void BlueMarkerInStackKillsLiquidHeavenTarget()
        => Wrath(PhysRangedDps, o =>
            {
                o.Pin(AltarFlare, PhysRangedDps, false);
                o.Pin(AltarFlare, MainTank, true);
            })
            .TeleportAt(17.6f, to: new(18.5f, -6))
            .TeleportAt(18.6f, to: new(-15.6f, -9))
            .ShouldKill(ActionId.LiquidHeaven, MeleeDpsB, MeleeDpsA);

    // Arrives after the proteans snapshot, so only Liquid Heaven catches the MT.
    [Test]
    public void OuterUnderLiquidHeavenDies()
        => Wrath(MainTank)
            .TeleportAt(24.19f, to: new(6, 10.3f))
            .ShouldKill(ActionId.LiquidHeaven, MainTank);

    [Test]
    public void TwoInOneProteanBothDie()
        => Wrath(RegenHealer)
            .TeleportAt(24.0f, to: new(11.8f, 2.1f))
            .ShouldKill(ActionId.AscalonsMercyRevealedHit, RegenHealer, ShieldHealer);

    [Test]
    public void AltarFlareTargetStayingPutDies()
        => Wrath(PhysRangedDps)
            .FreezeAt(24.2f)
            .ShouldKill(ActionId.AltarFlareHit, PhysRangedDps);

    [Test]
    public void LiquidHeavenTargetStayingPutBurns()
        => Wrath(MeleeDpsB)
            .FreezeAt(25.4f)
            .ShouldDieOfStatus(StatusId.Burns, MeleeDpsB);

    [Test]
    public void CauterizeTargetStayingPutDies()
        => Wrath(CasterDps)
            .FreezeAt(24.25f)
            .ShouldKill(ActionId.Cauterize, CasterDps);

    // The dragons turn to R2 at 24.04; from there both lines cover the whole north half.
    [Test]
    public void BaitingCauterizeOnTheWrongSideKillsTheParty()
        => Wrath(CasterDps)
            .TeleportAt(23.9f, to: new(2, -14))
            .TeleportAt(24.5f, to: new(2, -5))
            .ShouldKill(ActionId.Cauterize, PerRole.All);

    // Off the other dragon's line and clear of Liquid Heaven's puddles.
    [TestCase(ActionId.Cauterize, -16.1f)]
    [TestCase(ActionId.VidofnirCauterize, 16.1f)]
    public void StandingInCauterizeLineDies(uint cauterize, float x)
        => Wrath(RegenHealer)
            .TeleportAt(30.5f, to: new(x, 5.85f))
            .ShouldKill(cauterize, RegenHealer);

    // North of Grinnaux, out of the Thunderstruck players' reach.
    [Test]
    public void OutsideEmptyDimensionDies()
        => Wrath(RegenHealer)
            .TeleportAt(30.9f, to: new(0, -18))
            .ShouldKill(ActionId.EmptyDimension, RegenHealer);

    [Test]
    public void StandingNextToThunderstruckDies()
        => Wrath(RegenHealer)
            .TeleportAt(31.3f, to: new(-3, -11))
            .ShouldKill(ActionId.ChainLightningHit, RegenHealer);

    [Test]
    public void ThunderstruckInTheGroupKillsGroup()
        => Wrath(ShieldHealer)
            .TeleportAt(31.3f, to: new(2, -5))
            .ShouldKill(ActionId.ChainLightningHit, AllBut(ShieldHealer, MeleeDpsA));
}
