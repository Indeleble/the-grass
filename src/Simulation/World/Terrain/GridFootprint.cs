using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The cells or faces an entity takes up on the grid (ADR-0008 D6).</summary>
public sealed class GridFootprint
{
    public static GridFootprint OfCells(ReadOnlySpan<CellIndex> cells) => throw new NotImplementedException();

    public static GridFootprint OfFaces(ReadOnlySpan<FaceIndex> faces) => throw new NotImplementedException();
}
