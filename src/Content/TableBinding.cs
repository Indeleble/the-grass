using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One entry of a data file that has passed validation, ready to be typed.</summary>
/// <param name="TextId">Its id.</param>
/// <param name="Value">What the file says of it.</param>
/// <param name="EntryPointer">The JSON pointer of the entry, to name its fields to the converter.</param>
/// <param name="Quantities">Converts the numbers of the file from their text.</param>
public sealed record SourceEntry(string TextId, JsonObject Value, string EntryPointer, QuantityConverter Quantities);

/// <summary>One table of content: where its file is and how its entries become typed records.</summary>
public sealed class TableBinding
{
    /// <param name="table">The name of the table and of the list that holds its entries in the data file.</param>
    /// <param name="dataPath">
    /// The data file, relative to the content folder and with «/»; its schema is next to it, as «.schema.json».
    /// </param>
    /// <param name="migrations">The migrations of its schema.</param>
    /// <param name="build">Types one entry. If it adds errors, what it returns is discarded.</param>
    public static TableBinding Of<T>(
        string table, string dataPath, SchemaMigrations migrations, Func<SourceEntry, ICollection<ContentError>, T> build)
        where T : IContentRecord =>
        throw new NotImplementedException();
}
