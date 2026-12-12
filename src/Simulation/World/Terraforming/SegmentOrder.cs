using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.World.Terraforming;

public enum OrderStepKind
{
    Wall,
    Segment,
}

/// <param name="Id">The wall or the segment, according to the kind.</param>
public readonly record struct OrderStep(OrderStepKind Kind, int Id);

/// <summary>The minimum order of the works of an order (terraforming, rule 3).</summary>
public static class SegmentOrder
{
    public static IReadOnlyList<OrderStep> Of(SegmentPlan plan, ReadOnlySpan<int> wallIds) =>
        throw new NotImplementedException();
}
