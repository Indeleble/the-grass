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
    internal FullSnapshot(long originStep, SnapshotArrayPools pools)
    {
        OriginStep = originStep;
        Chunks = new ChunkDeltaSet(pools);
    }

    /// <summary>The replica applies only the chunks with a later version.</summary>
    public long OriginStep { get; }

    /// <summary>Cannot be read once the view has released every publication that references the snapshot.</summary>
    public ChunkDeltaSet Chunks { get; }

    protected override void ReturnStorage() => Chunks.ReturnArrays();
}

/// <summary>
/// Remembers what the view has asked for: one snapshot per request, kept until a publication that references it is on
/// its way to the view.
/// </summary>
internal sealed class FullSnapshotRequest
{
    // True from the moment a request is met until the view releases it.
    private bool _met;

    // Whether the pending one is in a buffer that has not left for the view.
    private bool _isWaiting;

    public FullSnapshot? Pending { get; private set; }

    /// <summary>True if a snapshot has to be built for <paramref name="interest"/>.</summary>
    /// <param name="interest">What the view asks for now.</param>
    /// <param name="wasReleased">Whether it stopped asking since the last call, even if it asks again by now.</param>
    public bool IsUnmet(ViewInterest interest, bool wasReleased)
    {
        _met &= interest.NeedsFullSnapshot && !wasReleased;
        return interest.NeedsFullSnapshot && !_met;
    }

    public void Meet(FullSnapshot snapshot)
    {
        // The view asked again before the previous one reached it: that one is of no use.
        Pending?.Retire();
        Pending = snapshot;
        _isWaiting = false;
        _met = true;
    }

    public void Delivered()
    {
        Pending?.Retire();
        Pending = null;
        _isWaiting = false;
    }

    public void Waits() => _isWaiting = Pending is not null;

    /// <summary>The last buffer written has left, now or before: a snapshot that was waiting in it went too.</summary>
    public void BufferLeft()
    {
        if (_isWaiting)
        {
            Delivered();
        }
    }
}
