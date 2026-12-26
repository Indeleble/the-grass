using System;

namespace TheGrass.Presentation.Tests.Support;

/// <summary>
/// Steadies a measurement of allocated bytes. While other threads allocate, the runtime's counter can move by a few
/// KB around code that reserves nothing; what the code under test does reserve shows in every window.
/// </summary>
internal static class AllocationWindows
{
    private const int Windows = 5;

    /// <summary>The smallest reading of a few windows, stopping at the first clean one.</summary>
    /// <param name="window">
    /// Returns the bytes of one window. It must build and warm up its own subject, so that a reservation made once in
    /// a subject's life shows in every window.
    /// </param>
    public static long Smallest(Func<long> window)
    {
        var smallest = long.MaxValue;
        for (var i = 0; i < Windows && smallest > 0; i++)
        {
            smallest = Math.Min(smallest, window());
        }

        return smallest;
    }
}
