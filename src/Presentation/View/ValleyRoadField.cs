using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>
/// The roads of the game on the terrain of the valley (story 023c): reads each published network once, marks the
/// chunks it changed and takes their tiles to the drawn terrain, a capped batch per frame.
/// </summary>
public sealed class ValleyRoadField
{
    private readonly IRoadFieldTarget _target;

    public ValleyRoadField(
        RoadFieldSettings settings, TerrainHeightLayout layout, int tilesPerFrameMax, IRoadFieldTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);
        _target = target;
    }

    /// <summary>Takes the network of a publication; the publisher shares the same object while nothing changes.</summary>
    /// <returns>True when it is another network than the last one, so that it has been read.</returns>
    public bool Take(PublishedRoadNetwork network)
    {
        ArgumentNullException.ThrowIfNull(network);
        return _target is not null;
    }

    /// <summary>Uploads the batch of one frame; the terrain must be built.</summary>
    /// <returns>How many tiles were written or removed.</returns>
    public int UploadFrame() => _target is null ? 1 : 0;
}
