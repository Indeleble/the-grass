using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>A step between components of two sectors: the sector and the ordinal of each end.</summary>
internal readonly record struct SectorLink(int SectorA, int OrdinalA, int SectorB, int OrdinalB);

/// <summary>
/// The pieces of every sector: the groups of walkable cells joined by steps without leaving the sector, and the
/// steps that cross to a sector of higher index (ADR-0014 D5). Only the sectors told about are read again.
/// </summary>
internal sealed class ConnectivitySectors
{
    private const int NotWalkable = -1;
    private const int NotVisited = -2;

    private readonly RouteGrid _grid;
    private readonly int[] _ordinal;
    private readonly List<int>[] _firstNode;
    private readonly List<int>[] _size;
    private readonly List<SectorLink>[] _links;
    private readonly List<int> _pending = [];

    public ConnectivitySectors(RouteGrid grid)
    {
        _grid = grid;
        _ordinal = new int[grid.Cells.Length];
        _firstNode = NewLists<int>(grid.SectorCount);
        _size = NewLists<int>(grid.SectorCount);
        _links = NewLists<SectorLink>(grid.SectorCount);
    }

    public int SectorCount => _grid.SectorCount;

    public int ComponentsIn(int sector) => _firstNode[sector].Count;

    public int FirstNodeOf(int sector, int ordinal) => _firstNode[sector][ordinal];

    public int SizeOf(int sector, int ordinal) => _size[sector][ordinal];

    public IReadOnlyList<SectorLink> LinksOf(int sector) => _links[sector];

    /// <returns>The ordinal inside its sector, or a negative number if the node cannot be walked.</returns>
    public int OrdinalOf(int node) => _ordinal[node];

    public void Relabel(int sector)
    {
        _firstNode[sector].Clear();
        _size[sector].Clear();
        ForEachCell(sector, cell => _ordinal[cell] = _grid.Cells[cell].IsWalkable ? NotVisited : NotWalkable);
        ForEachCell(sector, cell =>
        {
            if (_ordinal[cell] == NotVisited)
            {
                Flood(sector, cell);
            }
        });
    }

    public void Relink(int sector)
    {
        _links[sector].Clear();
        ForEachCell(sector, cell =>
        {
            if (_ordinal[cell] < 0)
            {
                return;
            }

            foreach (var direction in StepGeometry.Directions)
            {
                var neighbour = Neighbour(cell, direction);
                if (neighbour < 0)
                {
                    continue;
                }

                var other = _grid.SectorOf(neighbour);
                if (other > sector && _ordinal[neighbour] >= 0 && _grid.CanStep(new(cell), new(neighbour)))
                {
                    _links[sector].Add(new(sector, _ordinal[cell], other, _ordinal[neighbour]));
                }
            }
        });
    }

    private void Flood(int sector, int start)
    {
        var ordinal = _firstNode[sector].Count;
        _firstNode[sector].Add(start);
        var size = 0;
        _ordinal[start] = ordinal;
        _pending.Clear();
        _pending.Add(start);
        while (_pending.Count > 0)
        {
            var cell = _pending[^1];
            _pending.RemoveAt(_pending.Count - 1);
            size++;
            foreach (var direction in StepGeometry.Directions)
            {
                var neighbour = Neighbour(cell, direction);
                if (neighbour >= 0 && _ordinal[neighbour] == NotVisited && _grid.SectorOf(neighbour) == sector
                    && _grid.CanStep(new(cell), new(neighbour)))
                {
                    _ordinal[neighbour] = ordinal;
                    _pending.Add(neighbour);
                }
            }
        }

        _size[sector].Add(size);
    }

    private int Neighbour(int cell, StepDirection direction)
    {
        var (dx, dz) = StepGeometry.Offset(direction);
        var (x, z) = ((cell % _grid.Width) + dx, (cell / _grid.Width) + dz);
        var isInside = x >= 0 && x < _grid.Width && z >= 0 && z < _grid.Depth;

        return isInside ? (z * _grid.Width) + x : -1;
    }

    // Row by row, so that the first cell found of a piece is its least index.
    private void ForEachCell(int sector, Action<int> action)
    {
        var side = _grid.SectorSide;
        var (firstX, firstZ) = (sector % _grid.SectorsAcross * side, sector / _grid.SectorsAcross * side);
        for (var z = firstZ; z < Math.Min(firstZ + side, _grid.Depth); z++)
        {
            for (var x = firstX; x < Math.Min(firstX + side, _grid.Width); x++)
            {
                action((z * _grid.Width) + x);
            }
        }
    }

    private static List<T>[] NewLists<T>(int count)
    {
        var lists = new List<T>[count];
        for (var i = 0; i < count; i++)
        {
            lists[i] = [];
        }

        return lists;
    }
}
