using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>What the «x-ref» of one schema may name.</summary>
/// <param name="Citable">The tables with entries.</param>
/// <param name="ParameterFiles">The names that are files of parameters, to say so.</param>
/// <param name="OutOfReach">The presentation tables, if the schema is of the simulation.</param>
internal sealed record ReferenceScope(
    IReadOnlySet<string> Citable, IReadOnlySet<string> ParameterFiles, IReadOnlySet<string> OutOfReach);

/// <summary>
/// Second validation step of ADR-0007: a field marked «x-ref» holds the id of an entry of the table
/// the mark names.
/// </summary>
internal static class ReferenceValidator
{
    private const string ReferenceKeyword = "x-ref";

    /// <returns>An error for each «x-ref» of the schema that nothing could verify.</returns>
    public static IEnumerable<ContentError> MarkErrors(SchemaTree schema, ReferenceScope scope) =>
        from written in schema.Written()
        where written.Schema.Node.ContainsKey(ReferenceKeyword)
        let fault = MarkFault(schema, written, scope)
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
            from written in new DataDescription(schema).Texts(data.Document.Root)
            let targets = TargetsOf(written.Reading)
            where targets.Count > 0 && targets.All(idsByTable.ContainsKey)
            where !targets.Any(table => idsByTable[table].Contains(written.Text))
            select report.At(written.Pointer, ErrorMessages.UnknownReference(written.Text, targets));
    }

    /// <returns>The ids of the entries of the list a data file holds under the name of its table.</returns>
    public static IReadOnlySet<string> IdsOf(string table, ContentFile data) =>
        ((data.Document.Root as JsonObject)?[table] as JsonArray ?? [])
            .Select(EntryListValidator.IdOf)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

    private static string? MarkFault(SchemaTree schema, WrittenSubschema written, ReferenceScope scope)
    {
        if (TargetOf(written.Schema) is not { } target)
        {
            return ErrorMessages.ReferenceMarkNotATable;
        }

        if (!schema.IsText(written))
        {
            return ErrorMessages.ReferenceMarkOutsideText;
        }

        if (scope.OutOfReach.Contains(target))
        {
            return ErrorMessages.ReferenceToPresentation(target);
        }

        return scope.Citable.Contains(target) ? null : ErrorMessages.NoSuchTable(target, scope.ParameterFiles);
    }

    // Several marks may describe one value, as in the branches of "anyOf".
    private static List<string> TargetsOf(ValueReading reading) =>
        [.. reading.Marks(TargetOf).Distinct().Order(StringComparer.Ordinal)];

    /// <returns>The table the «x-ref» of the subschema names; null if it names none.</returns>
    public static string? TargetOf(Subschema schema) =>
        SchemaTree.TextOf(schema.Node[ReferenceKeyword]) is { Length: > 0 } table ? table : null;
}
