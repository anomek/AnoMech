using System.Runtime.CompilerServices;

namespace AnoMech.Core.Scenarios.Rolls;

// Each scenario's pins, kept as long as the scenario instance lives.
internal static class ScenarioPins
{
    private static readonly ConditionalWeakTable<IScenario, RollPins> Pins = new();

    public static RollPins Of(IScenario scenario) => Pins.GetValue(scenario, _ => new RollPins());
}
