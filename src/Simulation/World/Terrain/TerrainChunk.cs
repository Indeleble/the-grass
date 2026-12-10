using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>A square block of cells of the grid, numbered by rows over the chunks (ADR-0008 D5).</summary>
public readonly record struct TerrainChunk
{
    public TerrainChunk(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public int Value { get; }
}
