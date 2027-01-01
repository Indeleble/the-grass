using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// What a plan evaluator may read of the road network, from the state or from a capture (ADR-0016 D8). Only
/// queries: nothing here can change the network.
/// </summary>
public interface IRoadNetworkReader
{
    RoadNode Node(RoadNodeId id);

    RoadSection Section(RoadSectionId id);

    /// <summary>The sampled axis of a section, from its start node to its end node.</summary>
    ReadOnlyMemory<Mm2> Axis(RoadSectionId id);

    /// <summary>
    /// The sections not in a final state whose axis may pass through the box, in ascending id order. It may
    /// give more than those (all the sections of the chunks the box touches), never fewer.
    /// </summary>
    IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max);

    /// <summary>The pillars of a footbridge section, in the order the network was given them (roads rule 9);
    /// none for any other section.</summary>
    ReadOnlySpan<FootbridgePier> PiersOf(RoadSectionId id) => default;
}
