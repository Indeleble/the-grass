using System;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>One stratum laid over the original material of a cell (ADR-0008 D3).</summary>
public readonly record struct FillStratumRow(CellIndex Cell, byte Substrate, int Thickness, bool HasSoil);

/// <summary>
/// The piles of fills of the map: a sparse table sorted by cell and, within a cell, from bottom to top
/// (ADR-0008 D3 and D9). The tables of entities do not fit: their parent 0 means "none" and cell 0 exists.
/// </summary>
internal sealed class FillStrata
{
    // The cell of every row, apart, so that the searches read nothing else.
    private readonly ColumnStorage<int> _cells = new();
    private readonly ColumnStorage<FillStratumRow> _rows = new();

    /// <summary>Lays the row on top of the pile of its cell.</summary>
    public void Push(FillStratumRow row)
    {
        var at = SortedKeys.FirstAtLeast(_cells.Values, row.Cell.Value + 1);

        _cells.ReserveRow();
        _rows.ReserveRow();
        _cells.InsertAt(at, row.Cell.Value);
        _rows.InsertAt(at, row);
    }

    /// <summary>The pile of a cell from bottom to top; empty if it has none.</summary>
    public ReadOnlySpan<FillStratumRow> Of(CellIndex cell)
    {
        var first = SortedKeys.FirstAtLeast(_cells.Values, cell.Value);
        var end = SortedKeys.FirstAtLeast(_cells.Values, cell.Value + 1);

        return _rows.Values[first..end];
    }

    public ChunkRows<FillStratumRow> In(GridShape shape, TerrainChunk chunk) =>
        new(_cells.Values, _rows.Values, shape, chunk);
}
