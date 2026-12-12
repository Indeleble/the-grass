using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Roads;

public sealed class RoadNetwork
{
    public RoadNetwork(int chunksX, int chunksZ, int chunkSideMm)
    {
    }

    public IReadOnlyList<RoadSectionId> SectionIds => throw new NotImplementedException();

    public RoadId AddRoad() => throw new NotImplementedException();

    public RoadNodeId AddNode(Mm2 position, int heightTenthMm) => throw new NotImplementedException();

    public RoadSectionId AddSection(in RoadSectionDraft draft) => throw new NotImplementedException();

    public RoadNode Node(RoadNodeId id) => throw new NotImplementedException();

    public RoadSection Section(RoadSectionId id) => throw new NotImplementedException();

    public ReadOnlySpan<RoadSectionId> SectionsOf(RoadId road) => throw new NotImplementedException();

    public IReadOnlyList<RoadSectionId> SectionsInChunk(int chunk) => throw new NotImplementedException();

    public void Transition(RoadSectionId id, RoadSectionState target) => throw new NotImplementedException();

    public void SetWaterCut(RoadSectionId id, bool isCut) => throw new NotImplementedException();

    public IReadOnlyList<RoadSectionId> Split(RoadSectionId id, ReadOnlySpan<RoadSectionDraft> parts) =>
        throw new NotImplementedException();

    public void RemoveSection(RoadSectionId id) => throw new NotImplementedException();

    public void WriteState<TContent>(ICanonicalWriter writer, IContentTable<TContent> types) =>
        throw new NotImplementedException();
}
