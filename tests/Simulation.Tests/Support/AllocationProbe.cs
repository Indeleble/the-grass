using System;

namespace TheGrass.Simulation.Tests.Support;

internal static class AllocationProbe
{
    /// <summary>Bytes allocated by this thread over <paramref name="measuredPasses"/> calls of a warmed-up pass.</summary>
    /// <param name="pass">The work under test; it receives the number of the call, counting from zero.</param>
    public static long SteadyStateBytes(int measuredPasses, Action<int> pass)
    {
        // Same recipe as the tests it replaces: two warm-up calls and a single measurement.
        pass(0);
        pass(1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 2; call < 2 + measuredPasses; call++)
        {
            pass(call);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
