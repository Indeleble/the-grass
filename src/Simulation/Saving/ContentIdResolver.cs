using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Entities;

namespace TheGrass.Simulation.Saving;

/// <summary>A saved content id that this run cannot name, and the system that uses it.</summary>
public sealed record MissingContentId(string SystemId, string Table, string TextId);

/// <summary>
/// The one place that applies the policy on saved content ids (ADR-0012 D11): the id exists, or it was renamed, or
/// the load is rejected. It keeps every missing id, so that the rejection names them all.
/// </summary>
public sealed class ContentIdResolver
{
    private readonly ContentAliasTable _aliases;

    // Only looked up: per table, the load integer of a text id, or None.
    private readonly Dictionary<string, Func<string, int>> _tables = new(StringComparer.Ordinal);
    private readonly HashSet<MissingContentId> _missing = [];

    public ContentIdResolver(ContentAliasTable aliases) => _aliases = aliases;

    /// <summary>The missing ids found so far, ordered by system, table and id. A load with any is rejected.</summary>
    public IReadOnlyList<MissingContentId> Missing =>
        [.. _missing
            .OrderBy(missing => missing.SystemId, StringComparer.Ordinal)
            .ThenBy(missing => missing.Table, StringComparer.Ordinal)
            .ThenBy(missing => missing.TextId, StringComparer.Ordinal)];

    /// <summary>Makes the content of a table of this run resolvable.</summary>
    public void Register<T>(string table, IContentTable<T> content)
    {
        var textIds = new string[content.Count];
        for (var id = 0; id < textIds.Length; id++)
        {
            textIds[id] = content.TextIdOf(id);
        }

        // The ids of a content table are in ordinal order, so their index is the load integer.
        RegisterCodes(table, textId =>
        {
            var id = Array.BinarySearch(textIds, textId, StringComparer.Ordinal);
            return id >= 0 ? id : ContentRefColumn.None;
        });
    }

    /// <summary>
    /// Makes a table resolvable whose load integers are not places in an ordered list.
    /// <paramref name="codeOf"/> answers <see cref="ContentRefColumn.None"/> for an id it does not have.
    /// </summary>
    public void RegisterCodes(string table, Func<string, int> codeOf) => _tables.Add(table, codeOf);

    /// <summary>
    /// The load integers of the saved ids, in the same order. A missing id is recorded in <see cref="Missing"/> and
    /// gets <see cref="ContentRefColumn.None"/>. A repeated or unordered list is corrupt.
    /// </summary>
    public int[] Resolve(string systemId, string table, IReadOnlyList<string> savedTextIds)
    {
        ContentIdList.ThrowIfCorrupt(savedTextIds);

        var codeOf = _tables.GetValueOrDefault(table, _ => ContentRefColumn.None);
        var loadIds = new int[savedTextIds.Count];
        for (var i = 0; i < loadIds.Length; i++)
        {
            loadIds[i] = LoadIdOf(codeOf, table, savedTextIds[i]);
            if (loadIds[i] == ContentRefColumn.None)
            {
                _missing.Add(new MissingContentId(systemId, table, savedTextIds[i]));
            }
        }

        return loadIds;
    }

    // The aliases have no cycles, so the chain ends.
    private int LoadIdOf(Func<string, int> codeOf, string table, string savedTextId)
    {
        for (string? textId = savedTextId; textId is not null; textId = _aliases.NewNameOf(table, textId))
        {
            var id = codeOf(textId);
            if (id != ContentRefColumn.None)
            {
                return id;
            }
        }

        return ContentRefColumn.None;
    }
}
