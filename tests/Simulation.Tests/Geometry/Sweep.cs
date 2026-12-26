using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// A random sweep over cases already drawn, in order, from a seeded generator: the threads change nothing
// but the time.
internal static class Sweep
{
    private const int Threads = 8;

    // The check gives null when a case passes. The failure reported is that of the first case drawn.
    public static void Check<T>(IReadOnlyList<T> cases, Func<T, int, string?> failureOf)
    {
        var failures = new string?[cases.Count];
        Parallel.For(
            0,
            cases.Count,
            new ParallelOptions { MaxDegreeOfParallelism = Threads },
            i => failures[i] = failureOf(cases[i], i));

        var first = failures.FirstOrDefault(failure => failure is not null);
        Assert.True(first is null, first);
    }
}
