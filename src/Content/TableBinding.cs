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
    private const string Id = "id";
    private const string SchemaExtension = ".schema.json";

    private readonly Func<ContentFile, ICollection<ContentError>, object?> _build;

    private TableBinding(
        string table,
        string dataPath,
        SchemaMigrations migrations,
        Func<ContentFile, ICollection<ContentError>, object?> build)
    {
        Table = table;
        DataPath = dataPath;
        Migrations = migrations;
        _build = build;
    }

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
        new(table, dataPath, migrations, (data, errors) =>
        {
            // Typed before the table is made, so that only what the table rejects is caught there.
            var typed = EntriesOf(table, data, errors)
                .Select(entry => new ContentEntry<T>(entry.TextId, build(entry, errors), ContentLoader.BaseOrigin))
                .ToList();
            return TableOf(typed, table, data.File, errors);
        });

    /// <param name="data">The data file of the table, already valid for its schema.</param>
    /// <param name="errors">Receives what only typing the entries finds.</param>
    /// <returns>The typed table; null if it cannot be built.</returns>
    internal object? Build(ContentFile data, ICollection<ContentError> errors) => _build(data, errors);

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

    // A schema may ask for none of this, and the typed table cannot do without it.
    private static List<SourceEntry> EntriesOf(string table, ContentFile data, ICollection<ContentError> errors)
    {
        var report = new FileReport(data.File, data.Document);
        var entries = new List<SourceEntry>();
        if ((data.Document.Root as JsonObject)?[table] is not JsonArray list)
        {
            errors.Add(report.AbsentFromRoot(table, ErrorMessages.EntryListAbsent));
            return entries;
        }

        var quantities = new QuantityConverter(data.File, data.Document);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var listPointer = SchemaTree.Child(string.Empty, table);
        for (var index = 0; index < list.Count; index++)
        {
            var pointer = $"{listPointer}/{index}";
            if (list[index] is not JsonObject entry)
            {
                errors.Add(report.At(pointer, ErrorMessages.EntryWithoutId));
            }
            else if (SchemaTree.TextOf(entry[Id]) is not { Length: > 0 } id)
            {
                errors.Add(report.AbsentFrom(pointer, Id, ErrorMessages.EntryWithoutId));
            }
            else if (!ids.Add(id))
            {
                errors.Add(report.At(SchemaTree.Child(pointer, Id), ErrorMessages.RepeatedId));
            }
            else
            {
                entries.Add(new SourceEntry(id, entry, pointer, quantities));
            }
        }

        return entries;
    }
}
