using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.World.Terraforming;

public enum OrderStepKind
{
    Wall,
    Segment,

    /// <summary>The clearing of a store, which goes before the rest (rule 3, point 1).</summary>
    Emptying,
}

/// <param name="Id">The wall or the segment, according to the kind.</param>
public readonly record struct OrderStep(OrderStepKind Kind, int Id);

/// <summary>The minimum order of the works of an order (terraforming, rule 3).</summary>
/// <remarks>
/// One canonical sequence that respects it, the one the validation mode runs: clearings, walls, cuts and
/// fills, each group by id. It is stricter than the minimum: a wall only has to go before the segments that touch its
/// line, and a fill only has to wait for the cuts when it waits for their earth.
/// </remarks>
public static class SegmentOrder
{
    public static IReadOnlyList<OrderStep> Of(SegmentPlan plan, ReadOnlySpan<int> wallIds)
    {
        ArgumentNullException.ThrowIfNull(plan);

        int[] walls = [.. wallIds];
        Array.Sort(walls);

        return
        [
            .. Enumerable.Range(0, plan.Clearings.Count).Select(id => new OrderStep(OrderStepKind.Emptying, id)),
            .. walls.Select(id => new OrderStep(OrderStepKind.Wall, id)),
            .. Steps(plan, SegmentKind.Cut),
            .. Steps(plan, SegmentKind.Fill),
        ];
    }

    // The segments of a plan are already in the order of their ids.
    private static IEnumerable<OrderStep> Steps(SegmentPlan plan, SegmentKind kind) => plan.Segments
        .Where(segment => segment.Kind == kind)
        .Select(segment => new OrderStep(OrderStepKind.Segment, segment.Id));
}
