using System;
using System.Collections.Generic;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>How much an obstacle lifts the effective elevation of its cell (ADR-0008 D6).</summary>
public readonly record struct ObstacleRiseRow(CellIndex Cell, int Rise);

/// <summary>The rises of the map: a sparse table with at most one row per cell, sorted by cell (ADR-0008 D9).
/// </summary>
internal sealed class ObstacleRises
{
    // The cell of every row, apart, so that the searches read nothing else.
    private readonly ColumnStorage<int> _cells = new();
    private readonly ColumnStorage<ObstacleRiseRow> _rows = new();

    // Technical value: it only chooses how a batch is applied, never the result. Set in turn, each row added
    // or removed moves the rows after it; merged, every row from the first cell of the batch is rewritten
    // once. With 10 000 rows (story rejilla 014), 4 new values take 0.07 us in turn and 79 us merged, and 8
    // insertions at the start 109 us and 73 us.
    private const int MostRowsMovedInTurn = 8;

    /// <summary>The rise of the cell; 0 if it has none.</summary>
    public int Of(CellIndex cell) => TryFind(cell, out var at) ? _rows[at].Rise : 0;

    /// <summary>Every row, by cell.</summary>
    public ReadOnlySpan<ObstacleRiseRow> All => _rows.Values;

    /// <summary>Sets the rise of the cell; 0 removes its row.</summary>
    /// <returns>False if the cell already had that rise.</returns>
    public bool Set(CellIndex cell, int rise)
    {
        var exists = TryFind(cell, out var at);
        if (rise == (exists ? _rows[at].Rise : 0))
        {
            return false;
        }

        if (rise == 0)
        {
            _cells.RemoveRange(at, 1);
            _rows.RemoveRange(at, 1);
        }
        else if (exists)
        {
            _rows[at] = new ObstacleRiseRow(cell, rise);
        }
        else
        {
            _cells.ReserveRow();
            _rows.ReserveRow();
            _cells.InsertAt(at, cell.Value);
            _rows.InsertAt(at, new ObstacleRiseRow(cell, rise));
        }

        return true;
    }

    /// <summary>Sets the rises of a batch sorted by cell, in one pass over the table if it adds or removes many
    /// rows; of a repeated cell the last one stands.</summary>
    /// <returns>The cells whose rise changed, in cell order.</returns>
    public IReadOnlyList<CellIndex> Apply(ReadOnlySpan<CellThickness> batch) =>
        AddsOrRemovesManyRows(batch) ? Merge(batch) : SetEach(batch);

    // Of a repeated cell every change counts, which can only tip the choice towards merging.
    private bool AddsOrRemovesManyRows(ReadOnlySpan<CellThickness> batch)
    {
        var moved = 0;
        for (var next = 0; next < batch.Length && moved <= MostRowsMovedInTurn; next++)
        {
            if (TryFind(batch[next].Cell, out _) != (batch[next].Units != 0))
            {
                moved++;
            }
        }

        return moved > MostRowsMovedInTurn;
    }

    private List<CellIndex> SetEach(ReadOnlySpan<CellThickness> batch)
    {
        var changed = new List<CellIndex>();
        foreach (var (cell, rise) in batch)
        {
            // The batch is sorted, so a repeated cell can only be the last one noted.
            if (Set(cell, rise) && (changed.Count == 0 || changed[^1] != cell))
            {
                changed.Add(cell);
            }
        }

        return changed;
    }

    private List<CellIndex> Merge(ReadOnlySpan<CellThickness> batch)
    {
        var changed = new List<CellIndex>();

        // The rows before the first cell of the batch stay where they are.
        var first = SortedKeys.FirstAtLeast(_cells.Values, batch[0].Cell.Value);
        var merged = Merged(_rows.Values[first..], batch, changed);
        if (changed.Count > 0)
        {
            ReplaceFrom(first, merged);
        }

        return changed;
    }

    private static List<ObstacleRiseRow> Merged(
        ReadOnlySpan<ObstacleRiseRow> rows, ReadOnlySpan<CellThickness> batch, List<CellIndex> changed)
    {
        var merged = new List<ObstacleRiseRow>(rows.Length + batch.Length);
        var row = 0;
        var next = 0;
        while (next < batch.Length)
        {
            var cell = batch[next].Cell;
            while (row < rows.Length && rows[row].Cell.Value < cell.Value)
            {
                merged.Add(rows[row++]);
            }

            var rise = row < rows.Length && rows[row].Cell == cell ? rows[row++].Rise : 0;
            if (SetInTurn(batch, ref next, ref rise))
            {
                changed.Add(cell);
            }

            if (rise != 0)
            {
                merged.Add(new ObstacleRiseRow(cell, rise));
            }
        }

        merged.AddRange(rows[row..]);

        return merged;
    }

    // Takes every change of the batch to one cell, leaving the rise it ends with.
    private static bool SetInTurn(ReadOnlySpan<CellThickness> batch, ref int next, ref int rise)
    {
        var cell = batch[next].Cell;
        var hasChanged = false;
        for (; next < batch.Length && batch[next].Cell == cell; next++)
        {
            hasChanged |= batch[next].Units != rise;
            rise = batch[next].Units;
        }

        return hasChanged;
    }

    private void ReplaceFrom(int first, List<ObstacleRiseRow> rows)
    {
        var replaced = _rows.Count - first;
        var added = Math.Max(0, rows.Count - replaced);
        _cells.ReserveRows(added);
        _rows.ReserveRows(added);
        _cells.RemoveRange(first, replaced);
        _rows.RemoveRange(first, replaced);
        foreach (var row in rows)
        {
            _cells.Append(row.Cell.Value);
            _rows.Append(row);
        }
    }

    public ChunkRows<ObstacleRiseRow> In(GridShape shape, TerrainChunk chunk) =>
        new(_cells.Values, _rows.Values, shape, chunk);

    // Where the row of the cell is, or where it would go.
    private bool TryFind(CellIndex cell, out int at)
    {
        at = SortedKeys.FirstAtLeast(_cells.Values, cell.Value);

        return at < _cells.Count && _cells[at] == cell.Value;
    }
}
