using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.World.Terraforming;

// The order in which the segments are served.
public sealed partial class WorkOrders
{
    /// <summary>Appends every segment by (order id, segment id), the order in which they are served. The walls
    /// of a batch go first, where its first order stands: the cuts of one order may rest on the walls of
    /// another.</summary>
    public void AppendInServiceOrder(List<SegmentId> into) => AppendInServiceOrder(into, _ => false);

    public void AppendInServiceOrder(
        List<SegmentId> into, Func<SegmentId, bool> feedsWall, Func<SegmentId, bool> waitsForStone) =>
        AppendInServiceOrder(into, feedsWall);

    /// <summary>The same order, except that the cuts that give stone to a wall that waits for it go before the
    /// walls of their order or batch, whether or not they give all of it (rule 3, point 2).</summary>
    /// <param name="feedsWall">Whether the segment is such a cut: the caller knows the rock and the walls.</param>
    public void AppendInServiceOrder(List<SegmentId> into, Func<SegmentId, bool> feedsWall)
    {
        ArgumentNullException.ThrowIfNull(into);
        ArgumentNullException.ThrowIfNull(feedsWall);
        var batchesDone = new HashSet<long>();
        foreach (var row in _table.LiveRows)
        {
            var batch = _batches[row];
            if (batch == 0)
            {
                AppendPicked(row, feedsWall, into);
            }
            else if (batchesDone.Add(batch))
            {
                AppendWhere(other => _batches[other] == batch, feedsWall, into);
                AppendWhere(other => _batches[other] == batch, IsWall, into);
            }

            foreach (var segment in Segments.Of(_table.IdAt(row)))
            {
                if (!feedsWall(segment) && (batch == 0 || !IsWall(segment)))
                {
                    into.Add(segment);
                }
            }
        }
    }

    private void AppendWhere(Func<int, bool> isInGroup, Func<SegmentId, bool> isPicked, List<SegmentId> into)
    {
        foreach (var row in _table.LiveRows)
        {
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
