using System;

namespace TheGrass.Simulation.Numerics;

/// <summary>Integer apportionment of a total whose parts always add up to it (ADR-0004).</summary>
public static class Apportion
{
    /// <summary>Splits <paramref name="total"/> into parts proportional to the weights.</summary>
    public static void Split(long total, ReadOnlySpan<long> weights, Span<long> parts) =>
        throw new NotImplementedException();
}
