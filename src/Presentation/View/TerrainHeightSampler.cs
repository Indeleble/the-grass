using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.View;

/// <summary>
/// The one function that gives the height of the ground to the camera, the ghost and the instances: bilinear between
/// cell centres over the replica of the relief (ADR-0017 D2).
/// </summary>
public sealed class TerrainHeightSampler
{
    public TerrainHeightSampler(MirrorLayer<int> relief, GridShape shape, float cellSideMetres)
    {
        ArgumentNullException.ThrowIfNull(relief);
        ArgumentNullException.ThrowIfNull(shape);
    }

    /// <returns>The height in metres; outside the map, that of the nearest edge cell.</returns>
    public float HeightAt(WorldPoint point) => throw new NotImplementedException();
}
