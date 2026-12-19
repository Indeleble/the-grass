using System;
using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Presentation.View;

/// <summary>
/// Which regions have colour written whose mipmaps are not rebuilt yet, and which of them go first: the ones that have
/// waited longest, the lower index first among equals (story 037-3). No engine type and no allocation after the
/// constructor.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "A line of regions by age, not a System.Collections queue.")]
public sealed class StaleRegionQueue
{
    private const long NotWaiting = -1;

    // Per region: the order in which it began to wait, or NotWaiting. A rewrite does not renew it.
    private readonly long[] _waitingSince;
    private long _nextOrder;

    public StaleRegionQueue(int regionCount)
    {
        _waitingSince = new long[regionCount];
        Array.Fill(_waitingSince, NotWaiting);
    }

    /// <summary>How many regions wait.</summary>
    public int Count { get; private set; }

    /// <summary>Whether <paramref name="region"/> waits.</summary>
    public bool Contains(int region) => _waitingSince[region] != NotWaiting;

    /// <summary>Notes a colour write in <paramref name="region"/>; a region that already waits keeps its place in the line.</summary>
    public void MarkWritten(int region)
    {
        if (Contains(region))
        {
            return;
        }

        _waitingSince[region] = _nextOrder++;
        Count++;
    }

    /// <summary>Fills <paramref name="batch"/> with at most <paramref name="regionsMax"/> regions, oldest first; removes none.</summary>
    /// <returns>How many it filled.</returns>
    public int PickOldest(int regionsMax, Span<int> batch)
    {
        var wanted = Math.Min(Math.Min(regionsMax, Count), batch.Length);
        var filled = 0;
        while (filled < wanted)
        {
            batch[filled] = OldestOutside(batch[..filled]);
            filled++;
        }

        return filled;
    }

    /// <summary>Notes that the mipmaps of <paramref name="region"/> were rebuilt after its last write.</summary>
    public void MarkRefreshed(int region)
    {
        if (Contains(region))
        {
            _waitingSince[region] = NotWaiting;
            Count--;
        }
    }

    /// <summary>Forgets every waiting region.</summary>
    public void Clear()
    {
        Array.Fill(_waitingSince, NotWaiting);
        Count = 0;
    }

    // The scan runs by index and keeps the first of equals, so a tie goes to the lower index.
    private int OldestOutside(ReadOnlySpan<int> picked)
    {
        var oldest = -1;
        for (var region = 0; region < _waitingSince.Length; region++)
        {
            if (Contains(region) && !picked.Contains(region) && (oldest < 0 || _waitingSince[region] < _waitingSince[oldest]))
            {
                oldest = region;
            }
        }

        return oldest;
    }
}
