using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Indexing;

/// <summary>What a query knows about the candidates and the index does not copy (ADR-0015, D1).</summary>
public interface ICandidateFilter<TId>
    where TId : unmanaged
{
    /// <summary>
    /// False if the candidate is not eligible. The position of an eligible one must lie in the chunk
    /// it is indexed under, or the search may stop before reaching it.
    /// </summary>
    bool TryGetPosition(TId id, out Mm2 position);
}

/// <summary>Ring search around an origin over a <see cref="ChunkIndex{TId}"/> (ADR-0015, D1 and D8).</summary>
public static class NearestSearch
{
    /// <summary>
    /// The winner is the minimum of (squared distance in mm², id), so it does not depend on the order
    /// of the visits. Without an eligible candidate it returns false and <c>default</c>.
    /// </summary>
    public static bool TryFindNearest<TId, TFilter>(
        ChunkIndex<TId> index, Mm2 origin, ref TFilter filter, out TId best)
        where TId : unmanaged, IComparable<TId>, IEquatable<TId>
        where TFilter : struct, ICandidateFilter<TId>
    {
        ArgumentNullException.ThrowIfNull(index);

        var search = new Search<TId>(index, origin);
        for (var ring = 0; ring <= search.LastRing && search.CanImproveIn(ring); ring++)
        {
            search.VisitRing(ring, ref filter);
        }

        best = search.Best;
        return search.Found;
    }

    private struct Search<TId>
        where TId : unmanaged, IComparable<TId>, IEquatable<TId>
    {
        private readonly ChunkIndex<TId> _index;
        private readonly Mm2 _origin;
        private readonly int _centreX;
        private readonly int _centreZ;
        private long _bestSquared;

        public Search(ChunkIndex<TId> index, Mm2 origin)
        {
            _index = index;
            _origin = origin;
            _centreX = Math.Clamp(origin.X / index.ChunkSideMm, 0, index.ChunksX - 1);
            _centreZ = Math.Clamp(origin.Z / index.ChunkSideMm, 0, index.ChunksZ - 1);
        }

        public bool Found { get; private set; }

        public TId Best { get; private set; }

        public readonly int LastRing => Math.Max(
            Math.Max(_centreX, _index.ChunksX - 1 - _centreX),
            Math.Max(_centreZ, _index.ChunksZ - 1 - _centreZ));

        // Nothing in a ring is closer than the whole chunks that lie between it and the centre one.
        // An equal distance still counts: it may come with a lower id.
        public readonly bool CanImproveIn(int ring)
        {
            var gap = (long)Math.Max(0, ring - 1) * _index.ChunkSideMm;
            return !Found || gap * gap <= _bestSquared;
        }

        public void VisitRing<TFilter>(int ring, ref TFilter filter)
            where TFilter : struct, ICandidateFilter<TId>
        {
            var lastZ = Math.Min(_index.ChunksZ - 1, _centreZ + ring);
            for (var z = Math.Max(0, _centreZ - ring); z <= lastZ; z++)
            {
                // The first and last rows of a ring are whole; the others only have their two ends.
                var stride = Math.Abs(z - _centreZ) == ring ? 1 : 2 * ring;
                for (var x = _centreX - ring; x <= _centreX + ring; x += stride)
                {
                    if (x >= 0 && x < _index.ChunksX)
                    {
                        VisitChunk((z * _index.ChunksX) + x, ref filter);
                    }
                }
            }
        }

        private void VisitChunk<TFilter>(int chunk, ref TFilter filter)
            where TFilter : struct, ICandidateFilter<TId>
        {
            foreach (var id in _index.InChunk(chunk))
            {
                if (filter.TryGetPosition(id, out var position))
                {
                    Offer(id, position);
                }
            }
        }

        private void Offer(TId id, Mm2 position)
        {
            long x = position.X - _origin.X;
            long z = position.Z - _origin.Z;
            var squared = (x * x) + (z * z);
            if (!Found || squared < _bestSquared || (squared == _bestSquared && id.CompareTo(Best) < 0))
            {
                Found = true;
                Best = id;
                _bestSquared = squared;
            }
        }
    }
}
