using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// A cell by its row-major position, <c>z * width + x</c>: the canonical order of the grid (ADR-0008 D1).
/// The upper bound depends on the map, so <see cref="GridShape"/> checks it.
/// </summary>
public readonly record struct CellIndex
{
    public CellIndex(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public int Value { get; }
}
