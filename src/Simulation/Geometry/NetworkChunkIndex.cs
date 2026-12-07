using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

public sealed class NetworkChunkIndex
{
    public NetworkChunkIndex(int chunksX, int chunksZ, int chunkSideMm) => throw new NotImplementedException();

    public void Add(long segmentId, ReadOnlyMemory<Mm2> axis) => throw new NotImplementedException();

    public void Replace(long segmentId, ReadOnlyMemory<Mm2> axis) => throw new NotImplementedException();

    public void Remove(long segmentId) => throw new NotImplementedException();

    public IReadOnlyList<long> SegmentsIn(int chunk) => throw new NotImplementedException();

    public AxisCandidate[] CandidatesNear(Mm2 point, int radiusMm) => throw new NotImplementedException();
}
