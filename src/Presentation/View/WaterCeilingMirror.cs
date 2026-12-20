using System;
using TheGrass.Presentation.Camera;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// The highest water surface of each chunk as last published (ADR-0017 D12). It answers with the highest of the chunk
/// under the point and its eight neighbours, so that the camera is never under the water.
/// </summary>
public sealed class WaterCeilingMirror : IWaterSurfaceView
{
    private readonly int?[] _ceilings;
    private readonly int _chunksX;
    private readonly int _chunksZ;
    private readonly float _chunkSideMetres;

    /// <param name="layout">The layout of the map, the same the ground is sampled with.</param>
    public WaterCeilingMirror(TerrainHeightLayout layout)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(layout.ChunkSideCells, nameof(layout));
        _chunksX = layout.WidthCells / layout.ChunkSideCells;
        _chunksZ = layout.HeightCells / layout.ChunkSideCells;
        _chunkSideMetres = layout.ChunkSideCells * layout.CellSideMetres;
        _ceilings = new int?[_chunksX * _chunksZ];
    }

    /// <summary>Takes the water of <paramref name="publication"/>, which replaces the one before.</summary>
    public void Apply(StepPublication publication)
    {
        Array.Clear(_ceilings);
        foreach (ref readonly var row in publication.Rows<ChunkWaterCeilingRow>())
        {
            _ceilings[row.ChunkIndex] = row.MaxSurfaceUnits;
        }
    }

    /// <summary>Null always: a ceiling per chunk says nothing of the surface under a point, until there is water per cell.</summary>
    public float? SurfaceAt(WorldPoint point) => null;

    public float? CeilingAt(WorldPoint point)
    {
        var x = ChunkAt(point.X, _chunksX);
        var z = ChunkAt(point.Z, _chunksZ);
        int? highest = null;
        for (var row = Math.Max(z - 1, 0); row <= Math.Min(z + 1, _chunksZ - 1); row++)
        {
            for (var column = Math.Max(x - 1, 0); column <= Math.Min(x + 1, _chunksX - 1); column++)
            {
                var ceiling = _ceilings[(row * _chunksX) + column];
                if (ceiling is not null && (highest is null || ceiling > highest))
                {
                    highest = ceiling;
                }
            }
        }

        return highest / TerrainHeightSampler.ElevationUnitsPerMetre;
    }

    // Outside the map it is the edge chunk, as the ground is (TerrainHeightSampler).
    private int ChunkAt(float metres, int chunks) =>
        (int)Math.Clamp(MathF.Floor(metres / _chunkSideMetres), 0f, chunks - 1);
}
