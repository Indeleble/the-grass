using System;
using System.Threading;

namespace TheGrass.Simulation.Tests.Support;

/// <summary>
/// Measures what a piece of work allocates once it has settled. The tiered JIT recompiles code during its first
/// calls, in the background and later still when other tests keep it busy, and that can put bytes on the measuring
/// thread that the code under test does not allocate in the steady state.
/// </summary>
internal static class AllocationProbe
{
    private const int WarmUpPasses = 200;
    private const int Attempts = 3;

    // The runtime promotes hot methods only after about 100 ms without new first-time compilations.
    private static readonly TimeSpan PromotionPause = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Bytes allocated by this thread over <paramref name="measuredPasses"/> calls of a warmed-up pass: zero as soon
    /// as one measurement is clean, otherwise the smallest of all of them. An allocation that repeats within a
    /// measurement shows in every one.
    /// </summary>
    /// <param name="pass">The work under test; it receives the number of the call, counting from zero.</param>
    public static long SteadyStateBytes(int measuredPasses, Action<int> pass)
    {
        var calls = 0;
        Repeat(pass, WarmUpPasses, ref calls);

        var smallest = long.MaxValue;
        for (var attempt = 0; attempt < Attempts && smallest > 0; attempt++)
        {
            Settle(pass, ref calls);

            var before = GC.GetAllocatedBytesForCurrentThread();
            Repeat(pass, measuredPasses, ref calls);
            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        return smallest;
    }

    private static void Settle(Action<int> pass, ref int calls)
    {
        Thread.Sleep(PromotionPause);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // A full collection may empty pools and caches: one unmeasured call fills them again.
        Repeat(pass, 1, ref calls);
    }

    private static void Repeat(Action<int> pass, int times, ref int calls)
    {
        for (var i = 0; i < times; i++)
        {
            pass(calls++);
        }
    }
}
