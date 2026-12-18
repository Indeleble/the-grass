using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>The terrain of a capture, read as the terrain of the state is.</summary>
public sealed class CaptureTerrainReader : ITerrainReader
{
    public CaptureTerrainReader(WorldCapture capture)
    {
    }

    public GridShape Shape => throw new NotSupportedException();

    public Elevation Surface(CellIndex cell) => default;

    public CellOccupancy Occupancy(CellIndex cell) => default;

    public Elevation Effective(CellIndex cell) => throw new NotSupportedException();

    public bool TryGetChannel(FaceIndex face, out FaceChannelRow channel) => throw new NotSupportedException();

    public bool IsColumnLocked(CellIndex cell) => false;

    public ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk) => throw new NotSupportedException();

    public ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk) => throw new NotSupportedException();

    public StrataColumnView Column(CellIndex cell) => default;

    public ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk) => throw new NotSupportedException();

    public long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group) => throw new NotSupportedException();

    public ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk) => throw new NotSupportedException();

    public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged => throw new NotSupportedException();
}
