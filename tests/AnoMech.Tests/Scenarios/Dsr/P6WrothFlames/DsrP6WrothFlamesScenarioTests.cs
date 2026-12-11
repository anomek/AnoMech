using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;
using StatusId = AnoMech.Scenarios.Dsr.DsrConstants.StatusId;

namespace AnoMech.Tests;

// Pinned: second orbs NW (third SE, so the stack walks the south edge), Hot Tail, Hraesvelgr down
// the east lane from the south, Atonement on M1. Spreading on RH M1 R C (Attack1-4), Entangled on MT (Bind1) and SH
// (Ignore1), nothing on OT (Bind2) and M2 (Ignore2).
//
//   14.70  Stack at (-20.5,15); Akh Morn snapshots 14.97, its fire drops under the target 16.24.
//   15.05  Cauterize (east lane) and 18.25 / 20.23 / 23.24 the three orb waves snapshot.
//   16.45  Stack steps to (-13,15); 18.08 to (-5.6,13.6); 19.65 sprints to (0.4,9.1); 21.18 to (0.4,1.6).
//          Hits 16.91, 18.48, 20.01; fires drop 16.24, 17.88, 19.45, 20.98 under the stack and
//          burn 6y from 1.8s after dropping until they fade 13.87s after.
//   27.40  Hot Tail spots: RH (-20,-13) M1 (-13,-19.5) R (-5,-19.5) C (-3,-11), MT+OT (17,-11),
//          SH+M2 (6,-12). Hot Tail snapshots 27.84, the flames go off 29.04.
//   32.60  MT and OT in the middle; the Vow passes 32.99.
public class DsrP6WrothFlamesScenarioTests
{
    internal static void Pin(DsrP6WrothFlamesStateOverrides o)
    {
        o.SecondWave = Direction.NW;
        o.HotWing = false;
        o.CauterizeFromNorth = false;
        o.CauterizeLane = 1;
        o.Atonement = MeleeDpsA;
        foreach (var role in PerRole.All)
            o.Flame[role] = role switch
            {
                RegenHealer or MeleeDpsA or PhysRangedDps or CasterDps => WrothFlame.Spreading,
                MainTank or ShieldHealer => WrothFlame.Entangled,
                _ => WrothFlame.None,
            };
    }

    private static NegativeRun<DsrP6WrothFlamesScenario> WrothFlames(PartyRole player, Action<DsrP6WrothFlamesStateOverrides>? tweak = null)
        => Negative<DsrP6WrothFlamesScenario>(player)
            .Overrides<DsrP6WrothFlamesStateOverrides>(o =>
            {
                Pin(o);
                tweak?.Invoke(o);
            });

    // Right after Akh Morn's first snapshot, so the stack it leaves isn't short yet. On the west
    // lane the stack opens on the east edge instead.
    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1)]
    public void StandingInCauterizeDies(int lane)
        => WrothFlames(CasterDps, o => o.CauterizeLane = lane)
            .TeleportAt(15.0f, to: new(11 * lane, 15))
            .ShouldKill(ActionId.HraesvelgrCauterize, CasterDps);

    [Test]
    public void StandingInTheMiddleThroughTheFirstOrbsDies()
        => WrothFlames(CasterDps)
            .TeleportAt(17.5f, to: new(0, 0))
            .ShouldKill(ActionId.FlameBlast, CasterDps);

    [Test]
    public void StayingWestThroughTheSecondOrbsDies()
        => WrothFlames(CasterDps)
            .TeleportAt(20.05f, to: new(-6, 7))
            .ShouldKill(ActionId.FlameBlast, CasterDps);

    [Test]
    public void StayingEastThroughTheThirdOrbsDies()
        => WrothFlames(CasterDps)
            .TeleportAt(23.0f, to: new(12, 6))
            .ShouldKill(ActionId.FlameBlast, CasterDps);

    [Test]
    public void StandingStillOnAnAkhMornFireDies()
        => WrothFlames(CasterDps)
            .FreezeAt(16.0f)
            .ShouldDieOfStatus(StatusId.Bleeding, CasterDps);

    // The target decides which side is "the stack"; either way it's short.
    [Test]
    public void AkhMornStackShortKills()
        => WrothFlames(CasterDps)
            .TeleportAt(14.8f, to: new(-20, -15))
            .ShouldKillSomeone(ActionId.AkhMorn);

    [TestCase(false, -2f, 0f, ActionId.HotTailHit)]
    [TestCase(true, 10f, 14f, ActionId.HotWingHit)]
    public void StayingInTheBurningBandDies(bool hotWing, float x, float z, uint hit)
        => WrothFlames(CasterDps, o => o.HotWing = hotWing)
            .TeleportAt(27.0f, to: new(x, z))
            .ShouldKill(hit, CasterDps);

    [Test]
    public void OverlappingTwoSpreadsKillsBoth()
        => WrothFlames(RegenHealer)
            .TeleportAt(28.8f, to: new(-13, -19.5f))
            .ShouldKill(ActionId.SpreadingFlames, RegenHealer, MeleeDpsA);

    // SH dies to their own flame in the same frame.
    [Test]
    public void EntangledAloneSetsOffPyre()
        => WrothFlames(ShieldHealer)
            .TeleportAt(28.8f, to: new(-18, -2))
            .ShouldKill(ActionId.EntangledPyre, AllBut(ShieldHealer));

    [Test]
    public void ThreeInEntangledKillsAll()
        => WrothFlames(ShieldHealer)
            .TeleportAt(28.8f, to: new(17, -11))
            .ShouldKill(ActionId.EntangledFlames, MainTank, OffTank, ShieldHealer);

    // Still inside Akh Morn's third stack, which snapshots before the cross lands.
    [Test]
    public void EntangledHolderDyingSetsOffPyre()
        => WrothFlames(ShieldHealer)
            .TeleportAt(18.0f, to: new(-8.5f, 15))
            .ShouldKill(ActionId.FlameBlast, ShieldHealer)
            .ShouldKill(ActionId.EntangledPyre, AllBut(ShieldHealer));

    [Test]
    public void MortalVowWithNobodyNearFails()
        => WrothFlames(MainTank)
            .TeleportAt(32.0f, to: new(-15, -5))
            .ShouldFail();

    [Test]
    public void SecondPlayerInMortalVowFails()
        => WrothFlames(CasterDps)
            .TeleportAt(32.5f, to: new(2, 0))
            .ShouldFail();

    // OT steps away, leaving only M1, whom the Vow passes over for their Atonement.
    [Test]
    public void OnlyAnAtonementHolderNearMortalVowFails()
        => WrothFlames(MeleeDpsA)
            .MoveBotAt(32.0f, OffTank, to: new(-15, -5))
            .TeleportAt(32.5f, to: new(1, 0))
            .ShouldFail();
}
