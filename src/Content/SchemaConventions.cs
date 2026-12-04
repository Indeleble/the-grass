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

    internal static ConventionReport Of(int schemasChecked, IEnumerable<ContentError> errors) =>
        new(schemasChecked, [.. errors
            .OrderBy(error => error.File, StringComparer.Ordinal)
            .ThenBy(error => error.Key, StringComparer.Ordinal)
            .ThenBy(error => error.Line)
            .ThenBy(error => error.Reason, StringComparer.Ordinal)]);
}

/// <summary>Unit convention of ADR-0007: the class of every numeric field and the world suffix.</summary>
public static class SchemaConventions
{
    private const string ClassKeyword = "x-clase";
    private const string NaturalClass = "natural";
    private const string WorldClass = "mundo";
    private const string WorldSuffix = "_mundo";

    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        var errors = new List<ContentError>();
        foreach (var tree in schemas.Select(schema => new SchemaTree(schema)))
        {
            if (tree.Root is { } root)
            {
                Walk(tree, root, string.Empty, errors);
            }
        }

        return ConventionReport.Of(schemas.Count, errors);
    }

    // Follows the text of the file only: a definition is checked where it is written, not where it is used.
    private static void Walk(SchemaTree tree, Subschema schema, string path, List<ContentError> errors)
    {
        if (tree.BrokenReference(schema) is { } reference)
        {
            errors.Add(tree.Error(schema.Pointer, path.Length == 0 ? "$" : path, ErrorMessages.BrokenReference(reference)));
        }

        foreach (var (name, field) in SchemaTree.Named(schema, "properties"))
        {
            var key = path.Length == 0 ? name : $"{path}.{name}";
            var isHeader = path.Length == 0 && SchemaTree.IsHeader(name);
            if (!isHeader)
            {
                CheckField(tree, (name, key), field, errors);
            }

            Walk(tree, field, key, errors);
        }

        foreach (var (name, definition) in SchemaTree.Named(schema, "$defs"))
        {
            Walk(tree, definition, $"$defs.{name}", errors);
        }

        foreach (var inner in SchemaTree.Contained(schema).Concat(SchemaTree.Branches(schema)))
        {
            Walk(tree, inner, path, errors);
        }
    }

    private static void CheckField(SchemaTree tree, (string Name, string Key) field, Subschema schema, List<ContentError> errors)
    {
        if (IsNumeric(tree, schema, []) && Fault(field.Name, ClassOf(tree, schema)) is { } fault)
        {
            errors.Add(tree.Error(schema.Pointer, field.Key, fault));
        }
    }

    // A list or a map of numbers is a numeric field too.
    private static bool IsNumeric(SchemaTree tree, Subschema field, HashSet<JsonObject> visited) =>
        visited.Add(field.Node)
        && tree.SameValue(field).Any(schema =>
            DeclaresNumber(schema.Node) || SchemaTree.Contained(schema).Any(inner => IsNumeric(tree, inner, visited)));

    private static bool DeclaresNumber(JsonObject schema) =>
        IsNumericType(schema["type"])
        || (schema["type"] is JsonArray types && types.Any(IsNumericType))
        || IsNumber(schema["const"])
        || (schema["enum"] is JsonArray values && values.Any(IsNumber));

    private static bool IsNumericType(JsonNode? type) => SchemaTree.TextOf(type) is "integer" or "number";

    private static bool IsNumber(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number;

    private static JsonNode? ClassOf(SchemaTree tree, Subschema field) =>
        tree.SameValue(field).Select(schema => schema.Node[ClassKeyword]).FirstOrDefault(declared => declared is not null);

    /// <returns>What breaks the convention in a numeric field; null if nothing does.</returns>
    private static string? Fault(string name, JsonNode? declaredClass)
    {
        if (declaredClass is null)
        {
            return ErrorMessages.NumericFieldWithoutClass;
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
