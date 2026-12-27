using System.Collections.Generic;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Scenarios.Top.P5Omega.HelloWorldSlot;
using static AnoMech.Scenarios.Top.P5Omega.TopP5OmegaRolls;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.Top.P5Omega;

public sealed record MonitorSide(int Mul, uint ActionId)
{
    public static readonly MonitorSide Left = new(1, TopConstants.ActionId.OversampledWaveCannonLeft);
    public static readonly MonitorSide Right = new(-1, TopConstants.ActionId.OversampledWaveCannonRight);
}

public sealed record CloneTurn(int Steps)
{
    public static readonly CloneTurn Clockwise = new(2);
    public static readonly CloneTurn CounterClockwise = new(-2);
}

// Which of the first F/M forms the second pair changes; never neither.
public sealed record FormChange(string Label, bool F, bool M) : IRollValue
{
    public static readonly FormChange OnlyF = new("F changes", true, false);
    public static readonly FormChange OnlyM = new("M changes", false, true);
    public static readonly FormChange Both = new("Both change", true, true);
}

public sealed record DiffuseWaveCannonOrder(string Label, uint FirstActionId, uint RepeatActionId, bool FrontFirst) : IRollValue
{
    public static readonly DiffuseWaveCannonOrder Horizontal =
        new("Horizontal", ActionId.OmegaDiffuseWaveCannonSides, ActionId.OmegaDiffuseWaveCannonRepeatFront, false);
    public static readonly DiffuseWaveCannonOrder Vertical =
        new("Vertical", ActionId.OmegaDiffuseWaveCannonFront, ActionId.OmegaDiffuseWaveCannonRepeatSides, true);
}

public sealed record HelloWorldSlot(string Label, bool First, bool Near) : IRollValue
{
    public static readonly HelloWorldSlot FirstNear = new("First Near", true, true);
    public static readonly HelloWorldSlot FirstFar = new("First Far", true, false);
    public static readonly HelloWorldSlot SecondNear = new("Second Near", false, true);
    public static readonly HelloWorldSlot SecondFar = new("Second Far", false, false);

    public ushort WorldStatus => Near ? StatusId.HelloNearWorld : StatusId.HelloDistantWorld;
    public ushort LineStatus => First ? StatusId.FirstInLine : StatusId.SecondInLine;
}

public sealed class TopP5OmegaRolls : RollsDefinition<TopP5OmegaRolls>
{
    public static readonly Roll<Direction> FirstClones = Roll.AnyIntercardinal();

    public static readonly Roll<CloneTurn> SecondClonesTurn = Roll.AnyOf<CloneTurn>();

    public static readonly Roll<OmegaAttack> FirstF = Roll.OneOf(OmegaAttack.Legs, OmegaAttack.Staff).Ui("First F attack");

    public static readonly Roll<OmegaAttack> FirstM = Roll.OneOf(OmegaAttack.Sword, OmegaAttack.Shield).Ui("First M attack");

    public static readonly Roll<FormChange> SecondForms = Roll.AnyOf<FormChange>().Ui("Second attacks");

    public static readonly Roll<DiffuseWaveCannonOrder> WaveCannon = Roll.AnyOf<DiffuseWaveCannonOrder>().Ui("Diffuse Wave Cannon");

    public static readonly Roll<MonitorSide> Monitors = Roll.AnyOf<MonitorSide>().Ui("Monitor side");

    public static readonly Roll<Direction> BeetleSpawn = Roll.AnyCardinal().Ui("Beetle spawn");

    public static readonly Assignment<HelloWorldSlot> HelloWorlds = Roll
        .Assign(FirstNear, FirstFar, SecondNear, SecondFar)
        .Ui("Hello World");

    public static readonly Assignment<Picked> ExtraDynamis = Roll.PickRoles(4).Ui("Extra dynamis");

    // Who starts with the two passable Blaster tethers.
    public static readonly Assignment<Picked> BlasterTethers = Roll.PickRoles(2);

    // only for AI, exception to rule that AI code should not leak to main scenario
    // helps AI randomly assign roles for mechanics
    public static readonly Roll<IReadOnlyList<PartyRole>> FirstHW = Roll.Shuffle(PerRole.All);
    public static readonly Roll<IReadOnlyList<PartyRole>> SecondHW = Roll.Shuffle(PerRole.All);
}

public static class TopP5OmegaRollsExtensions
{
    extension(Rolls<TopP5OmegaRolls> rolls)
    {
        public Direction FirstClones => rolls.Get(FirstClones);
        public CloneTurn SecondClonesTurn => rolls.Get(SecondClonesTurn);
        public OmegaAttack FirstF => rolls.Get(FirstF);
        public OmegaAttack FirstM => rolls.Get(FirstM);
        public FormChange SecondForms => rolls.Get(SecondForms);
        public DiffuseWaveCannonOrder WaveCannon => rolls.Get(WaveCannon);
        public MonitorSide Monitors => rolls.Get(Monitors);
        public Direction BeetleSpawn => rolls.Get(BeetleSpawn);
        public Assigned<HelloWorldSlot> HelloWorlds => rolls.Get(HelloWorlds);
        public Assigned<Picked> ExtraDynamis => rolls.Get(ExtraDynamis);
        public Assigned<Picked> BlasterTethers => rolls.Get(BlasterTethers);
        public IReadOnlyList<PartyRole> FirstHW => rolls.Get(FirstHW);
        public IReadOnlyList<PartyRole> SecondHW => rolls.Get(SecondHW);

        // F, M, F, M: the first pair from FirstClones and opposite it, the second turned from it.
        public IReadOnlyList<Direction> AttackDirections
        {
            get
            {
                var second = rolls.FirstClones.Rotate(rolls.SecondClonesTurn.Steps);
                return [rolls.FirstClones, rolls.FirstClones.Flip(), second, second.Flip()];
            }
        }

        public IReadOnlyList<OmegaAttack> OmegaAttacks =>
        [
            rolls.FirstF, rolls.FirstM,
            rolls.SecondForms.F ? OtherF(rolls.FirstF) : rolls.FirstF,
            rolls.SecondForms.M ? OtherM(rolls.FirstM) : rolls.FirstM,
        ];
    }

    private static OmegaAttack OtherF(OmegaAttack f) => f == OmegaAttack.Legs ? OmegaAttack.Staff : OmegaAttack.Legs;
    private static OmegaAttack OtherM(OmegaAttack m) => m == OmegaAttack.Sword ? OmegaAttack.Shield : OmegaAttack.Sword;
}
