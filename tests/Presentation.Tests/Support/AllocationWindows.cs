using System;

namespace TheGrass.Presentation.Tests.Support;

/// <summary>
/// Steadies a measurement of allocated bytes. The runtime's counter has been seen to move by a few KB around code
/// that reserves nothing while other threads allocated; the cause is inferred, not checked. A reservation made in
/// every window is reported; bytes that miss any one window are not.
/// </summary>
internal static class AllocationWindows
{
    private const int Windows = 5;

    /// <summary>The smallest reading of a few windows, stopping at the first clean one.</summary>
    /// <param name="window">
    /// Returns the bytes of one window. It must build and warm up its own subject, so that a reservation made once in
    /// a subject's life, inside the measured part, shows in every window.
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
