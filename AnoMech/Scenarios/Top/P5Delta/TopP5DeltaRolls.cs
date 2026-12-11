using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Core.Scenarios.Rolls.Relation;
using static AnoMech.Scenarios.Top.P5Delta.DeltaTether;
using static AnoMech.Scenarios.Top.P5Delta.HelloWorldDebuff;
using static AnoMech.Scenarios.Top.P5Delta.RocketPunchColor;
using static AnoMech.Scenarios.Top.P5Delta.TopP5DeltaRolls;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P5Delta;

public sealed record Side(
    uint DeltaOversampledWaveCannonActionId,
    uint SwivelCannonActionId,
    ushort MonitorDebuffId,
    int Mul,
    uint ArmUnitId,
    uint ArmUnitNameId,
    uint ArmUnitLayoutId,
    ushort ArmUnitWarpStartTimelineId,
    ushort ArmUnitWarpEndTimelineId)
{
    public static readonly Side Right = new(ActionId.OversampledWaveCannonRight, ActionId.SwivelCannonR, StatusId.PlayerMonitorRight,  -1, BNpcBaseId.RightArmUnit, BNpcNameId.RightArmUnit, BNpcLayoutId.RightArmUnit, ActionTimelineId.WarpStart, ActionTimelineId.WarpEnd);
    public static readonly Side Left = new(ActionId.OversampledWaveCannonLeft, ActionId.SwivelCannonL, StatusId.PlayerMonitorLeft, 1, BNpcBaseId.LeftArmUnit, BNpcNameId.LeftArmUnit, BNpcLayoutId.LeftArmUnit, ActionTimelineId.WarpStart2, ActionTimelineId.WarpEnd2);
}

// Which way an arm unit's Hyper Pulse turns; independent of whether it is a Left or Right Arm Unit.
public sealed record ArmRotation(int Mul, uint LockonId)
{
    public static readonly ArmRotation Clockwise = new(-1, TopConstants.LockonId.RotateCw);
    public static readonly ArmRotation CounterClockwise = new(1, TopConstants.LockonId.RotateCcw);
}

public sealed record NorthSouth(float Mul, byte EffectIndex)
{
    public static readonly NorthSouth North = new(1, 1);
    public static readonly NorthSouth South = new(-1, 5);
}

// Each pair of copies is one tether; the AI calls the two pairs of a colour inner and outer.
public sealed record DeltaTether(string Label) : IRollValue
{
    public static readonly DeltaTether CloseInner = new("Close inner");
    public static readonly DeltaTether CloseOuter = new("Close outer");
    public static readonly DeltaTether FarInner = new("Far inner");
    public static readonly DeltaTether FarOuter = new("Far outer");
}

public sealed record HelloWorldDebuff(string Label) : IRollValue
{
    public static readonly HelloWorldDebuff NearWorld = new("Near");
    public static readonly HelloWorldDebuff DistantWorld = new("Far");
}

public sealed record RocketPunchColor(uint BNpcBaseId, uint LayoutId)
{
    public static readonly RocketPunchColor Yellow = new(TopConstants.BNpcBaseId.RocketPunchYellow, BNpcLayoutId.RocketPunchYellow);
    public static readonly RocketPunchColor Blue = new(TopConstants.BNpcBaseId.RocketPunchBlue, BNpcLayoutId.RocketPunchBlue);
}

// Whom a player wants Beyond Defense on: of the two nearest Omega, the higher priority takes it.
public sealed record BeyondDefenceWish(string Label, int Priority) : IRollValue
{
    public const int AutoPriority = 1;

    public static readonly BeyondDefenceWish Force = new("Force", 2);
    public static readonly BeyondDefenceWish Avoid = new("Avoid", 0);
}

public sealed class TopP5DeltaRolls : RollsDefinition<TopP5DeltaRolls>
{
    public static readonly Roll<NorthSouth> EyeSpawn = Roll.AnyOf<NorthSouth>().Ui("Eye spawn");

    public static readonly Roll<Side> SwivelCannonSide = Roll.AnyOf<Side>().Ui("Swivel Cannon");

    public static readonly Roll<Side> OmegaMonitorSide = Roll.AnyOf<Side>();

    public static readonly Roll<Side> PlayerMonitorSide = Roll.AnyOf<Side>();

    public static readonly Roll<IReadOnlyList<ArmRotation>> ArmRotations = Roll.Repeat(6, Roll.AnyOf<ArmRotation>());

    public static readonly Roll<IReadOnlyList<Side>> ArmHandedness =
        Roll.Shuffle(Side.Left, Side.Left, Side.Left, Side.Right, Side.Right, Side.Right);

    public static readonly Assignment<DeltaTether> Tethers = Roll
        .Assign(CloseInner, CloseInner, CloseOuter, CloseOuter, FarInner, FarInner, FarOuter, FarOuter)
        .Ui("Tether");

    public static readonly Assignment<Picked> Monitor = Roll
        .PickRoles(1)
        .Among(Tethers, CloseInner, CloseOuter)
        .Ui("Monitor");

    public static readonly Assignment<HelloWorldDebuff> HelloWorlds = Roll
        .Assign(NearWorld, DistantWorld)
        .Among(Tethers, CloseInner, CloseOuter)
        .Ui("Hello World");

    public static readonly PlayerSetting<BeyondDefenceWish> BeyondDefence = Roll
        .PlayerSetting<BeyondDefenceWish>()
        .Ui("Beyond Defence");

    public static readonly Assignment<RocketPunchColor> Fists = Roll
        .Assign(
            (Yellow, Among(Tethers, CloseInner, CloseOuter)),
            (Yellow, Among(Tethers, CloseInner, CloseOuter)),
            (Blue, Among(Tethers, CloseInner, CloseOuter)),
            (Blue, Among(Tethers, CloseInner, CloseOuter)),
            (Yellow, Among(Tethers, FarInner, FarOuter)),
            (Yellow, Among(Tethers, FarInner, FarOuter)),
            (Blue, Among(Tethers, FarInner, FarOuter)),
            (Blue, Among(Tethers, FarInner, FarOuter)));
}

public static class TopP5DeltaRollsExtensions
{
    extension(Rolls<TopP5DeltaRolls> rolls)
    {
        public NorthSouth EyeSpawn => rolls.Get(EyeSpawn);
        public Side SwivelCannonSide => rolls.Get(SwivelCannonSide);
        public Side OmegaMonitorSide => rolls.Get(OmegaMonitorSide);
        public Side PlayerMonitorSide => rolls.Get(PlayerMonitorSide);
        public IReadOnlyList<ArmRotation> ArmRotations => rolls.Get(ArmRotations);
        public IReadOnlyList<Side> ArmHandedness => rolls.Get(ArmHandedness);
        public Assigned<DeltaTether> Tethers => rolls.Get(Tethers);
        public Assigned<Picked> Monitor => rolls.Get(Monitor);
        public Assigned<HelloWorldDebuff> HelloWorlds => rolls.Get(HelloWorlds);
        public PlayerSettings<BeyondDefenceWish> BeyondDefence => rolls.Get(BeyondDefence);
        public Assigned<RocketPunchColor> Fists => rolls.Get(Fists);

        // Tether slots in pairs: 0-1 close inner, 2-3 close outer, 4-5 far inner, 6-7 far outer.
        public IReadOnlyList<PartyRole> TetherOrder
            => new[] { DeltaTether.CloseInner, DeltaTether.CloseOuter, DeltaTether.FarInner, DeltaTether.FarOuter }
               .SelectMany(rolls.Tethers.Holders).ToList();

        public IReadOnlyList<RocketPunchColor> FistColors
            => rolls.TetherOrder.Select(role => rolls.Fists.TryGet(role, out var color) ? color : RocketPunchColor.Yellow).ToList();

        public PartyRole PlayerMonitorRole => rolls.Monitor.Holder();
        public int PlayerMonitorIndex => rolls.TetherOrder.ToList().IndexOf(rolls.PlayerMonitorRole);
        public PartyRole NearWorldRole => rolls.HelloWorlds.Holder(HelloWorldDebuff.NearWorld);
        public PartyRole FarWorldRole => rolls.HelloWorlds.Holder(HelloWorldDebuff.DistantWorld);
        public int NearWorldTetherIndex => rolls.TetherOrder.ToList().IndexOf(rolls.NearWorldRole);
        public int FarWorldTetherIndex => rolls.TetherOrder.ToList().IndexOf(rolls.FarWorldRole);
    }
}
