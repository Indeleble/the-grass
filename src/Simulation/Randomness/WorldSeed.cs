using System;

namespace TheGrass.Simulation.Randomness;

/// <summary>64-bit seed of a game, derived once from its seed text (ADR-0005).</summary>
public readonly record struct WorldSeed(ulong Value)
{
    /// <summary>The text is taken as given: the input layer trims and normalises it (ADR-0009 D7).</summary>
    public static WorldSeed FromText(ReadOnlySpan<char> text) => new(StableHash.OfText(text));
}
