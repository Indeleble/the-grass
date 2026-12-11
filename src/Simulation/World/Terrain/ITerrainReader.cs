using System;

namespace TheGrass.Simulation.World.Terrain;

/// <summary>Read-only access to the terrain grid for any process (ADR-0008 D8).</summary>
public interface ITerrainReader
{
    GridShape Shape { get; }

    Elevation Surface(CellIndex cell);

    CellOccupancy Occupancy(CellIndex cell);

    /// <summary>The surface plus the rise of the obstacle on the cell, which is what water sees.</summary>
    Elevation Effective(CellIndex cell);

    /// <returns>False if the face has no channel.</returns>
    bool TryGetChannel(FaceIndex face, out FaceChannelRow channel);

    /// <summary>Whether one of the four faces of the cell has a channel, which closes its column to digging
    /// and filling. Derived, never stored.</summary>
    bool IsColumnLocked(CellIndex cell);

    /// <summary>The channels of the faces owned by the cells of a chunk, by face.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk);

    /// <summary>The rises of the cells of a chunk, by cell.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk);

    StrataColumnView Column(CellIndex cell);

    /// <summary>The entities whose footprint touches the chunk, ascending and without repeats. Derived, never
    /// stored; valid until the next change of the index.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk);

    /// <summary>The last step that changed a group of layers of the chunk; 0 if none has.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group);

    /// <summary>The fills of the cells of a chunk, by cell and then from bottom to top.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk);

    /// <summary>Copies the square of a chunk, row by row, to the start of the destination.</summary>
    /// <exception cref="ArgumentException">A destination shorter than the cells of a chunk, or no layer.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">A chunk beyond the map.</exception>
    void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged;
}
