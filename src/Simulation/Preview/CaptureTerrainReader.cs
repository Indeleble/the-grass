using System;
using System.Collections.Generic;
using TheGrass.Simulation.HydraulicWorks;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>
/// The terrain of a capture, read as the terrain of the state is. It answers only what a plan is priced with
/// (surface, column, occupancy, lock, canals and obstacles); a cell of a chunk that was not captured throws, because a
/// default would price a plan against a world that is not there. The rest is not captured and throws too.
/// </summary>
public sealed class CaptureTerrainReader : ITerrainReader
{
    private const string NotCaptured =
        "The capture does not hold it; its publication has to be extended, not given a default.";

    // Openings are thousandths (ADR-0020 D1): a ditch has no gate yet, so it is fully open.
    private const ushort FullyOpen = 1_000;

    private readonly WorldCapture _capture;
    private readonly FaceChannels _grid;
    private readonly IReadOnlySet<FaceIndex>? _planned;

    public CaptureTerrainReader(WorldCapture capture)
    {
        ArgumentNullException.ThrowIfNull(capture);
        _capture = capture;
        _grid = new(capture.Shape);
    }

    /// <param name="planned">Faces that will have a canal once the earlier traces of a plan are built; a live set.
    /// </param>
    internal CaptureTerrainReader(WorldCapture capture, IReadOnlySet<FaceIndex> planned)
        : this(capture)
    {
        _planned = planned;
    }

    public GridShape Shape => _capture.Shape;

    public Elevation Surface(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Surface(slot);

    public CellOccupancy Occupancy(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Occupancy(slot);

    public bool IsColumnLocked(CellIndex cell) => _capture.ChunkOf(cell, out var slot).IsColumnLocked(slot);

    public StrataColumnView Column(CellIndex cell) => _capture.ChunkOf(cell, out var slot).Column(slot, cell);

    public Elevation Effective(CellIndex cell)
    {
        var surface = Surface(cell);

        return _capture.TryGetCrown(cell, out var crown) && crown > surface.Units ? new(crown) : surface;
    }

    /// <remarks>The publication of the ditches carries no mouth mark, so the row never says it is an intake.
    /// A face of an earlier trace of the plan is told as a canal with no section.</remarks>
    public bool TryGetChannel(FaceIndex face, out FaceChannelRow channel)
    {
        if (_capture.TryGetCanal(face, out var canal))
        {
            var (owner, neighbour) = _grid.CellsOf(face);
            var ground = DitchBed.GroundOf(Surface(owner), Surface(neighbour));
            channel = new FaceChannelRow(
                face, checked((ushort)canal.WidthCm), ground.Units - canal.BedElevationUnits,
                checked((ushort)canal.LengthMm), FullyOpen, IsConduit: false);

            return true;
        }

        var isPlanned = _planned?.Contains(face) == true;
        channel = isPlanned ? new FaceChannelRow(face, 0, 0, 0, FullyOpen, IsConduit: false) : default;

        return isPlanned;
    }

    public ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group) =>
        throw new NotSupportedException(NotCaptured);

    public ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk) => throw new NotSupportedException(NotCaptured);

    public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
        where T : unmanaged => throw new NotSupportedException(NotCaptured);
}
