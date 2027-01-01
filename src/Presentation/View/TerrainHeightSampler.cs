using System;

namespace TheGrass.Presentation.View;

/// <summary>The size of the map as the view knows it: cells across and down, cells per chunk side and the cell side.</summary>
public readonly record struct TerrainHeightLayout(int WidthCells, int HeightCells, int ChunkSideCells, float CellSideMetres)
{
    /// <summary>The chunk that holds a cell, in row-major order of chunks.</summary>
    public int ChunkOf(int column, int row) => ((row / ChunkSideCells) * (WidthCells / ChunkSideCells)) + (column / ChunkSideCells);

    /// <summary>The position of a cell inside its chunk, in row-major order.</summary>
    public int IndexInChunk(int column, int row) => ((row % ChunkSideCells) * ChunkSideCells) + (column % ChunkSideCells);
}

/// <summary>
/// The one function that gives the height of the ground to the camera, the ghost and the instances: bilinear between
/// cell centres over the replica of the relief (ADR-0017 D2).
/// </summary>
public sealed class TerrainHeightSampler
{
    // A universal unit conversion, not a design value: the relief is in 0.1 mm (ADR-0008 D2).
    internal const float ElevationUnitsPerMetre = 10_000f;

    private readonly MirrorLayer<int> _relief;
    private readonly int _widthCells;
    private readonly int _heightCells;
    private readonly float _cellSideMetres;

    /// <exception cref="ArgumentException">The map is not whole chunks, or the replica has another number of them.</exception>
    public TerrainHeightSampler(MirrorLayer<int> relief, TerrainHeightLayout layout)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layout.ChunkSideCells, nameof(layout));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layout.CellSideMetres, nameof(layout));
        if (layout.WidthCells <= 0 || layout.HeightCells <= 0
            || layout.WidthCells % layout.ChunkSideCells != 0 || layout.HeightCells % layout.ChunkSideCells != 0)
        {
            throw new ArgumentException(
                $"A map of {layout.WidthCells} × {layout.HeightCells} cells is not whole chunks of {layout.ChunkSideCells}.",
                nameof(layout));
        }

        var chunkCount = (layout.WidthCells / layout.ChunkSideCells) * (layout.HeightCells / layout.ChunkSideCells);
        if (relief.ChunkCount != chunkCount)
        {
            throw new ArgumentException($"The replica has {relief.ChunkCount} chunks and the map {chunkCount}.", nameof(relief));
        }

        _relief = relief;
        (_widthCells, _heightCells, Layout) = (layout.WidthCells, layout.HeightCells, layout);
        _cellSideMetres = layout.CellSideMetres;
    }

    /// <summary>The size of the map the replica covers.</summary>
    internal TerrainHeightLayout Layout { get; }

    /// <returns>The height in metres; outside the map, that of the nearest edge cell.</returns>
    public float HeightAt(WorldPoint point)
    {
        // Centres sit half a cell in; clamping makes the edge strip and the outside flat at the edge cell.
        var column = ClampedCoordinate(point.X, _widthCells, out var fractionX);
        var row = ClampedCoordinate(point.Z, _heightCells, out var fractionZ);
        var nextColumn = Math.Min(column + 1, _widthCells - 1);
        var nextRow = Math.Min(row + 1, _heightCells - 1);

        var north = Mix(UnitsAt(column, row), UnitsAt(nextColumn, row), fractionX);
        var south = Mix(UnitsAt(column, nextRow), UnitsAt(nextColumn, nextRow), fractionX);

        return Mix(north, south, fractionZ) / ElevationUnitsPerMetre;
    }

    private static float Mix(float from, float to, float fraction) => from + ((to - from) * fraction);

    private int ClampedCoordinate(float metres, int cells, out float fraction)
    {
        var position = Math.Clamp((metres / _cellSideMetres) - 0.5f, 0f, cells - 1);
        var cell = (int)MathF.Floor(position);
        fraction = position - cell;

        return cell;
    }

    private int UnitsAt(int column, int row)
    {
        return _relief.Chunk(Layout.ChunkOf(column, row))[Layout.IndexInChunk(column, row)];
    }
}
