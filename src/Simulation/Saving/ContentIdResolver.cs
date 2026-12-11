using System;
using System.Collections.Generic;
using TheGrass.Simulation.Content;

namespace TheGrass.Simulation.Saving;

/// <summary>A saved content id that this run cannot name, and the system that uses it.</summary>
public sealed record MissingContentId(string SystemId, string Table, string TextId);

/// <summary>
/// The one place that applies the policy on saved content ids (ADR-0012 D11): the id exists, or it was renamed, or
/// the load is rejected. It keeps every missing id, so that the rejection names them all.
/// </summary>
public sealed class ContentIdResolver
{
    public ContentIdResolver(ContentAliasTable aliases) => throw new NotImplementedException();

    /// <summary>The missing ids found so far, ordered by system, table and id. A load with any is rejected.</summary>
    public IReadOnlyList<MissingContentId> Missing => throw new NotImplementedException();

    /// <summary>Makes the content of a table of this run resolvable.</summary>
    public void Register<T>(string table, IContentTable<T> content) => throw new NotImplementedException();

    /// <summary>
    /// The load integers of the saved ids, in the same order. A missing id is recorded in <see cref="Missing"/> and
    /// gets <see cref="Entities.ContentRefColumn.None"/>.
    /// </summary>
    public int[] Resolve(string systemId, string table, IReadOnlyList<string> savedTextIds) =>
        throw new NotImplementedException();
}
