using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Resources;

/// <summary>
/// The table of loose piles by cell: at most one per cell (rule 9). Rows are unmanaged and in cell order, so a query
/// by cell never walks the piles. It follows the sites, which are what is saved.
/// </summary>
internal sealed class LoosePiles
{
    private readonly List<Row> _rows = [];

    public SiteId? At(CellIndex cell)
    {
        var at = IndexOf(cell);
        return at >= 0 ? _rows[at].Pile : null;
    }

    public void Add(CellIndex cell, SiteId pile)
    {
        var at = IndexOf(cell);
        if (at >= 0)
        {
            throw new InvalidOperationException($"Cell {cell.Value} already has a pile.");
        }

        _rows.Insert(~at, new Row(cell.Value, pile));
    }

    public void Remove(CellIndex cell)
    {
        var at = IndexOf(cell);
        if (at >= 0)
        {
            _rows.RemoveAt(at);
        }
    }

    public void Clear() => _rows.Clear();

    private int IndexOf(CellIndex cell) => SortedSearch.IndexOf(_rows, cell.Value, static row => row.Cell);

    private readonly record struct Row(int Cell, SiteId Pile);
}
