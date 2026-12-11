using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>
/// The size of the terrain grid and the arithmetic between positions, cells, faces and chunks (ADR-0008 D1,
/// D4 and D5). The side of a cell is <see cref="GridResolve.CellSizeMm"/>.
/// </summary>
public sealed record GridShape
{
    private const int FacesPerCell = 2;

    /// <exception cref="ArgumentOutOfRangeException">A side that is not positive, or a map whose faces do not
    /// fit an index.</exception>
    /// <exception cref="ArgumentException">A side of the map that is not a multiple of the chunk side.</exception>
    public GridShape(int widthCells, int heightCells, int chunkSideCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthCells);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightCells);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSideCells);
        ThrowIfNotWholeChunks(widthCells, chunkSideCells, nameof(widthCells));
        ThrowIfNotWholeChunks(heightCells, chunkSideCells, nameof(heightCells));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            (long)widthCells * heightCells, int.MaxValue / FacesPerCell, nameof(heightCells));

        WidthCells = widthCells;
        HeightCells = heightCells;
        ChunkSideCells = chunkSideCells;
    }

    public int WidthCells { get; }

    public int HeightCells { get; }

    public int ChunkSideCells { get; }

    public int CellCount => WidthCells * HeightCells;

    public int FaceCount => CellCount * FacesPerCell;

    public int ChunksX => WidthCells / ChunkSideCells;

    public int ChunksZ => HeightCells / ChunkSideCells;

    public int ChunkCount => ChunksX * ChunksZ;

    public CellIndex IndexOf(GridCell cell)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cell.X, nameof(cell));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.X, WidthCells, nameof(cell));
        ArgumentOutOfRangeException.ThrowIfNegative(cell.Z, nameof(cell));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Z, HeightCells, nameof(cell));

        return new CellIndex((cell.Z * WidthCells) + cell.X);
    }

    public GridCell CellAt(CellIndex cell)
    {
        ThrowIfBeyondTheMap(cell);

        return new GridCell(cell.Value % WidthCells, cell.Value / WidthCells);
    }

    public CellIndex CellContaining(Mm2 position)
    {
        // The division rounds towards zero: a position just west or north of the map would land in it.
        ArgumentOutOfRangeException.ThrowIfNegative(position.X, nameof(position));
        ArgumentOutOfRangeException.ThrowIfNegative(position.Z, nameof(position));

        return IndexOf(new GridCell(position.X / GridResolve.CellSizeMm, position.Z / GridResolve.CellSizeMm));
    }

    public FaceIndex EastFace(CellIndex cell)
    {
        ThrowIfBeyondTheMap(cell);

        return new FaceIndex(cell.Value * FacesPerCell);
    }

    public FaceIndex SouthFace(CellIndex cell) => new(EastFace(cell).Value + 1);

    // The inverse of the numbering of the faces: two per cell, the east one first.
    internal static CellIndex CellOwning(FaceIndex face) => new(face.Value / FacesPerCell);

    public TerrainChunk ChunkOf(CellIndex cell)
    {
        var position = CellAt(cell);

        return new TerrainChunk((position.Z / ChunkSideCells * ChunksX) + (position.X / ChunkSideCells));
    }

    private static void ThrowIfNotWholeChunks(int sideCells, int chunkSideCells, string parameter)
    {
        if (sideCells % chunkSideCells != 0)
        {
            throw new ArgumentException(
                $"{sideCells} cells are not a multiple of the chunk side, {chunkSideCells}.", parameter);
        }
    }

    private void ThrowIfBeyondTheMap(CellIndex cell) =>
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell.Value, CellCount, nameof(cell));
}
