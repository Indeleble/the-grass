using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The hash of everything the generation exposes, in a fixed order (ADR-0009 D11).</summary>
internal static class ValleyHash
{
    public static ulong Of(ValleyContent content) => throw new NotImplementedException(content.ToString());
}
