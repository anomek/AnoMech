using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// Picks some of those an action's area caught. As AreaSpec.AdjustTargets, those it drops aren't hit
// at all: no effects, not in the ActionEffect, not in ActionResolved.Hits. In
// EnemyActionEffects.On, it only narrows who those effects apply to.
public interface ITargetAdjustment
{
    IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits);
}

public static class Targets
{
    // The player the action comes out of (CastTarget.Originator).
    public static readonly ITargetAdjustment ExceptOriginator = Where((ctx, h) => h != ctx.Originator);

    public static readonly ITargetAdjustment OnlyCastTarget = Where((ctx, h) => h == ctx.Target);

    public static readonly ITargetAdjustment ExceptCastTarget = Where((ctx, h) => h != ctx.Target);

    public static readonly ITargetAdjustment NotFacingCaster = Where((ctx, h) => !h.Placement().IsLookingAt(ctx.Caster.Position));

    public static ITargetAdjustment HavingStatus(ushort statusId) => Where((_, h) => h.HasStatus(statusId));

    public static ITargetAdjustment NotHavingStatus(ushort statusId) => Where((_, h) => !h.HasStatus(statusId));

    public static ITargetAdjustment Designated(Designation designation) => Where((_, h) => h.IsDesignated(designation));

    // The first `count` in the area's order: nearest the origin, or furthest up a line (the front of
    // a wild charge).
    public static ITargetAdjustment Front(int count) => new Pick((_, hits) => hits.Take(count));

    public static ITargetAdjustment BehindFront(int count) => new Pick((_, hits) => hits.Skip(count));

    private static Pick Where(Func<EnemyActionContext, SimCharacter, bool> keep)
        => new((ctx, hits) => hits.Where(h => keep(ctx, h)));

    private sealed class Pick(Func<EnemyActionContext, IReadOnlyList<SimCharacter>, IEnumerable<SimCharacter>> pick) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => pick(ctx, hits).ToList();
    }
}
