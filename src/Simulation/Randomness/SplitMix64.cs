using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>Index mix of a keyed roll: the output of the public SplitMix64 generator (ADR-0005).</summary>
public static class SplitMix64
{
    /// <summary>Output number <paramref name="index"/> (from 0) of the sequence that starts at <paramref name="state"/>.</summary>
    public static ulong Output(ulong state, uint index) => throw new NotImplementedException();
}
