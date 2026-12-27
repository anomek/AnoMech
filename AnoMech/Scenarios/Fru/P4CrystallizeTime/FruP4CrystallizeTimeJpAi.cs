using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Scenarios;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeRoutes;
using static AnoMech.Scenarios.Fru.P4CrystallizeTime.FruP4CrystallizeTimeState;

namespace AnoMech.Scenarios.Fru.P4CrystallizeTime;

public sealed class FruP4CrystallizeTimeJpAi : IScenarioAi<FruP4CrystallizeTimeState>
{
    public string Name => "Nukemaru";
    public string Group => "JP";

    private const float RunSpeed = 6f;
    private const float StackTowardSecondLine = 4f;
    private const float KbiForTheFirstHallowedWingsAt = 50f;
    private const float AeroKnockbackEndsAt = 27.45f;
    private const float StopCleansingAt = 41.1f;
    private const float ArrivalMargin = 0.25f;
    private const float SpiritTakerSpreadAt = 44.9f;
    private const float SpiritTakerLandsAt = 48.3f;
    private const float MarkerRadius = 10f;
    private const float FirstPressEarliest = 1f;
    private const float FirstPressLatest = 2f;
    private const float GapBetweenPressesShortest = 0.3f;
    private const float GapBetweenPressesLongest = 1f;

    private static readonly Sign[] EastToWestPuddleMarks = [Sign.Attack1, Sign.Attack2, Sign.Attack3, Sign.Attack4];

    private static readonly CrystallizeTimeAssignment[] EastToWestPuddles =
        [CrystallizeTimeAssignment.IceEast, CrystallizeTimeAssignment.AeroEast, CrystallizeTimeAssignment.AeroWest, CrystallizeTimeAssignment.IceWest];

    private static readonly Dictionary<CrystallizeTimeAssignment, Sign> PuddleMacro = new()
    {
        [CrystallizeTimeAssignment.Darkness] = Sign.Attack1,
        [CrystallizeTimeAssignment.Water] = Sign.Attack2,
        [CrystallizeTimeAssignment.Ice] = Sign.Attack3,
        [CrystallizeTimeAssignment.Eruption] = Sign.Attack4,
    };

    private static readonly PartyRole[] WestToEast =
        [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
         PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer];

    private FruP4CrystallizeTimeState state = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> assignments = new();
    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> puddleTargets = new();
    private readonly HashSet<PartyRole> knockedByAero = [];
    private readonly HashSet<PartyRole> holdingClaw = [];
    private readonly HashSet<PartyRole> holdingFang = [];
    private readonly Dictionary<PartyRole, int> moveOrders = new();
    private float elapsed;

    public void Run(FruP4CrystallizeTimeState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        elapsed = 0f;
        puddleTargets.Clear();
        knockedByAero.Clear();
        holdingClaw.Clear();
        holdingFang.Clear();
        moveOrders.Clear();
        AssignSidesByPriority();
        BluesSelfMarkTheirPuddleInTheOrderTheyPressTheirMacro();

        world.Events.Add(15.5f, () => FollowRoute(state.SlowNorthwest ? PRE_HG_1_NW : PRE_HG_1_NE, arriveBy: 22.7f));
        world.Events.Add(23.3f, () => FollowRoute(state.SlowNorthwest ? POST_HG_1_NW : POST_HG_1_NE, arriveBy: 25.9f));
        world.Events.Add(25.9f, RememberWhoAeroKnocksBack);
        world.Events.Add(26f, () => FollowRoute(PUDDLE_DODGE));
        world.Events.Add(26.7f, () => FollowRoute(state.SlowNorthwest ? POST_KB_NW : POST_KB_NE, arriveBy: 28.2f));
        world.Events.Add(28.5f, () => FollowRoute(state.SlowNorthwest ? POST_HG_2_NW : POST_HG_2_NE, arriveBy: 28.8f));
        world.Events.Add(29.8f, () => FollowRoute(state.East ? POST_UD_E : POST_UD_W, arriveBy: 31.5f));
        world.Events.Add(31.5f, () => FollowRoute(state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W, arriveBy: 32f));
        world.Events.Add(33.6f, () => FollowRoute(state.East ? POST_HG_3_E : POST_HG_3_W, arriveBy: 34.1f));
        world.Events.Add(34.6f, () => FollowRoute(state.East ? POST_EXA_2_E : POST_EXA_2_W, arriveBy: 36.1f));
        world.Events.Add(36.5f, () => FollowRoute(state.Corner switch
        {
            CrystallizeCorner.NW => POST_EXA_3_NW,
            CrystallizeCorner.NE => POST_EXA_3_NE,
            CrystallizeCorner.SE => POST_EXA_3_SE,
            _ => POST_EXA_3_SW,
        }, arriveBy: 38.1f));
        world.Events.Add(38.9f, () => FollowRoute(state.Corner switch
        {
            CrystallizeCorner.NW => POST_EXA_4_NW,
            CrystallizeCorner.NE => POST_EXA_4_NE,
            CrystallizeCorner.SE => POST_EXA_4_SE,
            _ => POST_EXA_4_SW,
        }, arriveBy: 40.5f));
        world.Events.Add(StopCleansingAt, world.Party.ClearMarks);
        world.Events.Add(StopCleansingAt, () => MoveEveryBot(TanksInTheirSpreadCornersOthersStackedJustTowardTheSecondLine, arriveBy: 42.5f));
        world.Events.Add(SpiritTakerSpreadAt, () => MoveEveryBot(SpiritTakerMarkerSpread, arriveBy: SpiritTakerLandsAt));
        new AiManager(world).Kbi(KbiForTheFirstHallowedWingsAt);
        world.Events.Add(61.7f, () => MoveEveryBot(SevenToOneAkhMornWithTheOffTankSolo, arriveBy: 68.9f));
    }

    public void Tick(FruP4CrystallizeTimeState stateParam, SimWorld worldParam, float delta)
    {
        elapsed += delta;
        foreach (var bot in Bots())
        {
            var role = ((ISimPartyMember)bot).Role;
            ReactToClawCaught(bot, role);
            ReactToFangCleansed(bot, role);
        }
        ChasePuddles();
    }

    private void AssignSidesByPriority()
    {
        assignments.Clear();
        foreach (var role in Enum.GetValues<PartyRole>())
            assignments[role] = state.Debuff(role) switch
            {
                CrystallizeDebuff.RedAero => IsWestOfPair(role) ? CrystallizeTimeAssignment.AeroWest : CrystallizeTimeAssignment.AeroEast,
                CrystallizeDebuff.RedIce => IsWestOfPair(role) ? CrystallizeTimeAssignment.IceWest : CrystallizeTimeAssignment.IceEast,
                CrystallizeDebuff.BlueEruption => CrystallizeTimeAssignment.Eruption,
                CrystallizeDebuff.BlueIce => CrystallizeTimeAssignment.Ice,
                CrystallizeDebuff.BlueDarkness => CrystallizeTimeAssignment.Darkness,
                _ => CrystallizeTimeAssignment.Water,
            };
    }

    private void BluesSelfMarkTheirPuddleInTheOrderTheyPressTheirMacro()
    {
        var reactions = world.Stream("crystallize-self-marks");
        var pressedAfter = Between(reactions, FirstPressEarliest, FirstPressLatest);
        foreach (var role in reactions.Shuffle(Enum.GetValues<PartyRole>()).Where(r => !IsRed(state.Debuff(r))))
        {
            world.Events.Add(DebuffsAt + pressedAfter, () =>
            {
                if (world.Party.Get(role) is { } member && member.IsAlive() && world.Party.IsBotDriven(member))
                    MarkSelfForPuddle(member, PuddleMacro[assignments[role]]);
            });
            pressedAfter += Between(reactions, GapBetweenPressesShortest, GapBetweenPressesLongest);
        }
    }

    private static float Between(Rng rng, float shortest, float longest) => shortest + rng.NextSingle() * (longest - shortest);

    private Sign? MarkSelfForPuddle(SimCharacter bot, Sign preferred)
    {
        var sign = world.Party.IsMarked(preferred) ? LowestFreePuddleMark() : preferred;
        if (sign is { } claimed) world.Party.Mark(claimed, bot);
        return sign;
    }

    private Sign? LowestFreePuddleMark() => EastToWestPuddleMarks.Where(s => !world.Party.IsMarked(s)).Cast<Sign?>().FirstOrDefault();

    private CrystallizeTimeAssignment PuddleOfOwnMarkReclaimingOneIfBumped(SimCharacter bot, PartyRole role, CrystallizeTimeAssignment routed)
    {
        var mark = PuddleMarkOf(bot) ?? MarkSelfForPuddle(bot, PuddleMacro[assignments[role]]);
        return mark is { } sign ? EastToWestPuddles[Array.IndexOf(EastToWestPuddleMarks, sign)] : routed;
    }

    private Sign? PuddleMarkOf(SimCharacter member)
        => world.Party.MarkOf(member) is { } sign && EastToWestPuddleMarks.Contains(sign) ? sign : null;

    private bool IsWestOfPair(PartyRole role) => WestToEast.First(r => state.Debuff(r) == state.Debuff(role)) == role;

    private PartyRole RoleOf(CrystallizeTimeAssignment assignment) => assignments.First(a => a.Value == assignment).Key;

    private IEnumerable<SimCharacter> Bots() => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

    private void FollowRoute(IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> route, float? arriveBy = null)
    {
        foreach (var (assignment, destination) in route)
        {
            var role = RoleOf(assignment);
            puddleTargets.Remove(role);
            if (world.Party.Get(role) is not { } bot || !bot.IsAlive() || !world.Party.IsBotDriven(bot)) continue;
            if (destination.Puddle is { } source)
            {
                CancelPendingMove(role);
                puddleTargets[role] = source;
            }
            else
            {
                var leaveNoSoonerThan = knockedByAero.Contains(role) ? AeroKnockbackEndsAt : 0f;
                MoveLeavingAsLateAsPossible(bot, role, destination.Position, arriveBy, leaveNoSoonerThan);
            }
        }
    }

    private void MoveEveryBot(Func<PartyRole, Vector3> spot, float arriveBy)
    {
        puddleTargets.Clear();
        foreach (var bot in Bots())
        {
            var role = ((ISimPartyMember)bot).Role;
            MoveLeavingAsLateAsPossible(bot, role, spot(role), arriveBy);
        }
    }

    private void MoveLeavingAsLateAsPossible(SimCharacter bot, PartyRole role, Vector3 destination, float? arriveBy, float leaveNoSoonerThan = 0f)
    {
        var walk = Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(destination.X, destination.Z)) / RunSpeed;
        var leaveAt = MathF.Max(leaveNoSoonerThan, arriveBy is { } deadline ? deadline - ArrivalMargin - walk : 0f);
        var order = CancelPendingMove(role);
        if (leaveAt <= elapsed)
        {
            bot.MoveTo(destination, RunSpeed);
            return;
        }
        world.Events.Add(leaveAt - elapsed, () =>
        {
            if (moveOrders[role] == order && bot.IsAlive()) bot.MoveTo(destination, RunSpeed);
        });
    }

    private void MoveNow(SimCharacter bot, PartyRole role, Vector3 destination)
    {
        CancelPendingMove(role);
        bot.MoveTo(destination, RunSpeed);
    }

    private int CancelPendingMove(PartyRole role) => moveOrders[role] = moveOrders.GetValueOrDefault(role) + 1;

    private void RememberWhoAeroKnocksBack()
    {
        var aeros = state.Holders(CrystallizeDebuff.RedAero).Select(world.Party.Get).OfType<SimCharacter>().ToList();
        foreach (var member in world.Party.ActiveMembers())
            if (member is ISimPartyMember slot && aeros.Any(a => a != member && Vector3.Distance(a.Position, member.Position) <= 15f))
                knockedByAero.Add(slot.Role);
    }

    private void ReactToClawCaught(SimCharacter bot, PartyRole role)
    {
        var holds = bot.HasStatus(StatusId.Wyrmclaw);
        if (holds) { holdingClaw.Add(role); return; }
        if (!holdingClaw.Remove(role) || state.Debuff(role) != CrystallizeDebuff.RedAero) return;
        var escape = state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W;
        MoveNow(bot, role, escape[assignments[role]].Position);
    }

    private void ReactToFangCleansed(SimCharacter bot, PartyRole role)
    {
        var holds = bot.HasStatus(StatusId.Wyrmfang);
        if (holds) { holdingFang.Add(role); return; }
        if (!holdingFang.Remove(role) || elapsed >= StopCleansingAt) return;
        puddleTargets.Remove(role);
        if (AfterCleanse.TryGetValue(assignments[role], out var next)) MoveNow(bot, role, next.Position);
    }

    private IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> AfterCleanse => state.Corner switch
    {
        CrystallizeCorner.NW => POST_SOAK_TARGET_NW,
        CrystallizeCorner.NE => POST_SOAK_TARGET_NE,
        CrystallizeCorner.SE => POST_SOAK_TARGET_SE,
        _ => POST_SOAK_TARGET_SW,
    };

    private void ChasePuddles()
    {
        foreach (var (role, source) in puddleTargets)
            if (world.Party.Get(role) is { } bot && bot.IsAlive()
                && state.DragonPuddles.TryGetValue(RoleOf(PuddleOfOwnMarkReclaimingOneIfBumped(bot, role, source)), out var puddle))
                bot.MoveTo(puddle, RunSpeed);
    }

    private Vector3 TanksInTheirSpreadCornersOthersStackedJustTowardTheSecondLine(PartyRole role)
        => role.IsTank() ? SpiritTakerMarkerSpread(role) : new Vector3(0, 0, (state.North ? -1 : 1) * StackTowardSecondLine);

    private static Vector3 SevenToOneAkhMornWithTheOffTankSolo(PartyRole role) => role == PartyRole.OffTank ? new Vector3(9.3f, 0, 0) : Vector3.Zero;

    private Vector3 SpiritTakerMarkerSpread(PartyRole role)
    {
        var relativeNorthOctant = role switch
        {
            PartyRole.MainTank => -0.7f,
            PartyRole.OffTank => 0.7f,
            PartyRole.PhysRangedDps => -1f,
            PartyRole.CasterDps => 1f,
            PartyRole.RegenHealer => -2f,
            PartyRole.ShieldHealer => 2f,
            PartyRole.MeleeDpsA => -3f,
            _ => 3f,
        };
        var radius = role.IsTank() ? 17.6f : MarkerRadius;
        var octant = relativeNorthOctant + (state.North ? 0 : 4);
        var angle = octant * MathF.PI / 4;
        return new Vector3(MathF.Sin(angle), 0, -MathF.Cos(angle)) * radius;
    }
}
