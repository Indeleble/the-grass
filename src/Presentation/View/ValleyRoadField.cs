using System;
using System.Collections.Generic;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// The roads of the game on the terrain of the valley (story 023c): reads each published network once, marks the
/// chunks it changed and takes their tiles to the drawn terrain, a capped batch per frame.
/// </summary>
public sealed class ValleyRoadField
{
    private readonly RoadFieldTracker _tracker;
    private readonly RoadFieldUploadPump _pump;
    private readonly IRoadFieldTarget _target;
    private readonly int? _footbridgeTypeId;
    private PublishedRoadNetwork? _last;
    private IReadOnlyList<RoadFieldSection> _drawn = [];

    public ValleyRoadField(
        RoadFieldSettings settings, TerrainHeightLayout layout, int tilesPerFrameMax, IRoadFieldTarget target,
        int? footbridgeTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        var (chunksX, chunksZ) = (layout.WidthCells / layout.ChunkSideCells, layout.HeightCells / layout.ChunkSideCells);
        _tracker = new RoadFieldTracker(settings, chunksX, chunksZ);
        _pump = new RoadFieldUploadPump(settings, chunksX, chunksZ, tilesPerFrameMax);
        (_target, _footbridgeTypeId) = (target, footbridgeTypeId);
    }

    /// <summary>The last network taken, null before the first one.</summary>
    public PublishedRoadNetwork? Network => _last;

    /// <summary>Takes the network of a publication; the publisher shares the same object while nothing changes.</summary>
    /// <returns>True when it is another network than the last one, so that it has been read.</returns>
    public bool Take(PublishedRoadNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        if (ReferenceEquals(network, _last))
        {
            return false;
        }

        _last = network;
        _drawn = RoadFieldSection.DrawnIn(network, _footbridgeTypeId);
        _pump.Mark(_tracker.Update(_drawn));
        return true;
    }

    /// <summary>Uploads the batch of one frame; the terrain must be built.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame() => _pump.UploadFrame(_drawn, _target);
}
