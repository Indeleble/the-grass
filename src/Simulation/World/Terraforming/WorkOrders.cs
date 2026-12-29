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

    // The excavation shapes drawn; default if none.
    private readonly Column<ImmutableArray<ExcavationShape>> _shapes;

    // Derived, so not state: the cells each order has dug and filled; default until asked for after its last cut or
    // fill.
    private readonly Column<MovedCells> _movedCells;

    public WorkOrders()
    {
        _movedCells = _table.AddColumn<MovedCells>(Id);
        _openSteps = _table.AddColumn<ImmutableArray<OpenStep>>(Id);
        _states = _table.AddColumn<WorkOrderState>(Id);
        _blockedFrom = _table.AddColumn<WorkOrderState>(Id);
        _footprints = _table.AddColumn<ImmutableArray<int>>(Id);
        _roadGroups = _table.AddColumn<long>(Id);
        _batches = _table.AddColumn<long>(Id);
        _nodeCells = _table.AddColumn<ImmutableArray<NodeCell>>(Id);
        _shapes = _table.AddColumn<ImmutableArray<ExcavationShape>>(Id);
    }

    public string SystemId => Id;

    public Segments Segments { get; } = new(Id);

    public int Count => _table.Count;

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
        RoadGroupId group = default,
        ImmutableArray<ExcavationShape> shapes = default)
    {
        var order = _table.Add();
        _roadGroups[_table.Count - 1] = group.Value;
        _shapes[_table.Count - 1] = shapes;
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
            foreach (var planned in wall.Sections)
            {
                var (cell, bottom, crown) = planned;
                sections.Add(new WallSection(cell, bottom, crown, ids[next++]) { LengthMm = planned.LengthMm });
            }

            Walls.Add(order, wall, sections.MoveToImmutable());
        }
    }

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

    /// <summary>The shapes the order was confirmed with; none if there is no such order.</summary>
    public ImmutableArray<ExcavationShape> ShapesOf(WorkOrderId id) =>
        _table.TryGetRow(id, out var row) && !_shapes[row].IsDefault ? _shapes[row] : [];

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
    /// Nothing of a blocked order starts or finishes.</summary>
    public bool TryMove(SegmentId id, SegmentState to)
    {
        if (WouldAdvanceBlockedOrder(id, to) || !Segments.TryMove(id, to))
        {
            return false;
        }

        if (to == SegmentState.Cancelled
            && Segments.TryGet(id, out var segment)
            && segment is { IsClosing: true, Task: SegmentTask.Emptying })
        {
            GiveUpBattersOver(segment);
        }
        else if (to == SegmentState.Finished
            && Segments.TryGet(id, out var finished)
            && IsDugOrFill(finished))
        {
            if (_table.TryGetRow(finished.Order, out var row))
            {
                _movedCells[row] = default;
            }

            DugRevision++;
        }

        return true;
    }

    private bool WouldAdvanceBlockedOrder(SegmentId id, SegmentState to) =>
        to is SegmentState.InProgress or SegmentState.Finished
        && Segments.TryGet(id, out var segment)
        && TryGetState(segment.Order, out var state)
        && state == WorkOrderState.Blocked;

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
