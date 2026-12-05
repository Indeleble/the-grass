using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>
/// Second validation step of ADR-0007: a field marked «x-ref» holds the id of an entry of the table
/// the mark names.
/// </summary>
internal static class ReferenceValidator
{
    private const string ReferenceKeyword = "x-ref";

    /// <returns>An error for each «x-ref» of the schema that nothing could verify.</returns>
    public static IEnumerable<ContentError> MarkErrors(SchemaTree schema, IReadOnlySet<string> tables) =>
        from written in schema.Written()
        where written.Schema.Node.ContainsKey(ReferenceKeyword)
        let fault = MarkFault(schema, written, tables)
        where fault is not null
        select schema.Error(written.Schema.Pointer, written.Key, fault);

    /// <param name="schema">The schema of the data file.</param>
    /// <param name="data">The data file whose references are checked.</param>
    /// <param name="idsByTable">The ids of the tables that can be read; a reference to any other is left out.</param>
    public static IEnumerable<ContentError> Check(
        SchemaTree schema, ContentFile data, IReadOnlyDictionary<string, IReadOnlySet<string>> idsByTable)
    {
        var report = new FileReport(data.File, data.Document);
        return
            from value in schema.Describe(data.Document.Root)
            from written in TextsOf(schema, value)
            let targets = TargetsOf(written.Schemas)
            where targets.Count > 0 && targets.All(idsByTable.ContainsKey)
            where !targets.Any(table => idsByTable[table].Contains(written.Text))
            select report.At(written.Pointer, ErrorMessages.UnknownReference(written.Text, targets));
    }

    /// <returns>The ids of the entries of the list a data file holds under the name of its table.</returns>
    public static IReadOnlySet<string> IdsOf(string table, ContentFile data) =>
        ((data.Document.Root as JsonObject)?[table] as JsonArray ?? [])
            .Select(entry => SchemaTree.TextOf((entry as JsonObject)?[EntryListValidator.Id]))
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

    // A value that is a text, and the names of one that is an object. A name is reported where its value is.
    private static IEnumerable<(string Pointer, string Text, IReadOnlyList<Subschema> Schemas)> TextsOf(
        SchemaTree schema, DescribedValue value)
    {
        if (SchemaTree.TextOf(value.Node) is { } text)
        {
            return [(value.Pointer, text, value.Schemas)];
        }

        if (value.Node is not JsonObject members)
        {
            return [];
        }

        var ofNames = schema.ForNames(value.Schemas);
        return members.Select(member => (JsonPointerText.Child(value.Pointer, member.Key), member.Key, ofNames));
    }

    private static string? MarkFault(SchemaTree schema, WrittenSubschema written, IReadOnlySet<string> tables)
    {
        if (TargetOf(written.Schema) is not { } target)
        {
            return ErrorMessages.ReferenceMarkNotATable;
        }

        if (!schema.IsText(written))
        {
            return ErrorMessages.ReferenceMarkOutsideText;
        }

        return tables.Contains(target) ? null : ErrorMessages.UnknownTable(target);
    }

    // Several marks may describe one value, as in the branches of "anyOf".
    private static List<string> TargetsOf(IEnumerable<Subschema> schemas) =>
        [.. schemas.Select(TargetOf).OfType<string>().Distinct().Order(StringComparer.Ordinal)];

    private static string? TargetOf(Subschema schema) =>
        SchemaTree.TextOf(schema.Node[ReferenceKeyword]) is { Length: > 0 } table ? table : null;
}
