using System;
using System.Buffers;

namespace TheGrass.Simulation.Publication;

/// <summary>Where the large arrays of the publication come from, and go back to.</summary>
public class SnapshotArrayPools
{
    public virtual ArrayPool<T> ArraysOf<T>()
        where T : unmanaged => ArrayPool<T>.Shared;
}

/// <summary>
/// Every chunk of the replicated layers at one step, to start a replica from (ADR-0010 D4). It is too large for the
/// publication buffers, so it is built apart, between two steps, when the view asks for it.
/// </summary>
public sealed class FullSnapshot : SharedSnapshot
{
    internal FullSnapshot(long originStep)
    {
        OriginStep = originStep;
    }

    /// <summary>The replica applies only the chunks with a later version.</summary>
    public long OriginStep { get; }

    public ChunkDeltaSet Chunks => throw new NotImplementedException();
}
