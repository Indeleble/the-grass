using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.World.Terraforming;

// The orders confirmed together as one batch.
public sealed partial class WorkOrders
{
    /// <summary>The batch the order was confirmed with; the default value if none.</summary>
    public BatchId BatchOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) ? new BatchId(_batches[row]) : default;

    /// <summary>Makes the orders one batch, named after the first. Its walls are served before everything but
    /// its emptyings.</summary>
    internal void JoinBatch(IReadOnlyList<WorkOrderId> members)
    {
        foreach (var member in members)
        {
            if (_table.TryGetRow(member, out var row))
            {
                _batches[row] = members[0].Value;
            }
        }
    }

    /// <summary>The orders of the batch of this one, itself among them, by ascending id; only itself if it is of
    /// none.</summary>
    internal IReadOnlyList<WorkOrderId> BatchMatesOf(WorkOrderId id)
    {
        var batch = BatchOf(id);
        if (batch == default)
        {
            return [id];
        }

        var members = new List<WorkOrderId>();
        foreach (var row in _table.LiveRows)
        {
            if (_batches[row] == batch.Value)
            {
                members.Add(_table.IdAt(row));
            }
        }

        return members;
    }

    /// <summary>Forgets the batch once every one of its orders is finished or cancelled: the batch is no entity
    /// (CA-16).</summary>
    internal void ForgetBatchIfDone(WorkOrderId id)
    {
        var batch = BatchOf(id);
        if (batch == default)
        {
            return;
        }

        var rows = new List<int>();
        foreach (var row in _table.LiveRows)
        {
            if (_batches[row] == batch.Value)
            {
                rows.Add(row);
            }
        }

        if (rows.All(IsEnded) && !rows.Any(HasWallHoldingEarthOfACut))
        {
            foreach (var row in rows)
            {
                _batches[row] = 0;
            }
        }
    }

    private bool IsEnded(int row) => _states[row] is WorkOrderState.Finished or WorkOrderState.Cancelled;

    // A finished wall gives its material back when it is taken down or moves with its stockpile: what came from a
    // cut is reserved for the group of the batch, which has to be found again until then.
    private bool HasWallHoldingEarthOfACut(int row) => Segments.Of(_table.IdAt(row)).ToArray().Any(id =>
        Segments.TryGet(id, out var segment)
        && segment is { Task: SegmentTask.Wall, State: SegmentState.Finished }
        && Segments.ReservationOf(id) is { } reservation
        && reservation.Sources.Any(source => source.Cut != default));

    // What a cut keeps for the batch is released with its group, which is then still the batch's.
    private bool IsKeepingEarth(WorkOrderId id) => BatchMatesOf(id)
        .SelectMany(member => Segments.Of(member).ToArray())
        .Any(segment => Segments.CommittedOf(segment).Any());
}
