using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;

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
/// <param name="Cells">The cells it changes, with the level each one ends at.</param>
public readonly record struct SegmentDefinition(
    SegmentTask Task, Duration Work, ImmutableArray<TargetCell> Cells = default);

public readonly record struct Segment(
    SegmentId Id, WorkOrderId Order, SegmentTask Task, bool IsClosing, SegmentState State, Duration Work);

/// <summary>The segments of every work order; only <see cref="WorkOrders"/> writes them.</summary>
public sealed class Segments
{
    private readonly EntityTable<SegmentId> _table = new();
    private readonly OwnerIndex<SegmentId, WorkOrderId> _orders;
    private readonly Column<SegmentTask> _tasks;
    private readonly Column<bool> _closing;
    private readonly Column<SegmentState> _states;
    private readonly Column<Duration> _work;

    // Kept as state rather than planned again when applied: the ground may have changed by then.
    private readonly Column<ImmutableArray<TargetCell>> _cells;

    // The default value until the fill has its earth.
    private readonly Column<EarthReservation> _reservations;

    // What a finished cut still keeps for the fills of its order.
    private readonly Column<ImmutableArray<EarthSource>> _committed;

    internal Segments(string ownerSystemId)
    {
        _orders = _table.AddOwnerIndex<WorkOrderId>(ownerSystemId);
        _tasks = _table.AddColumn<SegmentTask>(ownerSystemId);
        _closing = _table.AddColumn<bool>(ownerSystemId);
        _states = _table.AddColumn<SegmentState>(ownerSystemId);
        _work = _table.AddColumn<Duration>(ownerSystemId);
        _cells = _table.AddColumn<ImmutableArray<TargetCell>>(ownerSystemId);
        _reservations = _table.AddColumn<EarthReservation>(ownerSystemId);
        _committed = _table.AddColumn<ImmutableArray<EarthSource>>(ownerSystemId);
    }

    public int Count => _table.Count;

    /// <summary>The segments of an order by ascending id; only valid until a segment is added.</summary>
    public ReadOnlySpan<SegmentId> Of(WorkOrderId order) => _orders.OwnedBy(order);

    /// <summary>Every segment, of whatever order, by ascending id.</summary>
    internal IReadOnlyList<SegmentId> All()
    {
        var ids = new List<SegmentId>(_table.Count);
        foreach (var row in _table.LiveRows)
        {
            ids.Add(_table.IdAt(row));
        }

        return ids;
    }

    public bool TryGet(SegmentId id, out Segment segment)
    {
        var found = _table.TryGetRow(id, out var row);
        segment = found
            ? new Segment(id, _orders.Owners[row], _tasks[row], _closing[row], _states[row], _work[row])
            : default;
        return found;
    }

    /// <summary>The cells a segment changes; empty if it does not exist.</summary>
    public ReadOnlySpan<TargetCell> CellsOf(SegmentId id) =>
        _table.TryGetRow(id, out var row) ? _cells[row].AsSpan() : [];

    /// <summary>The earth reserved for a segment; null if it has none.</summary>
    public EarthReservation? ReservationOf(SegmentId id) =>
        _table.TryGetRow(id, out var row) && !_reservations[row].IsNone ? _reservations[row] : null;

    /// <summary>What a cut segment keeps in the stockpiles for its order; empty if nothing.</summary>
    public ImmutableArray<EarthSource> CommittedOf(SegmentId id) =>
        _table.TryGetRow(id, out var row) ? _committed[row] : [];

    internal void Keep(SegmentId id, ImmutableArray<EarthSource> committed)
    {
        if (_table.TryGetRow(id, out var row))
        {
            _committed[row] = committed;
        }
    }

    internal void Reserve(SegmentId id, EarthReservation reservation)
    {
        if (_table.TryGetRow(id, out var row))
        {
            _reservations[row] = reservation;
        }
    }

    internal SegmentId Add(WorkOrderId order, SegmentDefinition definition, bool isClosing)
    {
        var id = _table.Add();
        var row = _table.Count - 1;
        _orders.SetOwner(row, order);
        _tasks[row] = definition.Task;
        _closing[row] = isClosing;
        _work[row] = definition.Work;
        _cells[row] = definition.Cells.IsDefault ? [] : definition.Cells;
        _committed[row] = [];
        return id;
    }

    internal bool TryMove(SegmentId id, SegmentState to)
    {
        if (!_table.TryGetRow(id, out var row)
            || !SegmentTransitions.IsAllowed(_states[row], to, _tasks[row], _closing[row]))
        {
            return false;
        }

        _states[row] = to;
        return true;
    }

    internal void WriteState(ICanonicalWriter writer)
    {
        TableExport.WriteOwnedRows(writer, _table);
        foreach (var order in _orders.Owners.Rows)
        {
            writer.Write(order.Value);
        }

        writer.WriteBlock<SegmentTask>(_tasks.Rows);
        writer.WriteBlock<bool>(_closing.Rows);
        writer.WriteBlock<SegmentState>(_states.Rows);
        writer.WriteBlock<Duration>(_work.Rows);
        foreach (var cells in _cells.Rows)
        {
            writer.WriteCount(cells.Length);
            foreach (var (cell, target) in cells)
            {
                writer.Write(cell.Value);
                writer.Write(target.Units);
            }
        }

        foreach (var reservation in _reservations.Rows)
        {
            Write(writer, reservation);
        }

        foreach (var committed in _committed.Rows)
        {
            writer.WriteCount(committed.Length);
            Write(writer, committed);
        }
    }

    private static void Write(ICanonicalWriter writer, EarthReservation reservation)
    {
        writer.Write(!reservation.IsNone);
        if (reservation.IsNone)
        {
            return;
        }

        writer.WriteCount(reservation.Layers.Length);
        foreach (var (cell, substrate, hasSoil, units) in reservation.Layers)
        {
            writer.Write(cell.Value);
            writer.Write(substrate);
            writer.Write(hasSoil);
            writer.Write(units);
        }

        writer.WriteCount(reservation.Sources.Length);
        Write(writer, reservation.Sources);
    }

    private static void Write(ICanonicalWriter writer, ImmutableArray<EarthSource> sources)
    {
        foreach (var (site, variant, quantity, cut) in sources)
        {
            writer.Write(site.Value);
            writer.Write(variant.ResourceId);
            writer.WriteCount(variant.Discrete.Length);
            writer.WriteBlock<int>(variant.Discrete.AsSpan());
            writer.WriteCount(variant.Continuous.Length);
            writer.WriteBlock<int>(variant.Continuous.AsSpan());
            writer.Write(quantity);
            writer.Write(cut.Value);
        }
    }
}
