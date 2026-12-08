using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The only way from shapes to cells of the terrain grid (ADR-0016 D5).</summary>
public static class GridResolve
{
    // The side of a cell is a technical constant, not balance: changing it invalidates the water calibration
    // (ADR-0001 D1, ADR-0008 D1).
    public const int CellSizeMm = 2000;

    public static CellRowRun[] ShapeCells(ReadOnlySpan<Mm2> polygon, int cellsX, int cellsZ) =>
        throw new NotImplementedException();
}
