using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>The queries a plan evaluator makes of the network (ADR-0016 D8).</summary>
public sealed partial class RoadNetwork : IRoadNetworkReader
{
    public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => _axes[RowOf(_sections, id)];

    // The chunk index holds no section in a final state, so none can be given.
    public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max)
    {
        var found = new SortedSet<RoadSectionId>();
        var (west, east) = ChunkRange(min.X, max.X, _chunksX);
        var (north, south) = ChunkRange(min.Z, max.Z, _chunksZ);
        for (var z = north; z <= south; z++)
        {
            for (var x = west; x <= east; x++)
            {
                found.UnionWith(SectionsInChunk((z * _chunksX) + x));
            }
        }

        return [.. found];
    }

    // A chunk includes its borders, so the chunk a coordinate divides into always holds what is there.
    private (int First, int Last) ChunkRange(int from, int to, int count) =>
        (Math.Clamp(from / _chunkSideMm, 0, count - 1), Math.Clamp(to / _chunkSideMm, 0, count - 1));
}
