using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Simulation.Preview;

/// <summary>The road network of a capture, read as the network of the state is.</summary>
public sealed class CaptureRoadReader : IRoadNetworkReader
{
    public CaptureRoadReader(WorldCapture capture)
    {
    }

    public RoadNode Node(RoadNodeId id) => default;

    public RoadSection Section(RoadSectionId id) => default;

    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => default;

    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => [];
}
