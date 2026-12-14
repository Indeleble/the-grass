using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The chunks the solver computes (TR-agua-004): each one with water, and of its eight neighbours those its water
/// can reach before the next refresh (D103); the chunks with inputs keep their whole 3 × 3 block. A refresh only
/// looks at the chunks that were active, so that its cost follows them. Their order in the list does not matter:
/// each one is a partition that writes only its own cells.
/// </summary>
internal sealed class ActiveChunks
{
    /// <summary>Every bit of a reach: the chunk itself and its eight neighbours.</summary>
    public const int WholeBlock = (1 << 9) - 1;

    private readonly GridShape _shape;
    private readonly bool[] _isActive;
    private int[] _chunks;
    private int[] _previous;

    public ActiveChunks(GridShape shape)
    {
        _shape = shape;
        _isActive = new bool[shape.ChunkCount];
        _chunks = new int[shape.ChunkCount];
        _previous = new int[shape.ChunkCount];
    }

    /// <summary>The capacity is every chunk of the map, so the list cannot overflow.</summary>
    public int Count { get; private set; }

    public int this[int position] => _chunks[position];

    /// <summary>
    /// The bit of a reach for the chunk <paramref name="columns"/> and <paramref name="rows"/> away, each from −1
    /// to 1: bit 4 is the chunk itself.
    /// </summary>
    public static int Toward(int columns, int rows) => 1 << (((rows + 1) * 3) + columns + 1);

    /// <summary>
    /// The reach of water above a film in each cell of a chunk, row by row: its own chunk, and each neighbour with
    /// a cell no more than <paramref name="reachCells"/> rows plus columns away.
    /// </summary>
    public static int[] ReachOfCells(int side, int reachCells)
    {
        var reaches = new int[side * side];
        for (var row = 0; row < side; row++)
        {
            for (var column = 0; column < side; column++)
            {
                reaches[(row * side) + column] = ReachOf(side, reachCells, column, row);
            }
        }

        return reaches;
    }

    /// <summary>After a load anything may hold water, so the next refresh looks everywhere.</summary>
    public void ActivateAll()
    {
        for (var chunk = 0; chunk < _chunks.Length; chunk++)
        {
            _chunks[chunk] = chunk;
            _isActive[chunk] = true;
        }

        Count = _chunks.Length;
    }

    /// <summary>
    /// Chooses the chunks that the water of the previous ones can reach (<paramref name="reachOf"/>, zero for a
    /// chunk without water) and the blocks around <paramref name="inputs"/>, and reports those that stop being
    /// active.
    /// </summary>
    public void Refresh(Func<int, int> reachOf, IReadOnlyList<int> inputs, Action<int> deactivated)
    {
        (_chunks, _previous) = (_previous, _chunks);
        var previousCount = Count;
        Count = 0;
        for (var i = 0; i < previousCount; i++)
        {
            _isActive[_previous[i]] = false;
        }

        for (var i = 0; i < previousCount; i++)
        {
            Activate(_previous[i], reachOf(_previous[i]));
        }

        foreach (var chunk in inputs)
        {
            Activate(chunk, WholeBlock);
        }

        for (var i = 0; i < previousCount; i++)
        {
            if (!_isActive[_previous[i]])
            {
                deactivated(_previous[i]);
            }
        }
    }

    // The distance is counted to the nearest cell of each neighbour, which is one beyond the border.
    private static int ReachOf(int side, int reachCells, int column, int row)
    {
        int[] columns = [column + 1, 0, side - column];
        int[] rows = [row + 1, 0, side - row];
        var reach = 0;
        for (var dz = -1; dz <= 1; dz++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                reach |= columns[dx + 1] + rows[dz + 1] <= reachCells ? Toward(dx, dz) : 0;
            }
        }

        return reach;
    }

    // The neighbours beyond the map are left out.
    private void Activate(int chunk, int reach)
    {
        if (reach == 0)
        {
            return;
        }

        var x = chunk % _shape.ChunksX;
        var z = chunk / _shape.ChunksX;
        for (var row = Math.Max(0, z - 1); row <= Math.Min(_shape.ChunksZ - 1, z + 1); row++)
        {
            for (var column = Math.Max(0, x - 1); column <= Math.Min(_shape.ChunksX - 1, x + 1); column++)
            {
                var neighbour = (row * _shape.ChunksX) + column;
                if ((reach & Toward(column - x, row - z)) != 0 && !_isActive[neighbour])
                {
                    _isActive[neighbour] = true;
                    _chunks[Count++] = neighbour;
                }
            }
        }
    }
}
