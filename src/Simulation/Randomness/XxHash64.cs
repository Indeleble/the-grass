using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Own implementation of the public xxHash64 function (ADR-0005).</summary>
public static class XxHash64
{
    public static ulong Hash(ReadOnlySpan<byte> data, ulong seed) => throw new NotImplementedException();
}
