using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.World.Terraforming;

public readonly record struct SegmentId(long Value) : IEntityId<SegmentId>
{
    public static SegmentId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(SegmentId other) => Value.CompareTo(other.Value);

    public static bool operator <(SegmentId left, SegmentId right) => left.CompareTo(right) < 0;

    public static bool operator >(SegmentId left, SegmentId right) => left.CompareTo(right) > 0;

    public static bool operator <=(SegmentId left, SegmentId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(SegmentId left, SegmentId right) => left.CompareTo(right) >= 0;
}

/// <summary>What a new segment is made of.</summary>
/// <param name="Work">The work of the segment (terraforming, F3).</param>
public readonly record struct SegmentDefinition(SegmentTask Task, Duration Work);

public readonly record struct Segment(
    SegmentId Id, WorkOrderId Order, SegmentTask Task, bool IsClosing, SegmentState State, Duration Work);

/// <summary>The segments of every work order; only <see cref="WorkOrders"/> writes them.</summary>
public sealed class Segments
{
    public int Count => throw new NotImplementedException();

    /// <summary>The segments of an order by ascending id; only valid until a segment is added.</summary>
    public ReadOnlySpan<SegmentId> Of(WorkOrderId order) => throw new NotImplementedException();

    public bool TryGet(SegmentId id, out Segment segment) => throw new NotImplementedException();
}
