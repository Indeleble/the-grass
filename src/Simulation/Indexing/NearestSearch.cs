using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Indexing;

public interface ICandidateFilter<TId>
    where TId : unmanaged
{
    bool TryGetPosition(TId id, out Mm2 position);
}

public static class NearestSearch
{
    public static bool TryFindNearest<TId, TFilter>(
        ChunkIndex<TId> index, Mm2 origin, ref TFilter filter, out TId best)
        where TId : unmanaged, IComparable<TId>, IEquatable<TId>
        where TFilter : struct, ICandidateFilter<TId> => throw new NotImplementedException();
}
