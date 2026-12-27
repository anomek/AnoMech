using AnoMech.Core.Scenarios.Rolls;
using static AnoMech.Scenarios.Top.P6WaveCannon2.ProteanWave;
using static AnoMech.Scenarios.Top.P6WaveCannon2.TopP6WaveCannon2Rolls;

namespace AnoMech.Scenarios.Top.P6WaveCannon2;

public sealed record CosmoArrowOrder(string Label) : IRollValue
{
    public static readonly CosmoArrowOrder InFirst = new("In first");
    public static readonly CosmoArrowOrder OutFirst = new("Out first");
}

public sealed record ProteanWave(string Label) : IRollValue
{
    public static readonly ProteanWave First = new("First");
    public static readonly ProteanWave Second = new("Second");
}

public sealed class TopP6WaveCannon2Rolls : RollsDefinition<TopP6WaveCannon2Rolls>
{
    public static readonly Roll<CosmoArrowOrder> CosmoArrow = Roll.AnyOf<CosmoArrowOrder>().Ui("Cosmo Arrow");

    public static readonly Assignment<ProteanWave> Proteans = Roll
        .Assign(First, First, First, First, Second, Second, Second, Second)
        .Ui("Protean");

    public static readonly Assignment<Picked> WildCharge = Roll.PickRoles(1);
}

public static class TopP6WaveCannon2RollsExtensions
{
    extension(Rolls<TopP6WaveCannon2Rolls> rolls)
    {
        public CosmoArrowOrder CosmoArrow => rolls.Get(CosmoArrow);
        public Assigned<ProteanWave> Proteans => rolls.Get(Proteans);
        public Assigned<Picked> WildCharge => rolls.Get(WildCharge);

        public bool InFirst => rolls.CosmoArrow == CosmoArrowOrder.InFirst;
    }
}
