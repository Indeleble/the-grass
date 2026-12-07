using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The eight steps from a cell, in ascending order of the index of the cell they reach.</summary>
public enum StepDirection
{
    NorthWest,
    North,
    NorthEast,
    West,
    East,
    SouthWest,
    South,
    SouthEast,
}

/// <summary>
/// Which faces carry a wall. Each cell owns its east and south faces; east is +X and south is +Z (ADR-0008 D4).
/// </summary>
public interface IWallFaces
{
    bool HasEastWall(int x, int z);

    bool HasSouthWall(int x, int z);
}

/// <summary>The primitives of a step between neighbouring cells (ADR-0016 D10, ADR-0014 D2).</summary>
public static class StepGeometry
{
    public static ReadOnlySpan<StepDirection> Directions => throw new NotImplementedException();

    public static (int X, int Z) Offset(StepDirection direction) => throw new NotImplementedException();

    public static int LengthMm(StepDirection direction) => throw new NotImplementedException();

    public static bool IsOpen(IWallFaces walls, int x, int z, StepDirection direction) =>
        throw new NotImplementedException();
}
