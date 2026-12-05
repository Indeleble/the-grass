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
    public static ContentSet Create(IReadOnlyDictionary<string, object> tables)
    {
        var set = new ContentSet(tables, string.Empty);

        // Hashing the private copy: it is the one with a stable order.
        return set with { Hash = ContentHashWriter.HashOf(set.Tables) };
    }

    /// <summary>Builds the set with the compound hash: the typed model and the order its layers were loaded in.</summary>
    public static ContentSet Create(IReadOnlyDictionary<string, object> tables, IReadOnlyList<string> loadOrder)
    {
        var set = Create(tables);
        var compound = new Dictionary<string, object> { ["load_order"] = new LoadOrder(set.Hash, loadOrder) };
        return set with { Hash = ContentHashWriter.HashOf(compound) };
    }

    // Written as a table of its own so that the compound hash goes through the same canonical writer.
    private sealed class LoadOrder(string modelHash, IReadOnlyList<string> origins) : IHashedContentTable
    {
        public void WriteCanonical(ContentHashWriter writer)
        {
            writer.WriteText(modelHash);
            writer.WriteInteger(origins.Count);
            foreach (var origin in origins)
            {
                writer.WriteText(origin);
            }
        }
    }
}
