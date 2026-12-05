using System;

namespace TheGrass.Simulation.Hashing;

/// <summary>Writes a whole column of values at once (ADR-0006, D8).</summary>
public static class CanonicalBlock
{
    public static void WriteBlock<T>(this ICanonicalWriter writer, ReadOnlySpan<T> values)
        where T : unmanaged => throw new NotImplementedException();
}
