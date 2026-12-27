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
    // An action that only shows an animation another actor's action already carries.
    public static readonly ITargetAdjustment Nobody = new Pick((_, _) => []);

    // The player the action comes out of (CastTarget.Originator).
    public static readonly ITargetAdjustment ExceptOriginator = Where((ctx, h) => h != ctx.Originator);

    public static readonly ITargetAdjustment OnlyCastTarget = Where((ctx, h) => h == ctx.Target);

    public static readonly ITargetAdjustment ExceptCastTarget = Where((ctx, h) => h != ctx.Target);

    public static readonly ITargetAdjustment NotFacingCaster = Where((ctx, h) => !h.Placement().IsLookingAt(ctx.Caster.Position));

    public static ITargetAdjustment HavingStatus(ushort statusId) => Where((_, h) => h.HasStatus(statusId));

    public static ITargetAdjustment NotHavingStatus(ushort statusId) => Where((_, h) => !h.HasStatus(statusId));

    public static ITargetAdjustment Designated(Designation designation) => Where((_, h) => h.IsDesignated(designation));

    // Ranks count from 1 in the area's order: nearest the origin, or furthest up a line (the front of
    // a wild charge). `last` is inclusive.
    public static ITargetAdjustment ByRank(int rank) => ByRank(rank, rank);

    public static ITargetAdjustment ByRank(int first, int last)
        => new Pick((_, hits) => hits.Skip(first - 1).Take(last - first + 1));

    public static ITargetAdjustment Front(int count) => ByRank(1, count);

    public static ITargetAdjustment BehindFront(int count) => ByRank(count + 1, int.MaxValue);

    // An area that has to hold exactly `count` players, none of them standing in another one (TEA's
    // Enumeration): spares them all when it does. With the wrong count it hits everyone in it; with
    // the right one it hits only those another Enumeration already counted. It marks whoever it counts
    // as it picks, so the overlapping areas must resolve in the same frame (an instant action), and it
    // belongs only in AreaSpec.AdjustTargets: inside On(...) it would count them again.
    public static ITargetAdjustment Enumeration(int count) => new Pick((_, hits) =>
    {
        if (hits.Count != count) return hits;
        var counted = hits.Where(h => h.HasStatus(SimOnlyStatus.InEnumeration)).ToList();
        foreach (var h in hits) h.AddStatus(SimOnlyStatus.InEnumeration, 0.1f);
        return counted;
    });

    private static Pick Where(Func<EnemyActionContext, SimCharacter, bool> keep)
        => new((ctx, hits) => hits.Where(h => keep(ctx, h)));

    private sealed class Pick(Func<EnemyActionContext, IReadOnlyList<SimCharacter>, IEnumerable<SimCharacter>> pick) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => pick(ctx, hits).ToList();
    }
}
