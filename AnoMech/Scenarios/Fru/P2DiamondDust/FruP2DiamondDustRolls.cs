using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Scenarios;
using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustRolls;
using static AnoMech.Scenarios.Fru.P2DiamondDust.FruP2DiamondDustScenario;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.Fru.P2DiamondDust;

public sealed record DiamondDustKick(string Label, EnemyAction Action, uint VoiceLine) : IRollValue
{
    public static readonly DiamondDustKick Axe = new("Axe (out)", Actions.AxeKick, VoiceLineId.AxeKick);
    public static readonly DiamondDustKick Scythe = new("Scythe (in)", Actions.ScytheKick, VoiceLineId.ScytheKick);
}

public sealed record DiamondDustTwin(EnemyAction First, EnemyAction Second, uint VoiceLine)
{
    public static readonly DiamondDustTwin Stillness = new(Actions.TwinStillnessFirst, Actions.TwinStillnessSecond, VoiceLineId.TwinStillness);
    public static readonly DiamondDustTwin Silence = new(Actions.TwinSilenceFirst, Actions.TwinSilenceSecond, VoiceLineId.TwinSilence);
}

public sealed class FruP2DiamondDustRolls : RollsDefinition<FruP2DiamondDustRolls>
{
    public static readonly Roll<DiamondDustKick> Kick = Roll.AnyOf<DiamondDustKick>().Ui("Opening kick");

    public static readonly Roll<DiamondDustTwin> Twin = Roll.AnyOf<DiamondDustTwin>().Ui("Twin");

    public static readonly Roll<RoleGroup> FrigidStones = Roll.SupportsOrDps().Ui("Frigid Stone");

    public static readonly Roll<Direction> FirstIcicle = Roll.AnyDirectionPair().Ui("First icicles");

    public static readonly Roll<Direction> Mirror = Roll.AnyDirection().Ui("Mirror");

    public static readonly Roll<Direction> Gaze = Roll.AnyDirection().Ui("Gaze");
}

public static class FruP2DiamondDustRollsExtensions
{
    extension(Rolls<FruP2DiamondDustRolls> rolls)
    {
        public DiamondDustKick Kick => rolls.Get(Kick);
        public DiamondDustTwin Twin => rolls.Get(Twin);
        public RoleGroup FrigidStones => rolls.Get(FrigidStones);
        public Direction FirstIcicle => rolls.Get(FirstIcicle);
        public Direction Mirror => rolls.Get(Mirror);
        public Direction Gaze => rolls.Get(Gaze);

        public Vector3 MirrorPosition => Point(rolls.Mirror.Index(), 10);
        public Vector3 GazePosition => Point(rolls.Gaze.Index(), 20);

        public IEnumerable<Vector3> Icicles(int wave)
        {
            int[] offsets = wave == 0 ? [0, 4] : wave == 1 ? [1, 3, 5, 7] : [2, 6];
            var first = rolls.FirstIcicle.Index();
            return offsets.Select(offset => Point(first + offset, 16));
        }
    }
}
