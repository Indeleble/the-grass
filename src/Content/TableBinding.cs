using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    private const string SchemaExtension = ".schema.json";

    private readonly Func<ContentFile, ICollection<ContentError>, Func<string, string>, object?> _build;

    private TableBinding(
        string table,
        string dataPath,
        SchemaMigrations migrations,
        Func<ContentFile, ICollection<ContentError>, Func<string, string>, object?> build)
    {
        Table = table;
        DataPath = dataPath;
        Migrations = migrations;
        _build = build;
    }

    /// <summary>True if the table is not part of the simulation (see <see cref="Presentation"/>).</summary>
    internal bool IsPresentation { get; private init; }

    internal string Table { get; }

    internal string DataPath { get; }

    internal string SchemaPath => Path.ChangeExtension(DataPath, SchemaExtension);

    internal SchemaMigrations Migrations { get; }

    /// <param name="table">The name of the table and of the list that holds its entries in the data file.</param>
    /// <param name="dataPath">
    /// The data file, relative to the content folder and with «/»; its schema is next to it, as «.schema.json».
    /// </param>
    /// <param name="migrations">The migrations of its schema.</param>
    /// <param name="build">Types one entry. If it adds errors, what it returns is discarded.</param>
    public static TableBinding Of<T>(
        string table, string dataPath, SchemaMigrations migrations, Func<SourceEntry, ICollection<ContentError>, T> build)
        where T : IContentRecord =>
        Typing(table, dataPath, migrations, build);

    /// <summary>
    /// A table of presentation data: read and validated like any other, delivered apart from the content set
    /// and left out of its hash, so its records need no canonical form. It may cite simulation tables.
    /// </summary>
    /// <inheritdoc cref="Of{T}"/>
    public static TableBinding Presentation<T>(
        string table, string dataPath, SchemaMigrations migrations, Func<SourceEntry, ICollection<ContentError>, T> build) =>
        Typing(table, dataPath, migrations, build, isPresentation: true);

    private static TableBinding Typing<T>(
        string table,
        string dataPath,
        SchemaMigrations migrations,
        Func<SourceEntry, ICollection<ContentError>, T> build,
        bool isPresentation = false) =>
        new(table, dataPath, migrations, (data, errors, originOf) =>
        {
            // Typed before the table is made, so that only what the table rejects is caught there.
            var typed = EntriesOf(table, data)
                .Select(entry => new ContentEntry<T>(entry.TextId, build(entry, errors), originOf(entry.TextId)))
                .ToList();
            return TableOf(typed, table, data.File, errors);
        })
        { IsPresentation = isPresentation };

    /// <param name="data">The data file of the table, already valid for its schema.</param>
    /// <param name="errors">Receives what only typing the entries finds.</param>
    /// <param name="originOf">The origin of the entry with a text id.</param>
    /// <returns>The typed table; null if it cannot be built.</returns>
    internal object? Build(ContentFile data, ICollection<ContentError> errors, Func<string, string> originOf) =>
        _build(data, errors, originOf);

    // The typed table rejects ids that a schema may have let through.
    private static ContentTable<T>? TableOf<T>(
        List<ContentEntry<T>> entries, string table, string file, ICollection<ContentError> errors)
    {
        try
        {
            return new ContentTable<T>(entries);
        }
        catch (ArgumentException exception)
        {
            errors.Add(new ContentError(file, null, table, ErrorMessages.TableRejected(exception.Message)));
            return null;
        }
    }

    // Validation has already checked the list and its ids (EntryListValidator).
    private static IEnumerable<SourceEntry> EntriesOf(string table, ContentFile data)
    {
        var quantities = new QuantityConverter(data.File, data.Document);
        var listPointer = JsonPointerText.Child(string.Empty, table);
        return data.Document.Root![table]!.AsArray().Select((node, index) =>
        {
            var entry = node!.AsObject();
            var id = entry[EntryListValidator.Id]!.GetValue<string>();
            return new SourceEntry(id, entry, $"{listPointer}/{index}", quantities);
        });
    }
}
