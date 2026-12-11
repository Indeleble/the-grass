using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Saving;

/// <summary>
/// The list of content text ids that a section writes in front of the references to it, which are positions in the
/// list (ADR-0012 D1).
/// </summary>
public static class ContentIdList
{
    /// <summary>Writes the ids once each, in ordinal order and behind their count.</summary>
    public static void Write(ICanonicalWriter writer, IEnumerable<string> textIds)
    {
        var sorted = textIds.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        writer.WriteCount(sorted.Length);
        foreach (var textId in sorted)
        {
            writer.Write(textId);
        }
    }

    /// <summary>Reads a list, rejecting as corrupt one that is not in strictly increasing ordinal order.</summary>
    public static string[] Read(ICanonicalReader reader)
    {
        var textIds = new string[reader.ReadCount()];
        for (var i = 0; i < textIds.Length; i++)
        {
            textIds[i] = reader.ReadString();
        }

        ThrowIfCorrupt(textIds);
        return textIds;
    }

    /// <summary>
    /// The load integer of the reference saved as <paramref name="position"/>; a position outside the list is
    /// corrupt. The position of a row that names no content stays as it is.
    /// </summary>
    public static int LoadIdAt(ReadOnlySpan<int> loadIds, int position)
    {
        if (position == ContentRefColumn.None)
        {
            return ContentRefColumn.None;
        }

        return (uint)position < (uint)loadIds.Length
            ? loadIds[position]
            : throw new InvalidDataException(
                $"Content reference {position} is outside a list of {loadIds.Length} ids.");
    }

    // A repeated id and an unordered list are both something no save writes.
    internal static void ThrowIfCorrupt(IReadOnlyList<string> textIds)
    {
        for (var i = 1; i < textIds.Count; i++)
        {
            if (string.CompareOrdinal(textIds[i - 1], textIds[i]) >= 0)
            {
                throw new InvalidDataException(
                    $"The saved content id '{textIds[i]}' is repeated or out of ordinal order.");
            }
        }
    }
}
