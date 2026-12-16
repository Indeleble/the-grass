using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.World.Terrain;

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
public sealed partial class WorkOrders : IHashableState
{
    private const string Id = "world.terraforming.work_orders";

    private readonly EntityTable<WorkOrderId> _table = new();
    private readonly Column<WorkOrderState> _states;

    // Only set while blocked: the state the order goes back to.
    private readonly Column<WorkOrderState> _blockedFrom;

    // The cells of the order, ascending.
    private readonly Column<ImmutableArray<int>> _footprints;

    // The road group of the order; 0 if it is not of a road.
    private readonly Column<long> _roadGroups;

    // The batch the order was confirmed with; 0 if it was confirmed alone.
    private readonly Column<long> _batches;

    // The cells of the nodes of the order; default if it has none.
    private readonly Column<ImmutableArray<NodeCell>> _nodeCells;

    // The borders a cancellation left as they are, by edge; default if none.
    private readonly Column<ImmutableArray<OpenStep>> _openSteps;

    public WorkOrders()
    {
        _openSteps = _table.AddColumn<ImmutableArray<OpenStep>>(Id);
        _states = _table.AddColumn<WorkOrderState>(Id);
        _blockedFrom = _table.AddColumn<WorkOrderState>(Id);
        _footprints = _table.AddColumn<ImmutableArray<int>>(Id);
        _roadGroups = _table.AddColumn<long>(Id);
        _batches = _table.AddColumn<long>(Id);
        _nodeCells = _table.AddColumn<ImmutableArray<NodeCell>>(Id);
    }

    public string SystemId => Id;

    public Segments Segments { get; } = new(Id);

    public int Count => _table.Count;

    /// <summary>The batch the order was confirmed with; the default value if none.</summary>
    public BatchId BatchOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) ? new BatchId(_batches[row]) : default;

    public Walls Walls { get; } = new(Id);

    /// <summary>
    /// Adds an order and its segments, numbered in the order given. Without segments it changes nothing and
    /// is finished at once.
    /// </summary>
    /// <param name="walls">Their sections are the wall segments, wall by wall.</param>
    /// <param name="group">The road the order is of, if it is of one.</param>
    public WorkOrderId Create(
        ReadOnlySpan<SegmentDefinition> segments,
        ReadOnlySpan<CellIndex> footprint = default,
        ReadOnlySpan<PlannedWall> walls = default,
        RoadGroupId group = default)
    {
        var order = _table.Add();
        _roadGroups[_table.Count - 1] = group.Value;
        var cells = ImmutableArray.CreateBuilder<int>(footprint.Length);
        foreach (var cell in footprint)
        {
            cells.Add(cell.Value);
        }

        cells.Sort();
        _footprints[_table.Count - 1] = cells.MoveToImmutable();
        var wallSegments = new List<SegmentId>();
        foreach (var segment in segments)
        {
            var id = Segments.Add(order, segment, isClosing: false);
            if (segment.Task == SegmentTask.Wall)
            {
                wallSegments.Add(id);
            }
        }

        AddWalls(order, walls, wallSegments);
        if (segments.IsEmpty)
        {
            _states[_table.Count - 1] = WorkOrderState.Finished;
        }

        return order;
    }

    // Where there is no drop there is no wall (rule 9).
    private void AddWalls(WorkOrderId order, ReadOnlySpan<PlannedWall> walls, List<SegmentId> ids)
    {
        var next = 0;
        foreach (var wall in walls)
        {
            if (wall.Sections.IsEmpty)
            {
                continue;
            }

            var sections = ImmutableArray.CreateBuilder<WallSection>(wall.Sections.Length);
            foreach (var (cell, bottom, crown) in wall.Sections)
            {
                sections.Add(new WallSection(cell, bottom, crown, ids[next++]));
            }

            Walls.Add(order, wall, sections.MoveToImmutable());
        }
    }

    /// <summary>Makes the orders one batch, named after the first. Its walls are served before everything else.
    /// </summary>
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

    /// <summary>The order, not finished nor cancelled, whose footprint holds the cell: what whoever places a
    /// building or a stockpile has to ask (terraforming, rule 11).</summary>
    public bool TryGetUnfinishedAt(CellIndex cell, out WorkOrderId order)
    {
        foreach (var row in _table.LiveRows)
        {
            if (IsUnfinishedAt(row, cell))
            {
                order = _table.IdAt(row);
                return true;
            }
        }

        order = default;
        return false;
    }

    private bool IsUnfinishedAt(int row, CellIndex cell) =>
        _states[row] is not (WorkOrderState.Finished or WorkOrderState.Cancelled)
        && _footprints[row].BinarySearch(cell.Value) >= 0;

    /// <summary>Adds a segment that closes a cancelled order: a batter or the emptying of a stockpile its batters
    /// tread on. The order has to be closing.</summary>
    /// <exception cref="InvalidOperationException">The order is not closing.</exception>
    /// <exception cref="ArgumentException">A closing has only cuts, fills and emptyings.</exception>
    public SegmentId AddClosingSegment(WorkOrderId order, SegmentDefinition segment)
    {
        if (!TryGetState(order, out var state) || state != WorkOrderState.Closing)
        {
            throw new InvalidOperationException($"Work order {order.Value} is not closing.");
        }

        if (segment.Task is not (SegmentTask.Cut or SegmentTask.Fill or SegmentTask.Emptying))
        {
            throw new ArgumentException($"A closing cannot have a {segment.Task}.", nameof(segment));
        }

        return Segments.Add(order, segment, isClosing: true);
    }

    /// <summary>Replaces the footprint of an order: while it closes, what it did and its batters (rule 12).
    /// </summary>
    /// <returns>False, and nothing changes, if there is no such order.</returns>
    public bool SetFootprint(WorkOrderId order, IEnumerable<CellIndex> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        if (!_table.TryGetRow(order, out var row))
        {
            return false;
        }

        _footprints[row] = [.. cells.Select(cell => cell.Value).Distinct().Order()];
        return true;
    }

    /// <summary>Keeps a border that a cancellation left as it is; the order has to be closing.</summary>
    /// <returns>False, and nothing changes, if the order is not closing.</returns>
    public bool AddOpenStep(WorkOrderId order, OpenStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        if (!_table.TryGetRow(order, out var row) || _states[row] != WorkOrderState.Closing)
        {
            return false;
        }

        _openSteps[row] = [.. OpenStepsAt(row).Append(step).OrderBy(one => one.Edge)];
        return true;
    }

    /// <summary>The open steps an order left, by edge.</summary>
    public ImmutableArray<OpenStep> OpenStepsOf(WorkOrderId order) =>
        _table.TryGetRow(order, out var row) ? OpenStepsAt(row) : [];

    private ImmutableArray<OpenStep> OpenStepsAt(int row) => _openSteps[row].IsDefault ? [] : _openSteps[row];

    /// <summary>The open step that has the cell among its cells or as its edge, with the cause that holds now.
    /// Reading does not change the state.</summary>
    /// <param name="currentCause">Works out the cause that holds now from the one kept.</param>
    public bool TryGetOpenStepAt(CellIndex cell, Func<OpenStep, OpenStepCause> currentCause, out OpenStep step)
    {
        ArgumentNullException.ThrowIfNull(currentCause);
        foreach (var row in _table.LiveRows)
        {
            var kept = OpenStepsAt(row).FirstOrDefault(one => one.Edge.Cell == cell || one.Cells.Contains(cell));
            if (kept is not null)
            {
                step = kept with { Cause = currentCause(kept) };
                return true;
            }
        }

        step = null!;
        return false;
    }

    /// <summary>Takes the cells out of every open step: another order left them without a vertical drop or
    /// covered them. A step with no cells left ends; one with some goes on in them.</summary>
    public void ClearOpenSteps(IReadOnlySet<CellIndex> resolved)
    {
        ArgumentNullException.ThrowIfNull(resolved);
        foreach (var row in _table.LiveRows)
        {
            if (OpenStepsAt(row).Length > 0)
            {
                _openSteps[row] =
                [
                    .. OpenStepsAt(row)
                        .Select(one => one with { Cells = [.. one.Cells.Where(cell => !resolved.Contains(cell))] })
                        .Where(one => !one.Cells.IsEmpty),
                ];
            }
        }
    }

    public bool TryGetState(WorkOrderId id, out WorkOrderState state)
    {
        var found = _table.TryGetRow(id, out var row);
        state = found ? _states[row] : default;
        return found;
    }

    /// <summary>The work of all the segments of the order.</summary>
    public Duration WorkOf(WorkOrderId id)
    {
        var milliseconds = 0L;
        foreach (var segmentId in Segments.Of(id))
        {
            Segments.TryGet(segmentId, out var segment);
            milliseconds = checked(milliseconds + segment.Work.Milliseconds);
        }

        return new Duration(milliseconds);
    }

    /// <summary>False, and nothing changes, if the transition is not in the table.</summary>
    public bool TryMove(WorkOrderId id, WorkOrderState to)
    {
        if (!_table.TryGetRow(id, out var row) || !IsAllowed(row, to))
        {
            return false;
        }

        _blockedFrom[row] = to == WorkOrderState.Blocked ? _states[row] : default;
        _states[row] = to;
        if (to is WorkOrderState.Finished or WorkOrderState.Cancelled && !IsKeepingEarth(id))
        {
            ForgetBatchIfDone(id);
        }

        return true;
    }

    /// <summary>False, and nothing changes, if the transition is not in the table. A closing emptying that is given
    /// up takes with it the batters that wait for it, which would otherwise be done over what the stockpile holds.
    /// </summary>
    public bool TryMove(SegmentId id, SegmentState to)
    {
        if (!Segments.TryMove(id, to))
        {
            return false;
        }

        if (to == SegmentState.Cancelled
            && Segments.TryGet(id, out var segment)
            && segment is { IsClosing: true, Task: SegmentTask.Emptying })
        {
            GiveUpBattersOver(segment);
        }

        return true;
    }

    private void GiveUpBattersOver(in Segment emptying)
    {
        var cells = Segments.CellsOf(emptying.Id).ToArray().Select(target => target.Cell).ToHashSet();
        foreach (var other in Segments.Of(emptying.Order))
        {
            Segments.TryGet(other, out var segment);
            var isBatter = segment is { IsClosing: true, Task: SegmentTask.Cut or SegmentTask.Fill };
            if (isBatter && Segments.CellsOf(other).ToArray().Any(target => cells.Contains(target.Cell)))
            {
                Segments.TryMove(other, SegmentState.Cancelled);
            }
        }
    }

    /// <summary>Appends every segment by (order id, segment id), the order in which they are served. The walls
    /// of a batch go first, where its first order stands: the cuts of one order may rest on the walls of
    /// another.</summary>
    public void AppendInServiceOrder(List<SegmentId> into) => AppendInServiceOrder(into, _ => false);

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

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteOwnedRows(writer, _table);
        writer.WriteBlock<WorkOrderState>(_states.Rows);
        writer.WriteBlock<WorkOrderState>(_blockedFrom.Rows);
        writer.WriteBlock<long>(_roadGroups.Rows);
        writer.WriteBlock<long>(_batches.Rows);
        foreach (var footprint in _footprints.Rows)
        {
            writer.WriteCount(footprint.Length);
            writer.WriteBlock<int>(footprint.AsSpan());
        }

        foreach (var nodes in _nodeCells.Rows)
        {
            var cells = nodes.IsDefault ? [] : nodes;
            writer.WriteCount(cells.Length);
            foreach (var (node, cell) in cells)
            {
                writer.Write(node);
                writer.Write(cell);
            }
        }

        foreach (var row in _table.LiveRows)
        {
            WriteOpenSteps(writer, OpenStepsAt(row));
        }

        Segments.WriteState(writer);
        Walls.WriteState(writer);
    }

    private static void WriteOpenSteps(ICanonicalWriter writer, ImmutableArray<OpenStep> steps)
    {
        writer.WriteCount(steps.Length);
        foreach (var (edge, cause, cells) in steps)
        {
            writer.Write(edge.Cell.Value);
            writer.Write((byte)edge.Kind);
            writer.Write((byte)cause);
            writer.WriteCount(cells.Length);
            foreach (var cell in cells)
            {
                writer.Write(cell.Value);
            }
        }
    }

    // The transition table of an order. "Confirmed to finished" is only for an order without changes, which
    // is already finished when it is created.
    private bool IsAllowed(int row, WorkOrderState to) => _states[row] switch
    {
        WorkOrderState.ConfirmedNotStarted =>
            to is WorkOrderState.Started or WorkOrderState.Blocked or WorkOrderState.Cancelled,
        WorkOrderState.Started => to is WorkOrderState.Blocked or WorkOrderState.Closing
            || (to == WorkOrderState.Finished && HasEverySegment(row, state => state == SegmentState.Finished)),
        WorkOrderState.Blocked => to == _blockedFrom[row] || to == CancellationOfBlocked(row),
        WorkOrderState.Closing => to == WorkOrderState.Cancelled
            && HasEverySegment(row, state => state is SegmentState.Finished or SegmentState.Cancelled),
        _ => false,
    };

    // What has been started has to be closed; what has not leaves nothing.
    private WorkOrderState CancellationOfBlocked(int row) => _blockedFrom[row] == WorkOrderState.Started
        ? WorkOrderState.Closing
        : WorkOrderState.Cancelled;

    private bool HasEverySegment(int row, Func<SegmentState, bool> isDone)
    {
        foreach (var id in Segments.Of(_table.IdAt(row)))
        {
            Segments.TryGet(id, out var segment);
            if (!isDone(segment.State))
            {
                return false;
            }
        }

        return true;
    }
}
