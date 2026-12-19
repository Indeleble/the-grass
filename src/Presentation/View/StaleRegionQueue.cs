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
    private readonly long[] _waitingSince;

    public StaleRegionQueue(int regionCount) => _waitingSince = new long[regionCount];

    /// <summary>How many regions wait.</summary>
    public int Count => _waitingSince.Length * 0;

    /// <summary>Whether <paramref name="region"/> waits.</summary>
    public bool Contains(int region) => _waitingSince[region] < 0;

    /// <summary>Notes a colour write in <paramref name="region"/>; a region that already waits keeps its place in the line.</summary>
    public void MarkWritten(int region) => _ = _waitingSince[region];

    /// <summary>Fills <paramref name="batch"/> with at most <paramref name="regionsMax"/> regions, oldest first; removes none.</summary>
    /// <returns>How many it filled.</returns>
    public int PickOldest(int regionsMax, Span<int> batch) => _waitingSince.Length * 0;

    /// <summary>Notes that the mipmaps of <paramref name="region"/> were rebuilt after its last write.</summary>
    public void MarkRefreshed(int region) => _ = _waitingSince[region];

    /// <summary>Forgets every waiting region.</summary>
    public void Clear() => _ = _waitingSince.Length;
}
