using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>The cells or faces an entity takes up on the grid (ADR-0008 D6). Never empty; whether it fits a
/// map is checked by whoever places it there.</summary>
public sealed class GridFootprint
{
    private readonly CellIndex[] _cells;
    private readonly FaceIndex[] _faces;

    private GridFootprint(CellIndex[] cells, FaceIndex[] faces)
    {
        if (cells.Length + faces.Length == 0)
        {
            throw new ArgumentException("A footprint takes up at least one cell or face.");
        }

        _cells = cells;
        _faces = faces;
    }

    public ReadOnlySpan<CellIndex> Cells => _cells;

    public ReadOnlySpan<FaceIndex> Faces => _faces;

    /// <exception cref="ArgumentException">No cells.</exception>
    public static GridFootprint OfCells(ReadOnlySpan<CellIndex> cells) => new(cells.ToArray(), []);

    /// <exception cref="ArgumentException">No faces.</exception>
    public static GridFootprint OfFaces(ReadOnlySpan<FaceIndex> faces) => new([], faces.ToArray());
}
