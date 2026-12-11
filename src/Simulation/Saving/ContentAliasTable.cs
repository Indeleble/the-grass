using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Saving;

/// <summary>A content id that was renamed: what a save calls <see cref="OldTextId"/> is now <see cref="NewTextId"/>.</summary>
public sealed record ContentAlias(string Table, string OldTextId, string NewTextId);

/// <summary>The renames of content ids that a load may follow (ADR-0012 D11). The aliases are data.</summary>
public sealed class ContentAliasTable
{
    // Only looked up, never traversed, so its order cannot reach a result.
    private readonly Dictionary<(string Table, string TextId), string> _newNames = [];

    /// <summary>Throws <see cref="InvalidOperationException"/> on an id renamed twice or on a cycle.</summary>
    public ContentAliasTable(IEnumerable<ContentAlias> aliases)
    {
        var list = new List<ContentAlias>(aliases);
        foreach (var alias in list)
        {
            if (!_newNames.TryAdd((alias.Table, alias.OldTextId), alias.NewTextId))
            {
                throw new InvalidOperationException(
                    $"Content id '{alias.OldTextId}' of table '{alias.Table}' is renamed twice.");
            }
        }

        // In the order they were given, so that the error does not depend on the dictionary.
        foreach (var alias in list)
        {
            RejectCycle(alias);
        }
    }

    /// <summary>The name that <paramref name="textId"/> was renamed to, or null if it never was.</summary>
    public string? NewNameOf(string table, string textId) => _newNames.GetValueOrDefault((table, textId));

    private void RejectCycle(ContentAlias alias)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? textId = alias.OldTextId; textId is not null; textId = NewNameOf(alias.Table, textId))
        {
            if (!seen.Add(textId))
            {
                throw new InvalidOperationException(
                    $"The aliases of table '{alias.Table}' go round in a cycle through '{textId}'.");
            }
        }
    }
}
