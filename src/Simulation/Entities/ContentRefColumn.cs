using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;

namespace TheGrass.Simulation.Entities;

/// <summary>Canonical export of a column of content references (ADR-0006, D8).</summary>
public static class ContentRefColumn
{
    /// <summary>The reference of a row that names no content, in the column and in its export.</summary>
    public const int None = -1;

    public static Column<int> AddContentRefColumn(this RowTable table, string ownerSystemId) =>
        table.AddColumn<int>(ownerSystemId);

    /// <summary>
    /// Writes the referenced text ids once each, in ordinal order and behind their count, and then the
    /// position of every reference in that list. The load integers never reach the bytes, and content
    /// that the column does not reference does not change them. A reference that the table cannot name
    /// throws before anything is written.
    /// </summary>
    public static void Write<TContent>(
        ICanonicalWriter writer, ReadOnlySpan<int> references, IContentTable<TContent> content)
    {
        var referenced = DistinctInOrderOfAppearance(references);
        var textIds = referenced.Select(content.TextIdOf).ToArray();
        Array.Sort(textIds, referenced, StringComparer.Ordinal);

        writer.WriteCount(textIds.Length);
        foreach (var textId in textIds)
        {
            writer.Write(textId);
        }

        WriteOrdinals(writer, references, referenced);
    }

    private static int[] DistinctInOrderOfAppearance(ReadOnlySpan<int> references)
    {
        var seen = new HashSet<int>();
        var distinct = new List<int>();
        foreach (var reference in references)
        {
            if (seen.Add(reference))
            {
                distinct.Add(reference);
            }
        }

        return [.. distinct];
    }

    private static void WriteOrdinals(ICanonicalWriter writer, ReadOnlySpan<int> references, int[] sortedByText)
    {
        // Only looked up, never traversed, so its order cannot reach the bytes.
        var ordinalOf = new Dictionary<int, int>(sortedByText.Length);
        for (var ordinal = 0; ordinal < sortedByText.Length; ordinal++)
        {
            ordinalOf.Add(sortedByText[ordinal], ordinal);
        }

        foreach (var reference in references)
        {
            writer.Write(ordinalOf[reference]);
        }
    }
}
