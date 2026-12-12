using System;
using System.Collections.Generic;
using System.Globalization;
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

/// <summary>
/// What the time marks say of a value: "x-flow" true marks it as a rate, false as a duration; "x-clock"
/// says it is counted per game day.
/// </summary>
internal readonly record struct FlowMarks(bool Rate, bool Duration, bool GameDay = false)
{
    public static FlowMarks operator |(FlowMarks left, FlowMarks right) =>
        new(left.Rate || right.Rate, left.Duration || right.Duration, left.GameDay || right.GameDay);
}

/// <summary>
/// Unit convention of ADR-0007: the class of every numeric field, the world suffix and, for a field named
/// with a unit of time, whether it is a rate or a duration.
/// </summary>
public static class SchemaConventions
{
    private const string ClassKeyword = "x-class";
    private const string FlowKeyword = "x-flow";
    private const string ClockKeyword = "x-clock";
    private const string GameDayClock = "game_day";
    private const string NaturalClass = "natural";
    private const string WorldClass = "world";
    private const string WorldSuffix = "_world";

    // Units of time a name can end in: universal constants. "_min" is left out, as it reads as a minimum.
    private static readonly string[] TimeSuffixes = ["_s", "_h", "_day", "_days"];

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
        errors.AddRange(UnknownClocks(tree));
        foreach (var written in tree.Written())
        {
            var isHeader = written.Property is { } property
                && linked.PathInItsFile(written.Path) == property
                && SchemaTree.IsHeader(property);
            Inspect(tree, written, isHeader, errors);
        }

        return errors.Select(linked.AtSource);
    }

    private static IEnumerable<ContentError> UnknownClocks(SchemaTree tree) =>
        tree.Written()
            .Where(written => written.Schema.Node.ContainsKey(ClockKeyword) && !IsOnGameDayClock(written.Schema.Node))
            .Select(written => tree.Error(written.Schema.Pointer, written.Key, ErrorMessages.UnknownClock));

    private static bool IsOnGameDayClock(JsonObject schema) => SchemaTree.TextOf(schema[ClockKeyword]) == GameDayClock;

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
        var ownMarks = MarksWithin(tree, field);
        var speaksOfUnits = ownClass is not null || ownMarks != default;
        var isNumeric = Holds(tree, field, DeclaresNumber) || (speaksOfUnits && Holds(tree, around, DeclaresNumber));
        if (!isNumeric)
        {
            return null;
        }

        var marks = ownMarks | MarksWithin(tree, around);
        var isMarkWritten = Holds(tree, [written.Schema, .. around], schema => schema.ContainsKey(FlowKeyword));
        return ClassFault(name, ownClass ?? ClassOf(tree, around), marks.Rate) ?? TimeFault(name, marks, isMarkWritten);
    }

    private static FlowMarks MarksWithin(SchemaTree tree, IReadOnlyList<Subschema> field) => new(
        Holds(tree, field, schema => FlowMarkOf(schema) == true),
        Holds(tree, field, schema => FlowMarkOf(schema) == false),
        Holds(tree, field, IsOnGameDayClock));

    private static bool? FlowMarkOf(JsonObject schema) =>
        schema[FlowKeyword] is JsonValue value && value.TryGetValue(out bool isRate) ? isRate : null;

    /// <param name="document">A file with a value at <paramref name="valuePointer"/>.</param>
    /// <param name="schema">Its schema, which needs no other file.</param>
    /// <param name="namePointer">The field that names the value: itself, or the list that holds it.</param>
    /// <param name="valuePointer">The value.</param>
    /// <returns>What the schema marks on the way from the named field down to the value.</returns>
    internal static FlowMarks MarksAt(ContentFile schema, JsoncDocument document, string namePointer, string valuePointer)
    {
        var tree = new SchemaTree(schema);
        List<Subschema> reached = tree.Root is { } root ? [root] : [];
        var node = document.Root;
        var pointer = string.Empty;
        var marks = default(FlowMarks);
        foreach (var segment in JsonPointerText.Segments(valuePointer))
        {
            var applying = reached.SelectMany(tree.SameValue);
            if (node is JsonArray list)
            {
                var index = int.Parse(segment, CultureInfo.InvariantCulture);
                reached = [.. applying.SelectMany(part => SchemaTree.ForElement(part, index))];
                node = list[index];
            }
            else
            {
                reached = [.. applying.SelectMany(part => SchemaTree.ForMember(part, segment))];
                node = node?[segment];
            }

            pointer = JsonPointerText.Child(pointer, segment);
            if (pointer.Length >= namePointer.Length)
            {
                marks = reached.SelectMany(tree.SameValue).Aggregate(marks, (found, part) => found | MarksOn(part.Node));
            }
        }

        return marks;
    }

    private static FlowMarks MarksOn(JsonObject schema) =>
        new(FlowMarkOf(schema) == true, FlowMarkOf(schema) == false, IsOnGameDayClock(schema));

    // What a list or a map holds belongs to the field too.
    private static bool Holds(SchemaTree tree, IEnumerable<Subschema> field, Func<JsonObject, bool> declares)
    {
        var visited = new HashSet<JsonObject>();
        return field.Any(Search);

        bool Search(Subschema current) =>
            visited.Add(current.Node)
            && tree.SameValue(current).Any(schema => declares(schema.Node) || SchemaTree.Contained(schema).Any(Search));
    }

    private static bool DeclaresNumber(JsonObject schema) =>
        IsNumericType(schema["type"])
        || (schema["type"] is JsonArray types && types.Any(IsNumericType))
        || IsNumber(schema["const"])
        || (schema["enum"] is JsonArray values && values.Any(IsNumber));

    private static bool IsNumericType(JsonNode? type) => SchemaTree.TextOf(type) is "integer" or "number";

    private static bool IsNumber(JsonNode? node) => node?.GetValueKind() == JsonValueKind.Number;

    private static JsonNode? ClassOf(SchemaTree tree, IEnumerable<Subschema> field) =>
        field.SelectMany(tree.SameValue).Select(schema => schema.Node[ClassKeyword]).FirstOrDefault(declared => declared is not null);

    /// <returns>Why the mark of a field named with a unit of time does not say what it is; null if it does.</returns>
    private static string? TimeFault(string name, FlowMarks marks, bool isMarkWritten)
    {
        if (!EndsInTimeUnit(name))
        {
            return marks.GameDay ? ErrorMessages.ClockOutsideTime : null;
        }

        // A mark that is written but is neither true nor false is already an error of its own.
        if (marks is { Rate: false, Duration: false })
        {
            return isMarkWritten ? null : ErrorMessages.TimeFieldWithoutMark;
        }

        return marks is { Rate: true, Duration: true } ? ErrorMessages.TimeFieldMarkedBothWays : null;
    }

    private static bool EndsInTimeUnit(string name)
    {
        var unit = name.EndsWith(WorldSuffix, StringComparison.Ordinal) ? name[..^WorldSuffix.Length] : name;
        return TimeSuffixes.Any(suffix => unit.EndsWith(suffix, StringComparison.Ordinal));
    }

    /// <returns>What breaks the class of a numeric field; null if nothing does.</returns>
    private static string? ClassFault(string name, JsonNode? declaredClass, bool isFlow)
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
            // "world" inside a natural name, as in "world_step_s", is a word: only the final "_world" is the suffix.
            WorldClass when endsInSuffix => null,
            WorldClass => name.Contains(WorldSuffix + "_", StringComparison.Ordinal)
                ? ErrorMessages.SuffixBeforeUnit
                : ErrorMessages.WorldFieldWithoutSuffix,
            _ => ErrorMessages.UnknownClass,
        };
    }
}
