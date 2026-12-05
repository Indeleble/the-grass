using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Content;

/// <summary>One typed entry as it is handed to a table.</summary>
public sealed record ContentEntry<T>(string TextId, T Value, string Origin);

/// <summary>
/// Entries are numbered by the ordinal order of their text id, so the integers depend only on the
/// set of ids (ADR-0007, Decision 9).
/// </summary>
public sealed class ContentTable<T> : IContentTable<T>, IHashedContentTable
{
    private readonly ContentEntry<T>[] _entries;
    private readonly string[] _textIds;

    public ContentTable(IEnumerable<ContentEntry<T>> entries)
    {
        _entries = entries.OrderBy(entry => entry.TextId, StringComparer.Ordinal).ToArray();
        _textIds = _entries.Select(entry => entry.TextId).ToArray();
        RejectMalformedTextIds(_entries);
        RejectRepeatedTextIds(_textIds);
    }

    public int Count => throw new NotImplementedException();

    public bool Contains(int id) => throw new NotImplementedException();

    public int IdOf(string textId)
    {
        var id = Array.BinarySearch(_textIds, textId, StringComparer.Ordinal);
        return id >= 0 ? id : throw new KeyNotFoundException($"Unknown content id '{textId}'.");
    }

    public T Get(int id) => _entries[id].Value;

    public string TextIdOf(int id) => _textIds[id];

    public string OriginOf(int id) => _entries[id].Origin;

    // The origin stays out: the hash describes the model, and the header records the mods apart.
    void IHashedContentTable.WriteCanonical(ContentHashWriter writer)
    {
        writer.WriteInteger(_entries.Length);
        foreach (var entry in _entries)
        {
            var record = entry.Value as IContentRecord
                ?? throw new InvalidOperationException(
                    $"Content entry '{entry.TextId}' (origin '{entry.Origin}') cannot be written to the content hash.");
            writer.WriteText(entry.TextId);
            record.WriteCanonical(writer);
        }
    }

    private static void RejectMalformedTextIds(ContentEntry<T>[] entries)
    {
        foreach (var entry in entries)
        {
            if (!IsWellFormed(entry.TextId))
            {
                throw new ArgumentException(
                    $"Content id '{entry.TextId}' (origin '{entry.Origin}') must be a non-empty text of a-z, 0-9 and '_'.");
            }
        }
    }

    private static bool IsWellFormed(string textId) =>
        textId.Length > 0 && textId.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '_');

    private static void RejectRepeatedTextIds(string[] sortedTextIds)
    {
        for (var i = 1; i < sortedTextIds.Length; i++)
        {
            if (string.Equals(sortedTextIds[i - 1], sortedTextIds[i], StringComparison.Ordinal))
            {
                throw new ArgumentException($"Content id '{sortedTextIds[i]}' is repeated.");
            }
        }
    }
}
