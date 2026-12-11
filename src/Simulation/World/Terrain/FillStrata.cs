using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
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

    /// <summary>Every row, by cell and then from bottom to top.</summary>
    public ReadOnlySpan<FillStratumRow> All => _rows.Values;

    public void Clear()
    {
        var count = _rows.Count;
        _cells.RemoveRange(0, count);
        _rows.RemoveRange(0, count);
    }

    /// <summary>Lays the row on top of the pile of its cell, joined to the stratum there if they are of the
    /// same material, so that the same terrain has the same rows however it came to be.</summary>
    public void Push(FillStratumRow row)
    {
        if (TryJoinTop(row))
        {
            return;
        }

        var at = SortedKeys.FirstAtLeast(_cells.Values, row.Cell.Value + 1);

        _cells.ReserveRow();
        _rows.ReserveRow();
        _cells.InsertAt(at, row.Cell.Value);
        _rows.InsertAt(at, row);
    }

    /// <summary>Lays each row on its pile, joined to the stratum on top if they are of the same material.
    /// </summary>
    /// <param name="laid">At most one row per cell, in ascending cell order.</param>
    public void Stack(ReadOnlySpan<FillStratumRow> laid)
    {
        var added = new List<FillStratumRow>(laid.Length);
        foreach (var row in laid)
        {
            if (!TryJoinTop(row))
            {
                added.Add(row);
            }
        }

        MergeOnTop(CollectionsMarshal.AsSpan(added));
    }

    /// <summary>Takes up to <paramref name="units"/> off the pile of a cell, from the top. The emptied rows
    /// stay, without thickness, until <see cref="DropEmptied"/>.</summary>
    /// <returns>How much the pile had to give.</returns>
    public int TakeFromTop(CellIndex cell, int units, MaterialTally tally)
    {
        var first = SortedKeys.FirstAtLeast(_cells.Values, cell.Value);
        var end = SortedKeys.FirstAtLeast(_cells.Values, cell.Value + 1);
        var left = units;
        for (var at = end - 1; at >= first && left > 0; at--)
        {
            ref var top = ref _rows[at];
            var taken = Math.Min(left, top.Thickness);
            tally.Add(top.Substrate, top.HasSoil, taken);
            top = top with { Thickness = top.Thickness - taken };
            left -= taken;
        }

        return units - left;
    }

    /// <summary>Removes the emptied rows in one pass over the table.</summary>
    public void DropEmptied()
    {
        var cells = _cells.Values;
        var rows = _rows.Values;
        var kept = 0;
        for (var at = 0; at < rows.Length; at++)
        {
            if (rows[at].Thickness > 0)
            {
                cells[kept] = cells[at];
                rows[kept++] = rows[at];
            }
        }

        var emptied = rows.Length - kept;
        _cells.RemoveRange(kept, emptied);
        _rows.RemoveRange(kept, emptied);
    }

    private bool TryJoinTop(FillStratumRow row)
    {
        var end = SortedKeys.FirstAtLeast(_cells.Values, row.Cell.Value + 1);
        if (end == 0 || _cells[end - 1] != row.Cell.Value)
        {
            return false;
        }

        ref var top = ref _rows[end - 1];
        if (top.Substrate != row.Substrate || top.HasSoil != row.HasSoil)
        {
            return false;
        }

        top = top with { Thickness = checked(top.Thickness + row.Thickness) };

        return true;
    }

    // From the end, so that every row moves once whatever the number of rows added.
    private void MergeOnTop(ReadOnlySpan<FillStratumRow> added)
    {
        var read = _rows.Count - 1;
        for (var i = 0; i < added.Length; i++)
        {
            _cells.Append(default);
            _rows.Append(default);
        }

        var cells = _cells.Values;
        var rows = _rows.Values;
        var next = added.Length - 1;
        for (var write = rows.Length - 1; next >= 0; write--)
        {
            if (read >= 0 && cells[read] > added[next].Cell.Value)
            {
                cells[write] = cells[read];
                rows[write] = rows[read--];
            }
            else
            {
                cells[write] = added[next].Cell.Value;
                rows[write] = added[next--];
            }
        }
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
