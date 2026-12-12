using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// Priority-flood (Barnes et al. 2014) over the four faces of a cell: the level every cell has to reach for its
/// water to get out through the drains. The rest of the border of the map is a wall, as for the solver.
/// </summary>
internal static class DepressionFill
{
    /// <summary>The spill level of every cell, in units of elevation; its own bed where nothing holds water.</summary>
    public static int[] SpillLevels(GridShape shape, IReadOnlyList<Elevation> bed, IReadOnlyList<CellIndex> drains)
    {
        var flood = new Flood(shape, bed);
        foreach (var drain in drains)
        {
            flood.Reach(drain.Value, bed[drain.Value].Units);
        }

        flood.Run();

        return flood.Levels;
    }

    /// <summary>
    /// The cells under their spill level that hold water together with any of the <paramref name="seeds"/>: the
    /// depressions those cells are in.
    /// </summary>
    public static bool[] Depressions(
        GridShape shape, IReadOnlyList<Elevation> bed, int[] levels, IEnumerable<CellIndex> seeds)
    {
        var wet = new bool[shape.CellCount];
        var pending = new Stack<int>();
        foreach (var seed in seeds)
        {
            Visit(seed.Value);
        }

        Span<int> neighbours = stackalloc int[4];
        while (pending.TryPop(out var cell))
        {
            var count = NeighboursOf(shape, cell, neighbours);
            for (var i = 0; i < count; i++)
            {
                Visit(neighbours[i]);
            }
        }

        return wet;

        void Visit(int cell)
        {
            if (!wet[cell] && levels[cell] > bed[cell].Units)
            {
                wet[cell] = true;
                pending.Push(cell);
            }
        }
    }

    private static int NeighboursOf(GridShape shape, int cell, Span<int> neighbours)
    {
        var width = shape.WidthCells;
        var column = cell % width;
        var count = 0;
        if (column > 0)
        {
            neighbours[count++] = cell - 1;
        }

        if (column + 1 < width)
        {
            neighbours[count++] = cell + 1;
        }

        if (cell >= width)
        {
            neighbours[count++] = cell - width;
        }

        if (cell + width < shape.CellCount)
        {
            neighbours[count++] = cell + width;
        }

        return count;
    }

    // The frontier of the flood, lowest level first. Cells raised to the level being served wait in a plain queue
    // instead of the heap, which is what keeps a map of millions of cells within the time of the settlement.
    private sealed class Flood(GridShape shape, IReadOnlyList<Elevation> bed)
    {
        private readonly bool[] _reached = new bool[shape.CellCount];
        private readonly PriorityQueue<int, int> _frontier = new();
        private readonly Queue<int> _pooled = new();

        public int[] Levels { get; } = new int[shape.CellCount];

        public void Reach(int cell, int level)
        {
            if (_reached[cell])
            {
                return;
            }

            _reached[cell] = true;
            Levels[cell] = level;
            _frontier.Enqueue(cell, level);
        }

        public void Run()
        {
            Span<int> neighbours = stackalloc int[4];
            while (_pooled.TryDequeue(out var cell) || _frontier.TryDequeue(out cell, out _))
            {
                var count = NeighboursOf(shape, cell, neighbours);
                for (var i = 0; i < count; i++)
                {
                    Spread(Levels[cell], neighbours[i]);
                }
            }
        }

        private void Spread(int level, int neighbour)
        {
            if (_reached[neighbour])
            {
                return;
            }

            if (bed[neighbour].Units > level)
            {
                Reach(neighbour, bed[neighbour].Units);
                return;
            }

            _reached[neighbour] = true;
            Levels[neighbour] = level;
            _pooled.Enqueue(neighbour);
        }
    }
}
