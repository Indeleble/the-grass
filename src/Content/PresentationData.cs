using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The typed presentation data of a load, which the simulation never receives (ADR-0007, Decision 11).</summary>
public sealed class PresentationData
{
    private PresentationData(IEnumerable<KeyValuePair<string, object>> tables) =>
        Tables = tables.ToImmutableSortedDictionary(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, object> Tables { get; }

    /// <summary>
    /// Splits what has been loaded: the presentation tables stay out of the content set and out of its hash.
    /// </summary>
    /// <param name="typed">Every typed table and file of parameters.</param>
    /// <param name="presentationTables">The names of those that hold presentation data.</param>
    /// <param name="loadOrder">The origins that are part of the hash of the simulation.</param>
    internal static LoadedContent Deliver(
        IReadOnlyDictionary<string, object> typed,
        IReadOnlySet<string> presentationTables,
        IReadOnlyList<string> loadOrder,
        IReadOnlyList<LayerWithError> withError)
    {
        var apart = typed.ToLookup(table => presentationTables.Contains(table.Key));
        var simulation = apart[false].ToDictionary(table => table.Key, table => table.Value, StringComparer.Ordinal);
        return new LoadedContent(ContentSet.Create(simulation, loadOrder), withError, new PresentationData(apart[true]));
    }

    // A mod that only changes presentation data is no part of the simulation, so neither of its hash.
    internal static IReadOnlyList<string> SimulationOrigins(
        IReadOnlyList<string> loadOrder, IReadOnlyList<SourcedLayer> mods, IReadOnlySet<string> presentationTables)
    {
        var presentationOnly = mods
            .Where(mod => mod.Changes.Count > 0 && mod.Changes.All(change => presentationTables.Contains(change.Table)))
            .Select(mod => mod.Origin)
            .ToHashSet(StringComparer.Ordinal);
        return [.. loadOrder.Where(origin => !presentationOnly.Contains(origin))];
    }
}
