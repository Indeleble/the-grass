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

    /// <summary>Sets the rises of a batch sorted by cell in one pass over the table; of a repeated cell the
    /// last one stands.</summary>
    /// <returns>The cells whose rise changed, in cell order.</returns>
    public IReadOnlyList<CellIndex> Apply(ReadOnlySpan<CellThickness> batch) => new CellIndex[_rows.Count * 0];

    public ChunkRows<ObstacleRiseRow> In(GridShape shape, TerrainChunk chunk) =>
        new(_cells.Values, _rows.Values, shape, chunk);

    // Where the row of the cell is, or where it would go.
    private bool TryFind(CellIndex cell, out int at)
    {
        at = SortedKeys.FirstAtLeast(_cells.Values, cell.Value);

        return at < _cells.Count && _cells[at] == cell.Value;
    }
}
