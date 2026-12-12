using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.World.Terraforming;

public readonly record struct WorkOrderId(long Value) : IEntityId<WorkOrderId>
{
    public static WorkOrderId FromValue(long value) => new(EntityIdValue.Checked(value));

    public int CompareTo(WorkOrderId other) => Value.CompareTo(other.Value);

    public static bool operator <(WorkOrderId left, WorkOrderId right) => left.CompareTo(right) < 0;

    public static bool operator >(WorkOrderId left, WorkOrderId right) => left.CompareTo(right) > 0;

    public static bool operator <=(WorkOrderId left, WorkOrderId right) => left.CompareTo(right) <= 0;

    public static bool operator >=(WorkOrderId left, WorkOrderId right) => left.CompareTo(right) >= 0;
}

/// <summary>The states of a work order ("States and transitions" of terraforming).</summary>
public enum WorkOrderState : byte
{
    ConfirmedNotStarted,
    Started,
    Blocked,
    Closing,
    Finished,
    Cancelled,
}

/// <summary>The confirmed work orders and their segments, as state.</summary>
public sealed class WorkOrders : IHashableState
{
    public string SystemId => "world.terraforming.work_orders";

    public Segments Segments => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();

    /// <summary>
    /// Adds an order and its segments, numbered in the order given. Without segments it changes nothing and
    /// is finished at once.
    /// </summary>
    public WorkOrderId Create(ReadOnlySpan<SegmentDefinition> segments) => throw new NotImplementedException();

    /// <summary>Adds a batter that closes a cancelled order; the order has to be closing.</summary>
    public SegmentId AddClosingSegment(WorkOrderId order, SegmentDefinition segment) =>
        throw new NotImplementedException();

    public bool TryGetState(WorkOrderId id, out WorkOrderState state) => throw new NotImplementedException();

    /// <summary>The work of all the segments of the order.</summary>
    public Duration WorkOf(WorkOrderId id) => throw new NotImplementedException();

    /// <summary>False, and nothing changes, if the transition is not in the table.</summary>
    public bool TryMove(WorkOrderId id, WorkOrderState to) => throw new NotImplementedException();

    /// <summary>False, and nothing changes, if the transition is not in the table.</summary>
    public bool TryMove(SegmentId id, SegmentState to) => throw new NotImplementedException();

    /// <summary>Appends every segment by (order id, segment id), the order in which they are served.</summary>
    public void AppendInServiceOrder(List<SegmentId> into) => throw new NotImplementedException();

    public void WriteState(ICanonicalWriter writer) => throw new NotImplementedException();
}
