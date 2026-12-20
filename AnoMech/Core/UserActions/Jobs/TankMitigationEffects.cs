using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions.Jobs;

internal sealed class ShakeItOffEffect : IActionEffect
{
    private const ushort Thrill = 87, Vengeance = 89, Damnation = 3832, Bloodwhetting = 2678, RawIntuition = 735;

    public void Apply(ActionContext ctx)
    {
        var caster = ctx.Caster;
        var strength = 15 + 2 * (Consume(caster, Thrill) + Consume(caster, Vengeance) +
                                 Consume(caster, Damnation) + Consume(caster, Bloodwhetting) + Consume(caster, RawIntuition));
        new TargetStatusEffect(1457, 30f, (ushort)strength).Apply(ctx);
    }

    private static int Consume(SimCharacter caster, ushort status)
    {
        if (!caster.HasStatus(status)) return 0;
        caster.RemoveStatus(status);
        return 1;
    }
}
