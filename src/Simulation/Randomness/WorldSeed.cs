using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>64-bit seed of a game, derived once from its seed text (ADR-0005).</summary>
public readonly record struct WorldSeed(ulong Value)
{
    public static WorldSeed FromText(ReadOnlySpan<char> text) => throw new NotImplementedException();
}
