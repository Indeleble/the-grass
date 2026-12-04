using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Stable hash of content ids, purposes and the seed text (ADR-0005).</summary>
public static class StableHash
{
    public static ulong OfText(ReadOnlySpan<char> text) => throw new NotImplementedException();
}
