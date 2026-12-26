using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace TheGrass.Simulation.Tests.Architecture;

// The scan of the test assembly, shared by the fixture tests: it reads the whole assembly, so running it
// once per case costs more with every test added. A scan depends only on the assembly and the exemptions.
internal static class ForbiddenFixtureScans
{
    private static readonly ConcurrentDictionary<string, Lazy<IReadOnlyList<ForbiddenUse>>> ByExemptions =
        new(StringComparer.Ordinal);

    public static IReadOnlyList<ForbiddenUse> With(IReadOnlyCollection<string> floatStorageExemptions)
    {
        // A type name holds no line break, so two lists share a key only when they exempt the same types.
        var key = string.Join('\n', floatStorageExemptions.Order(StringComparer.Ordinal));

        return ByExemptions.GetOrAdd(key, _ => new Lazy<IReadOnlyList<ForbiddenUse>>(
            () => ForbiddenApiScanner.Scan(typeof(ForbiddenFixtureScans).Assembly, floatStorageExemptions),
            LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }
}
