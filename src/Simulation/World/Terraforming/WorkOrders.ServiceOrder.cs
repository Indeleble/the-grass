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
        var members = RowsByBatch();
        var holding = new HashSet<long>();
        var alone = new int[1];
        foreach (var row in _table.LiveRows)
        {
            _ordersRead++;
            var batch = _batches[row];
            alone[0] = row;
            IReadOnlyList<int> group = batch == 0 ? alone : members[batch];
            // Each order or batch once, where its first order stands.
            var holds = batch != 0 && holding.Contains(batch);
            if (group[0] == row)
            {
                holds = AppendFirstOfGroup(group, batch != 0, feedsWall, waitsForStone, into);
                if (holds && batch != 0)
                {
                    holding.Add(batch);
                }
            }

            AppendPicked(row, id => !(IsWall(id) ? holds || batch != 0 : holds && feedsWall(id)), into);
        }
    }

    // The rows of each batch, in the order of the table. Gathered once, so that serving a group reads only its
    // own orders.
    private Dictionary<long, List<int>> RowsByBatch()
    {
        var members = new Dictionary<long, List<int>>();
        foreach (var row in _table.LiveRows)
        {
            _ordersRead++;
            var batch = _batches[row];
            if (batch == 0)
            {
                continue;
            }

            if (!members.TryGetValue(batch, out var rows))
            {
                members.Add(batch, rows = []);
            }

            rows.Add(row);
        }

        return members;
    }

    // What an order or a batch serves ahead of the rest of its segments; true if one of its walls waits.
    private bool AppendFirstOfGroup(
        IReadOnlyList<int> group,
        bool isBatch,
        Func<SegmentId, bool> feedsWall,
        Func<SegmentId, bool> waitsForStone,
        List<SegmentId> into)
    {
        bool Waits(SegmentId id) => IsWall(id) && waitsForStone(id);

        if (AnyWhere(group, Waits))
        {
            AppendWhere(group, id => IsWall(id) && !waitsForStone(id), into);
            AppendWhere(group, feedsWall, into);
            AppendWhere(group, Waits, into);
            return true;
        }

        if (isBatch)
        {
            AppendWhere(group, IsWall, into);
        }

        return false;
    }

    private bool AnyWhere(IReadOnlyList<int> group, Func<SegmentId, bool> isPicked)
    {
        foreach (var row in group)
        {
            _ordersRead++;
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

    private void AppendWhere(IReadOnlyList<int> group, Func<SegmentId, bool> isPicked, List<SegmentId> into)
    {
        foreach (var row in group)
        {
            _ordersRead++;
            AppendPicked(row, isPicked, into);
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
