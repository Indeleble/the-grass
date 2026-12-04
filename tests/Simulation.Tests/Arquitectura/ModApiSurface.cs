using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Tests.Arquitectura;

/// <summary>Text form of a public API surface, one line per type and per member (ADR-0021 D6).</summary>
internal static class ModApiSurface
{
    public static IReadOnlyList<string> Describe(IEnumerable<Type> types) => throw new NotImplementedException();

    public static void AssertMatches(IReadOnlyList<string> golden, IReadOnlyList<string> actual) =>
        throw new NotImplementedException();
}
