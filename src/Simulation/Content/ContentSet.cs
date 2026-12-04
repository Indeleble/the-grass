using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace TheGrass.Simulation.Content;

/// <summary>Typed content of one load, built outside Simulation (ADR-0007).</summary>
public sealed record ContentSet(IReadOnlyDictionary<string, object> Tables, string Hash)
{
    // A private copy keeps the registry fixed during a game, and sorted so that walking it is deterministic.
    public IReadOnlyDictionary<string, object> Tables { get; } = Tables.ToImmutableSortedDictionary(StringComparer.Ordinal);

    /// <summary>Builds the set with the hash of its typed model.</summary>
    public static ContentSet Create(IReadOnlyDictionary<string, object> tables) => throw new NotImplementedException();
}
