using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Roads;

/// <summary>What is held about one cell.</summary>
internal interface ICellSite
{
    int Cell { get; }
}

/// <summary>At most one site per cell, found by its cell.</summary>
internal sealed class CellSites<TSite>
    where TSite : struct, ICellSite
{
    private readonly List<TSite> _sites = [];

    // Cell to row in _sites; only looked up, never iterated.
    private readonly Dictionary<int, int> _rows = [];

    public int Count => _sites.Count;

    public bool TryGet(int cell, out TSite site)
    {
        var found = _rows.TryGetValue(cell, out var row);
        site = found ? _sites[row] : default;

        return found;
    }

    /// <summary>Puts the site of its cell, in place of the one it had.</summary>
    public void Set(TSite site)
    {
        if (_rows.TryGetValue(site.Cell, out var row))
        {
            _sites[row] = site;
            return;
        }

        _rows.Add(site.Cell, _sites.Count);
        _sites.Add(site);
    }

    /// <summary>
    /// Changes every site and removes those that do not remain. It allocates nothing: what the change needs comes in
    /// <paramref name="state"/>, so that the delegates can be static.
    /// </summary>
    public void Sweep<TState>(TState state, Func<TState, TSite, TSite> next, Predicate<TSite> remains)
    {
        var kept = 0;
        for (var row = 0; row < _sites.Count; row++)
        {
            var site = next(state, _sites[row]);
            if (!remains(site))
            {
                _rows.Remove(site.Cell);
                continue;
            }

            _sites[kept] = site;
            _rows[site.Cell] = kept;
            kept++;
        }

        _sites.RemoveRange(kept, _sites.Count - kept);
    }

    /// <summary>A copy of the sites, in the order of their cells.</summary>
    public TSite[] InCellOrder()
    {
        var sorted = _sites.ToArray();
        Array.Sort(sorted, static (left, right) => left.Cell.CompareTo(right.Cell));

        return sorted;
    }

    /// <summary>The sites must be of different cells: a load checks it before calling.</summary>
    public void ReplaceAll(IReadOnlyList<TSite> sites)
    {
        _sites.Clear();
        _rows.Clear();
        foreach (var site in sites)
        {
            Set(site);
        }
    }
}
