using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The one function that gives the height of the ground to the camera, the ghost and the instances: bilinear between
/// cell centres over the replica of the relief (ADR-0017 D2).
/// </summary>
public sealed class TerrainHeightSampler
{
    // A universal unit conversion, not a design value: the relief is in 0.1 mm (ADR-0008 D2).
    private const float ElevationUnitsPerMetre = 10_000f;

    private readonly MirrorLayer<int> _relief;
    private readonly GridShape _shape;
    private readonly float _cellSideMetres;

    public TerrainHeightSampler(MirrorLayer<int> relief, GridShape shape, float cellSideMetres)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSideMetres);
        if (relief.ChunkCount != shape.ChunkCount)
        {
            throw new ArgumentException(
                $"The replica has {relief.ChunkCount} chunks and the map {shape.ChunkCount}.", nameof(relief));
        }

        _relief = relief;
        _shape = shape;
        _cellSideMetres = cellSideMetres;
    }

    /// <returns>The height in metres; outside the map, that of the nearest edge cell.</returns>
    public float HeightAt(WorldPoint point)
    {
        // Centres sit half a cell in; clamping makes the edge strip and the outside flat at the edge cell.
        var column = ClampedCoordinate(point.X, _shape.WidthCells, out var fractionX);
        var row = ClampedCoordinate(point.Z, _shape.HeightCells, out var fractionZ);
        var nextColumn = Math.Min(column + 1, _shape.WidthCells - 1);
        var nextRow = Math.Min(row + 1, _shape.HeightCells - 1);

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
        var side = _shape.ChunkSideCells;
        var chunk = ((row / side) * _shape.ChunksX) + (column / side);

        return _relief.Chunk(chunk)[((row % side) * side) + (column % side)];
    }
}
