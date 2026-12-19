using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// The terrain of a capture, read as the terrain of the state is. It answers only what a plan is priced with
/// (surface, column, occupancy, lock); a cell of a chunk that was not captured throws, because a default would
/// price a plan against a world that is not there. The rest is not captured and throws too.
/// </summary>
public sealed class CaptureTerrainReader : ITerrainReader
{
    private const string NotCaptured = "The capture does not hold it; its publication has to be extended, not given a default.";

    private readonly WorldCapture _capture;

    public CaptureTerrainReader(WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        _capture = capture;
    }

    public GridShape Shape => _capture.Shape;

    public Elevation Surface(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Surface(slot);

    public CellOccupancy Occupancy(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Occupancy(slot);

    public bool IsColumnLocked(CellIndex cell) => _capture.ChunkOf(cell, out var slot).IsColumnLocked(slot);

    public StrataColumnView Column(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Column(slot, cell);

    public Elevation Effective(CellIndex cell) => throw new NotSupportedException(NotCaptured);

    public bool TryGetChannel(FaceIndex face, out FaceChannelRow channel) => throw new NotSupportedException(NotCaptured);

    public ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group) => throw new NotSupportedException(NotCaptured);

    public ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged => throw new NotSupportedException(NotCaptured);
}
