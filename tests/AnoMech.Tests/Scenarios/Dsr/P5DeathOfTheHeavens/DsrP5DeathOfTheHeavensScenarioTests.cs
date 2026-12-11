using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using AnoMech.Scenarios;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using static AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens.DsrP5DeathOfTheHeavensRolls;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Dsr.DsrConstants.ActionId;

namespace AnoMech.Tests;

// Every roll is pinned: Darkscale and Thordan south, Guerrique north, the eye straight across from
// Thordan, Doom on RH SH R C.
//
//   23.10  Twisting Dive; the party holds its storm spread until 23.2, then walks in.
//   23.75  Twisters take everyone's spot: MT (-10.0,12.3) OT (10.3,12.6) RH (-9.5,0) SH (9.5,0.1)
//          M1 (-17.4,2.8) M2 (17.3,2.8) R (-9.6,-13.5) C (9.6,-13.2); C stood at (11.7,-15.4) before.
//   24.37  They show, live until 28.13; by then everyone is ~3.5y off theirs.
//
// Times are when a hit snapshots; deaths follow by each action's damage delay. A run pauses 5s
// after its first death.
public class DsrP5DeathOfTheHeavensScenarioTests
{
    internal static void Pin(RollPins o)
    {
        o.Pin(Darkscale, Direction.S);
        o.Pin(GuerriqueSide, GuerriqueLanding.FarSide);
        o.Pin(Thordan, Direction.S);
        o.Pin(EyeOffset, EyeLanding.AcrossThordan);
        foreach (var role in PerRole.All)
            o.Pin(Doom, role, role is RegenHealer or ShieldHealer or PhysRangedDps or CasterDps);
    }

    private static NegativeRun<DsrP5DeathOfTheHeavensScenario> DeathOfTheHeavens(PartyRole player)
        => Negative<DsrP5DeathOfTheHeavensScenario>(player)
            .Overrides<RollPins>(Pin);

    [Test]
    public void StandingStillThroughTwistingDiveDies()
        => DeathOfTheHeavens(CasterDps)
            .FreezeAt(23f)
            .ShouldKill(ActionId.Twister, CasterDps);

    // M1's twister, which M1 has walked 4y off by then: M1 is only thrown.
    [Test]
    public void WalkingIntoATeammatesTwisterDies()
        => DeathOfTheHeavens(CasterDps)
            .TeleportAt(24.6f, to: new(-17.4f, 2.8f))
            .ShouldKill(ActionId.Twister, CasterDps);
}
