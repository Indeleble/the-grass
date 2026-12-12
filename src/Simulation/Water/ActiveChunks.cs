using System;
using System.Collections.Generic;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

/// <summary>
/// The chunks the solver computes (TR-agua-004): each one with water or inputs, and its neighbours in a 3 × 3
/// block. A refresh only looks at the chunks that were active, so that its cost follows them. Their order in the
/// list does not matter: each one is a partition that writes only its own cells.
/// </summary>
internal sealed class ActiveChunks
{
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
    /// Chooses the chunks from the previous ones that hold water or are in <paramref name="inputs"/>, and reports
    /// those that stop being active.
    /// </summary>
    public void Refresh(Predicate<int> holdsWater, IReadOnlyList<int> inputs, Action<int> deactivated)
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
            if (holdsWater(_previous[i]))
            {
                ActivateAround(_previous[i]);
            }
        }

        foreach (var chunk in inputs)
        {
            ActivateAround(chunk);
        }

        for (var i = 0; i < previousCount; i++)
        {
            if (!_isActive[_previous[i]])
            {
                deactivated(_previous[i]);
            }
        }
    }

    private void ActivateAround(int chunk)
    {
        var x = chunk % _shape.ChunksX;
        var z = chunk / _shape.ChunksX;
        for (var row = Math.Max(0, z - 1); row <= Math.Min(_shape.ChunksZ - 1, z + 1); row++)
        {
            for (var column = Math.Max(0, x - 1); column <= Math.Min(_shape.ChunksX - 1, x + 1); column++)
            {
                var neighbour = (row * _shape.ChunksX) + column;
                if (!_isActive[neighbour])
                {
                    _isActive[neighbour] = true;
                    _chunks[Count++] = neighbour;
                }
            }
        }
    }
}
