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
    // The side of a cell is a technical constant, not balance: changing it invalidates the water calibration
    // (ADR-0001 D1, ADR-0008 D1). The diagonal is 2000 * sqrt 2 rounded to the millimetre (ADR-0016 D10).
    private const int CellSizeMm = 2000;
    private const int DiagonalLengthMm = 2828;

    public static ReadOnlySpan<StepDirection> Directions =>
    [
        StepDirection.NorthWest, StepDirection.North, StepDirection.NorthEast, StepDirection.West,
        StepDirection.East, StepDirection.SouthWest, StepDirection.South, StepDirection.SouthEast,
    ];

    /// <summary>The cells moved in X (east) and Z (south) by one step.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The direction is not one of the eight.</exception>
    public static (int X, int Z) Offset(StepDirection direction) => direction switch
    {
        StepDirection.NorthWest => (-1, -1),
        StepDirection.North => (0, -1),
        StepDirection.NorthEast => (1, -1),
        StepDirection.West => (-1, 0),
        StepDirection.East => (1, 0),
        StepDirection.SouthWest => (-1, 1),
        StepDirection.South => (0, 1),
        StepDirection.SouthEast => (1, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown step direction."),
    };

    /// <summary>The horizontal distance between the centres of the two cells.</summary>
    public static int LengthMm(StepDirection direction)
    {
        var (dx, dz) = Offset(direction);

        return dx == 0 || dz == 0 ? CellSizeMm : DiagonalLengthMm;
    }

    /// <summary>
    /// Whether no wall cuts the step from the cell (x, z). Only walls are looked at: what occupies a cell does not
    /// close a diagonal beside it. Both ends of the step have to be inside the map.
    /// </summary>
    public static bool IsOpen(IWallFaces walls, int x, int z, StepDirection direction)
    {
        var (dx, dz) = Offset(direction);
        var west = Math.Min(x, x + dx);
        var north = Math.Min(z, z + dz);

        if (dz == 0)
        {
            return !walls.HasEastWall(west, z);
        }

        return dx == 0 ? !walls.HasSouthWall(x, north) : IsCornerClear(walls, west, north);
    }

    // The four faces that meet at the corner shared by the cells (west, north) to (west + 1, north + 1).
    private static bool IsCornerClear(IWallFaces walls, int west, int north) =>
        !walls.HasEastWall(west, north)
        && !walls.HasEastWall(west, north + 1)
        && !walls.HasSouthWall(west, north)
        && !walls.HasSouthWall(west + 1, north);
}
