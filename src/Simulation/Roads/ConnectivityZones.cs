using System;
using System.Collections.Generic;
using System.Numerics;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The zones of the walked surface (ADR-0014 D5): a zone is named after its least site index, and the biggest one
/// is the mainland. A step reads again only the sectors it touched and the steps that leave them; the zones are
/// then joined over the pieces of the sectors, never over the cells. Derived: it is neither hashed nor saved.
/// </summary>
internal sealed class ConnectivityZones
{
    private const int SectorsPerWord = 64;

    private readonly RouteGrid _grid;
    private readonly ConnectivitySectors _sectors;
    private readonly int[] _firstComponent;
    private readonly List<int> _touched = [];
    private readonly bool[] _isMarked;

    // Indexed by component: the pieces of every sector, one after the other.
    private int[] _parent = [];
    private int[] _firstNode = [];
    private long[] _zoneSize = [];
    private int _mainland = ZoneId.None.Value;

    public ConnectivityZones(RouteGrid grid)
    {
        _grid = grid;
        _sectors = new(grid);
        _firstComponent = new int[grid.SectorCount + 1];
        _isMarked = new bool[grid.SectorCount];
        for (var sector = 0; sector < grid.SectorCount; sector++)
        {
            _sectors.Relabel(sector);
        }

        for (var sector = 0; sector < grid.SectorCount; sector++)
        {
            _sectors.Relink(sector);
        }

        Join();
    }

    public ZoneId ZoneOf(NodeId node)
    {
        var ordinal = _sectors.OrdinalOf(node.Value);

        return ordinal < 0
            ? ZoneId.None
            : new(_firstNode[Find(_firstComponent[_grid.SectorOf(node.Value)] + ordinal)]);
    }

    public bool IsMainland(ZoneId zone) => zone != ZoneId.None && zone.Value == _mainland;

    /// <param name="changedSectors">One bit for each sector with a changed node, row by row.</param>
    /// <returns>How many sectors were read again.</returns>
    public int Update(ReadOnlySpan<ulong> changedSectors)
    {
        _touched.Clear();
        for (var word = 0; word < changedSectors.Length; word++)
        {
            for (var bits = changedSectors[word]; bits != 0; bits &= bits - 1)
            {
                _touched.Add((word * SectorsPerWord) + BitOperations.TrailingZeroCount(bits));
            }
        }

        var relabelled = _touched.Count;
        if (relabelled == 0)
        {
            return 0;
        }

        foreach (var sector in _touched)
        {
            _sectors.Relabel(sector);
        }

        RelinkAround();
        Join();

        return relabelled;
    }

    // The links of a sector point to sectors of higher index, so the neighbours below it hold links to it too.
    private void RelinkAround()
    {
        var count = _touched.Count;
        foreach (var sector in _touched)
        {
            _isMarked[sector] = true;
        }

        for (var i = 0; i < count; i++)
        {
            MarkAround(_touched[i]);
        }

        foreach (var sector in _touched)
        {
            _sectors.Relink(sector);
            _isMarked[sector] = false;
        }
    }

    private void MarkAround(int sector)
    {
        var across = _grid.SectorsAcross;
        var down = _grid.SectorCount / across;
        var (column, row) = (sector % across, sector / across);
        for (var r = Math.Max(0, row - 1); r <= Math.Min(down - 1, row + 1); r++)
        {
            for (var c = Math.Max(0, column - 1); c <= Math.Min(across - 1, column + 1); c++)
            {
                var other = (r * across) + c;
                if (!_isMarked[other])
                {
                    _isMarked[other] = true;
                    _touched.Add(other);
                }
            }
        }
    }

    private void Join()
    {
        var total = Number();
        for (var i = 0; i < total; i++)
        {
            _parent[i] = i;
            _zoneSize[i] = 0;
        }

        for (var sector = 0; sector < _sectors.SectorCount; sector++)
        {
            foreach (var link in _sectors.LinksOf(sector))
            {
                Unite(_firstComponent[link.SectorA] + link.OrdinalA, _firstComponent[link.SectorB] + link.OrdinalB);
            }
        }

        FindMainland(total);
    }

    // Gives each piece its place in the arrays, which only grow.
    private int Number()
    {
        var total = 0;
        for (var sector = 0; sector < _sectors.SectorCount; sector++)
        {
            _firstComponent[sector] = total;
            total += _sectors.ComponentsIn(sector);
        }

        _firstComponent[_sectors.SectorCount] = total;
        if (_parent.Length < total)
        {
            _parent = new int[total];
            _firstNode = new int[total];
            _zoneSize = new long[total];
        }

        for (var sector = 0; sector < _sectors.SectorCount; sector++)
        {
            for (var ordinal = 0; ordinal < _sectors.ComponentsIn(sector); ordinal++)
            {
                _firstNode[_firstComponent[sector] + ordinal] = _sectors.FirstNodeOf(sector, ordinal);
            }
        }

        return total;
    }

    // The root of a zone is its piece of least first node, which gives the zone its name.
    private void Unite(int a, int b)
    {
        var (rootA, rootB) = (Find(a), Find(b));
        if (rootA == rootB)
        {
            return;
        }

        var (keep, drop) = _firstNode[rootA] < _firstNode[rootB] ? (rootA, rootB) : (rootB, rootA);
        _parent[drop] = keep;
    }

    private int Find(int component)
    {
        while (_parent[component] != component)
        {
            _parent[component] = _parent[_parent[component]];
            component = _parent[component];
        }

        return component;
    }

    private void FindMainland(int total)
    {
        for (var sector = 0; sector < _sectors.SectorCount; sector++)
        {
            for (var ordinal = 0; ordinal < _sectors.ComponentsIn(sector); ordinal++)
            {
                _zoneSize[Find(_firstComponent[sector] + ordinal)] += _sectors.SizeOf(sector, ordinal);
            }
        }

        var best = -1;
        for (var component = 0; component < total; component++)
        {
            if (_parent[component] == component && (best < 0 || _zoneSize[component] > _zoneSize[best]
                    || (_zoneSize[component] == _zoneSize[best] && _firstNode[component] < _firstNode[best])))
            {
                best = component;
            }
        }

        _mainland = best < 0 ? ZoneId.None.Value : _firstNode[best];
    }
}
