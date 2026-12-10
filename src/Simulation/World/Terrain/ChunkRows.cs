using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The rows of a sparse layer that belong to one chunk, in ascending key order (ADR-0008 D9). Valid only
/// until the layer changes.
/// </summary>
public readonly ref struct ChunkRows<TRow>
    where TRow : unmanaged
{
    private readonly ReadOnlySpan<int> _cells;
    private readonly ReadOnlySpan<TRow> _rows;
    private readonly int _firstCell;
    private readonly int _mapWidth;
    private readonly int _side;

    /// <param name="cells">The cell of each row, in ascending order.</param>
    /// <param name="rows">The rows, position by position with <paramref name="cells"/>.</param>
    /// <param name="shape">The shape of the map.</param>
    /// <param name="chunk">A chunk of the map.</param>
    internal ChunkRows(ReadOnlySpan<int> cells, ReadOnlySpan<TRow> rows, GridShape shape, TerrainChunk chunk)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(chunk.Value, shape.ChunkCount, nameof(chunk));

        _cells = cells;
        _rows = rows;
        _side = shape.ChunkSideCells;
        _mapWidth = shape.WidthCells;
        _firstCell = ChunkCells.FirstOf(shape, chunk);
    }

    public Enumerator GetEnumerator() => new(this);

    // The cells of a chunk are one run of consecutive keys per row of the map: one search finds each run.
    public ref struct Enumerator
    {
        private readonly ChunkRows<TRow> _chunk;
        private int _run;
        private int _next;
        private int _current;

        internal Enumerator(ChunkRows<TRow> chunk)
        {
            _chunk = chunk;
            _run = -1;
        }

        public readonly TRow Current => _chunk._rows[_current];

        public bool MoveNext()
        {
            while (!IsInRun(_next))
            {
                if (_run >= _chunk._side - 1)
                {
                    return false;
                }

                _run++;
                _next = SortedKeys.FirstAtLeast(_chunk._cells, FirstCellOfRun);
            }

            _current = _next++;
            return true;
        }

        private readonly int FirstCellOfRun => _chunk._firstCell + (_run * _chunk._mapWidth);

        private readonly bool IsInRun(int row) =>
            _run >= 0 && row < _chunk._cells.Length && _chunk._cells[row] < FirstCellOfRun + _chunk._side;
    }
}

/// <summary>Where the cells of a chunk lie among those of the map, shared by dense and sparse layers.
/// </summary>
internal static class ChunkCells
{
    /// <summary>The index of the north-west cell of the chunk.</summary>
    public static int FirstOf(GridShape shape, TerrainChunk chunk)
    {
        var side = shape.ChunkSideCells;

        return (chunk.Value / shape.ChunksX * side * shape.WidthCells) + (chunk.Value % shape.ChunksX * side);
    }
}

/// <summary>Binary search over the ascending keys of a sparse layer, which may repeat.</summary>
internal static class SortedKeys
{
    /// <summary>The position of the first key that is not below <paramref name="key"/>.</summary>
    public static int FirstAtLeast(ReadOnlySpan<int> keys, int key) => ~keys.BinarySearch(new Boundary(key));

    // Never answers "equal", so the search always ends on the boundary and returns it complemented.
    private readonly struct Boundary(int key) : IComparable<int>
    {
        public int CompareTo(int other) => other < key ? 1 : -1;
    }
}
