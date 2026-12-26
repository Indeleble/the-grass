using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.World.Terraforming;

// The order in which the segments are served.
public sealed partial class WorkOrders
{
    // Not state: only so that a test can hold the cost of the order, which is paid in every step.
    private long _ordersRead;

    internal long OrdersReadByService => _ordersRead;

    /// <summary>Appends every segment by (order id, segment id), the order in which they are served. The walls
    /// of a batch go first, where its first order stands: the cuts of one order may rest on the walls of
    /// another.</summary>
    public void AppendInServiceOrder(List<SegmentId> into) => AppendInServiceOrder(into, _ => false, _ => false);

    /// <summary>The same order, except that in an order or batch with a wall that waits for stone, the cuts that
    /// give it go after the walls that have theirs and before the ones that wait, whether or not they give all of
    /// it (rule 3, point 2).</summary>
    /// <param name="feedsWall">Whether the segment is such a cut: the caller knows the rock and the walls.</param>
    /// <param name="waitsForStone">Whether the segment is of a wall that still lacks its stone.</param>
    public void AppendInServiceOrder(
        List<SegmentId> into, Func<SegmentId, bool> feedsWall, Func<SegmentId, bool> waitsForStone)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(feedsWall);
        ArgumentNullException.ThrowIfNull(waitsForStone);
        // Each batch once, where its first order stands, with whether any of its walls waits.
        var batches = new Dictionary<long, bool>();
        foreach (var row in _table.LiveRows)
        {
            _ordersRead++;
            var batch = _batches[row];
            if (batch == 0 || !batches.TryGetValue(batch, out var holds))
            {
                Func<int, bool> isInGroup = batch == 0 ? other => other == row : other => _batches[other] == batch;
                holds = AppendFirstOfGroup(isInGroup, batch != 0, feedsWall, waitsForStone, into);
                if (batch != 0)
                {
                    batches.Add(batch, holds);
                }
            }

            AppendPicked(row, id => !(IsWall(id) ? holds || batch != 0 : holds && feedsWall(id)), into);
        }
    }

    // What an order or a batch serves ahead of the rest of its segments; true if one of its walls waits.
    private bool AppendFirstOfGroup(
        Func<int, bool> isInGroup,
        bool isBatch,
        Func<SegmentId, bool> feedsWall,
        Func<SegmentId, bool> waitsForStone,
        List<SegmentId> into)
    {
        bool Waits(SegmentId id) => IsWall(id) && waitsForStone(id);

        if (AnyWhere(isInGroup, Waits))
        {
            AppendWhere(isInGroup, id => IsWall(id) && !waitsForStone(id), into);
            AppendWhere(isInGroup, feedsWall, into);
            AppendWhere(isInGroup, Waits, into);
            return true;
        }

        if (isBatch)
        {
            AppendWhere(isInGroup, IsWall, into);
        }

        return false;
    }

    private bool AnyWhere(Func<int, bool> isInGroup, Func<SegmentId, bool> isPicked)
    {
        foreach (var row in _table.LiveRows)
        {
            _ordersRead++;
            if (!isInGroup(row))
            {
                continue;
            }

            foreach (var segment in Segments.Of(_table.IdAt(row)))
            {
                if (isPicked(segment))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void AppendWhere(Func<int, bool> isInGroup, Func<SegmentId, bool> isPicked, List<SegmentId> into)
    {
        foreach (var row in _table.LiveRows)
        {
            _ordersRead++;
            if (isInGroup(row))
            {
                AppendPicked(row, isPicked, into);
            }
        }
    }

    private void AppendPicked(int row, Func<SegmentId, bool> isPicked, List<SegmentId> into)
    {
        foreach (var segment in Segments.Of(_table.IdAt(row)))
        {
            if (isPicked(segment))
            {
                into.Add(segment);
            }
        }
    }

    private bool IsWall(SegmentId id) => Segments.TryGet(id, out var segment) && segment.Task == SegmentTask.Wall;
}
