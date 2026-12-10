using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// One of the two faces a cell owns, <c>2 * cell + 0</c> east and <c>2 * cell + 1</c> south; its west and
/// north faces belong to its neighbours (ADR-0008 D4).
/// </summary>
public readonly record struct FaceIndex
{
    public FaceIndex(int value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public int Value { get; }
}
