using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A file already read, with the name that errors will show.</summary>
public sealed record ContentFile(string File, JsoncDocument Document);

/// <summary>Outcome of a convention check over a set of schemas.</summary>
public sealed record ConventionReport(int SchemasChecked, IReadOnlyList<ContentError> Errors)
{
    public bool Passed => Errors.Count == 0;

    // A fault in a file that others read is found once for each of them.
    internal static ConventionReport Of(int schemasChecked, IEnumerable<ContentError> errors) =>
        new(schemasChecked, [.. errors
            .Distinct()
            .OrderBy(error => error.File, StringComparer.Ordinal)
            .ThenBy(error => error.Key, StringComparer.Ordinal)
            .ThenBy(error => error.Line)
            .ThenBy(error => error.Reason, StringComparer.Ordinal)]);
}

/// <summary>Unit convention of ADR-0007: the class of every numeric field and the world suffix.</summary>
public static class SchemaConventions
{
    private const string ClassKeyword = "x-clase";
    private const string FlowKeyword = "x-flujo";
    private const string NaturalClass = "natural";
    private const string WorldClass = "mundo";
    private const string WorldSuffix = "_mundo";

    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        var errors = new List<ContentError>();
        var files = SchemaLinker.Among(schemas);
        foreach (var linked in schemas.Select(schema => SchemaLinker.Link(schema, files)))
        {
            errors.AddRange(linked.Errors.Count > 0 ? linked.Errors : Faults(linked));
        }

        return ConventionReport.Of(schemas.Count, errors);
    }

    private static IEnumerable<ContentError> Faults(LinkedSchema linked)
    {
        var tree = new SchemaTree(linked.File);
        List<ContentError> errors = [.. tree.MalformedMarks(FlowKeyword)];
        foreach (var written in tree.Written())
        {
            var isHeader = written.Property is { } property
                && linked.PathInItsFile(written.Path) == property
                && SchemaTree.IsHeader(property);
            Inspect(tree, written, isHeader, errors);
        }

        return errors.Select(linked.AtSource);
    }

    private static void Inspect(SchemaTree tree, WrittenSubschema written, bool isHeader, List<ContentError> errors)
    {
        if (tree.BrokenReference(written.Schema) is { } reference)
        {
            errors.Add(tree.Error(written.Schema.Pointer, written.Key, ErrorMessages.BrokenReference(reference)));
        }

        if (written.Property is { } name && !isHeader && FieldFault(tree, name, written) is { } fault)
        {
            errors.Add(tree.Error(written.Schema.Pointer, written.Key, fault));
        }
    }

    // A branch may refine a field without repeating what is written around it: that still holds for it.
    private static string? FieldFault(SchemaTree tree, string name, WrittenSubschema written)
    {
        Subschema[] field = [written.Schema];
        var around = tree.AlwaysApplying(written.Surrounding);
        var ownClass = ClassOf(tree, field);
        var ownFlow = Holds(tree, field, IsFlow);
        var speaksOfUnits = ownClass is not null || ownFlow;
        var isNumeric = Holds(tree, field, DeclaresNumber) || (speaksOfUnits && Holds(tree, around, DeclaresNumber));
        return isNumeric
            ? Fault(name, ownClass ?? ClassOf(tree, around), ownFlow || Holds(tree, around, IsFlow))
            : null;
    }

    // What a list or a map holds belongs to the field too.
    private static bool Holds(SchemaTree tree, IEnumerable<Subschema> field, Func<JsonObject, bool> declares)
    {
        var visited = new HashSet<JsonObject>();
        return field.Any(Search);

        bool Search(Subschema current) =>
            visited.Add(current.Node)
            && tree.SameValue(current).Any(schema => declares(schema.Node) || SchemaTree.Contained(schema).Any(Search));
    }

    private static bool IsFlow(JsonObject schema) => SchemaTree.IsMarked(schema, FlowKeyword);

    private static bool DeclaresNumber(JsonObject schema) =>
        IsNumericType(schema["type"])
        || (schema["type"] is JsonArray types && types.Any(IsNumericType))
        || IsNumber(schema["const"])
        || (schema["enum"] is JsonArray values && values.Any(IsNumber));

    private static bool IsNumericType(JsonNode? type) => SchemaTree.TextOf(type) is "integer" or "number";

    private static bool IsNumber(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number;

    private static JsonNode? ClassOf(SchemaTree tree, IEnumerable<Subschema> field) =>
        field.SelectMany(tree.SameValue).Select(schema => schema.Node[ClassKeyword]).FirstOrDefault(declared => declared is not null);

    /// <returns>What breaks the convention in a numeric field; null if nothing does.</returns>
    private static string? Fault(string name, JsonNode? declaredClass, bool isFlow)
    {
        if (declaredClass is null)
        {
            return ErrorMessages.NumericFieldWithoutClass;
        }

        // ADR-0007: flows are written in natural units; the simulation applies the world factor.
        if (isFlow && SchemaTree.TextOf(declaredClass) == WorldClass)
        {
            return ErrorMessages.FlowOfWorldClass;
        }

        var endsInSuffix = name.EndsWith(WorldSuffix, StringComparison.Ordinal);
        return SchemaTree.TextOf(declaredClass) switch
        {
            NaturalClass => endsInSuffix ? ErrorMessages.SuffixOnNaturalField : null,
            // "_mundo" in the middle of a natural name is a word, as in "paso_mundo_s".
            WorldClass when endsInSuffix => null,
            WorldClass => name.Contains(WorldSuffix + "_", StringComparison.Ordinal)
                ? ErrorMessages.SuffixBeforeUnit
                : ErrorMessages.WorldFieldWithoutSuffix,
            _ => ErrorMessages.UnknownClass,
        };
    }
}
