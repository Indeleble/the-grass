using System;

namespace TheGrass.Simulation.Geometry;

/// <summary>The cells of a road (ADR-0016 D4).</summary>
public static class PathFootprint
{
    public static CellRowRun[] Cells(
        ReadOnlySpan<Mm2[]> polygons, ReadOnlySpan<Mm2[]> axes, int cellsX, int cellsZ) =>
        throw new NotImplementedException();
}
