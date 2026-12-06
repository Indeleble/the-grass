using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace TheGrass.Content;

/// <summary>An object of a schema and the JSON pointer of its place in the file.</summary>
internal sealed record Subschema(JsonObject Node, string Pointer);

/// <summary>A subschema where the file writes it.</summary>
/// <param name="Schema">The subschema.</param>
/// <param name="Path">The names of the fields that lead to it, as errors show them; empty at the root.</param>
/// <param name="Property">Its name when it is a member of "properties"; null otherwise.</param>
/// <param name="Surrounding">What is written around it about the same value and always applies.</param>
internal sealed record WrittenSubschema(Subschema Schema, string Path, string? Property, IReadOnlyList<Subschema> Surrounding)
{
    public string Key => Path.Length == 0 ? FileReport.RootKey : Path;
}

/// <summary>Navigation of one schema file through the keywords that lead to other subschemas.</summary>
internal sealed class SchemaTree(ContentFile file)
{
    private const string Reference = "$ref";

    public Subschema? Root { get; } = file.Document.Root is JsonObject root ? new Subschema(root, string.Empty) : null;

    /// <summary>True for the two keys every file of data/ carries, which are not parameters.</summary>
    public static bool IsHeader(string rootName) =>
        rootName is SchemaValidator.SchemaReference or SchemaValidator.SchemaVersion;

    public ContentFile File => file;

    public string FileName => file.File;

    public ContentError Error(string pointer, string key, string reason) =>
        new(FileName, file.Document.LineOf(pointer), key, reason);

    public int LineOf(Subschema schema) => file.Document.LineOf(schema.Pointer);

    public static string? TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;

    /// <returns>The subschemas of a keyword that holds them by name, such as "properties".</returns>
    public static IEnumerable<(string Name, Subschema Schema)> Named(Subschema schema, string keyword)
    {
        if (schema.Node[keyword] is not JsonObject members)
        {
            yield break;
        }

        var pointer = JsonPointerText.Child(schema.Pointer, keyword);
        foreach (var (name, member) in members)
        {
            if (member is JsonObject node)
            {
                yield return (name, new Subschema(node, JsonPointerText.Child(pointer, name)));
            }
        }
    }

    /// <returns>True if a mark of the project, such as "x-cites", is set on the subschema.</returns>
    public static bool IsMarked(JsonObject schema, string mark) =>
        schema[mark] is JsonValue value && value.TryGetValue(out bool set) && set;

    /// <returns>An error for each subschema where the mark is written as neither true nor false.</returns>
    public IEnumerable<ContentError> MalformedMarks(string mark) =>
        Written()
            .Where(written => written.Schema.Node.ContainsKey(mark) && !IsBoolean(written.Schema.Node[mark]))
            .Select(written => Error(written.Schema.Pointer, written.Key, ErrorMessages.MarkNotBoolean(mark)));

    private static bool IsBoolean(JsonNode? node) => node is JsonValue value && value.TryGetValue(out bool _);

    /// <returns>True if what holds for the subschema says its value is a text.</returns>
    public bool IsText(WrittenSubschema written) =>
        AlwaysApplying(written.Surrounding.Prepend(written.Schema))
            .Any(schema => TextOf(schema.Node["type"]) == "string");

    /// <returns>An error for each key of "patternProperties" that is not a regular expression.</returns>
    public IEnumerable<ContentError> InvalidPatterns() =>
        from written in Written()
        from member in Named(written.Schema, "patternProperties")
        where !IsPattern(member.Name)
        select Error(member.Schema.Pointer, written.Key, ErrorMessages.InvalidPattern(member.Name));

    /// <returns>The subschemas that describe what is inside a list or a map: its values and its keys.</returns>
    public static IEnumerable<Subschema> Contained(Subschema schema) =>
        Single(schema, "items")
            .Concat(Listed(schema, "prefixItems"))
            .Concat(Single(schema, "contains"))
            .Concat(Single(schema, "unevaluatedItems"))
            .Concat(Single(schema, "additionalProperties"))
            .Concat(Single(schema, "unevaluatedProperties"))
            .Concat(Single(schema, "propertyNames"))
            .Concat(Named(schema, "patternProperties").Select(member => member.Schema));

    /// <returns>The subschemas that also describe the same value. "if" and "not" only ask questions.</returns>
    public static IEnumerable<Subschema> Branches(Subschema schema) =>
        Listed(schema, "allOf")
            .Concat(Listed(schema, "anyOf"))
            .Concat(Listed(schema, "oneOf"))
            .Concat(Single(schema, "then"))
            .Concat(Single(schema, "else"))
            .Concat(Named(schema, "dependentSchemas").Select(member => member.Schema));

    public static IEnumerable<Subschema> ForMember(Subschema schema, string name) =>
        IsNamed(schema, name)
            ? Named(schema, "properties").Where(member => member.Name == name)
                .Concat(Named(schema, "patternProperties").Where(member => Covers(member.Name, name)))
                .Select(member => member.Schema)
            : Single(schema, "additionalProperties");

    /// <returns>True if "properties" or "patternProperties" cover the name, whatever they say about it.</returns>
    public static bool IsNamed(Subschema schema, string name) =>
        (schema.Node["properties"] is JsonObject properties && properties.ContainsKey(name))
        || (schema.Node["patternProperties"] is JsonObject patterns
            && patterns.Any(member => Covers(member.Key, name)));

    private static bool Covers(string pattern, string name) => IsPattern(pattern) && Matches(name, pattern);

    /// <returns>False if a key of "patternProperties" is not a regular expression.</returns>
    public static bool IsPattern(string pattern)
    {
        try
        {
            Matches(string.Empty, pattern);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static IEnumerable<Subschema> ForElement(Subschema schema, int index) =>
        index < PrefixLength(schema)
            ? Listed(schema, "prefixItems").Where(item => item.Pointer.EndsWith($"/{index}", StringComparison.Ordinal))
            : Single(schema, "items");

    /// <returns>How many elements "prefixItems" describes, boolean subschemas included.</returns>
    public static int PrefixLength(Subschema schema) => (schema.Node["prefixItems"] as JsonArray)?.Count ?? 0;

    /// <returns>The text of a "$ref" that leads nowhere inside this file; null otherwise.</returns>
    public string? BrokenReference(Subschema schema) =>
        TextOf(schema.Node[Reference]) is { } reference && Follow(reference) is null ? reference : null;

    /// <returns>Where the "$ref" of the subschema leads inside this file; null if it has none that does.</returns>
    public Subschema? Target(Subschema schema) =>
        TextOf(schema.Node[Reference]) is { } reference ? Follow(reference) : null;

    /// <returns>
    /// Every subschema written in the file. A definition appears where it is written, not where it is used.
    /// A block outside "$defs", such as "definitions", is found through the "$ref" that leads to it.
    /// </returns>
    public IEnumerable<WrittenSubschema> Written()
    {
        if (Root is not { } root)
        {
            return [];
        }

        var written = Walk(new WrittenSubschema(root, string.Empty, null, [])).ToList();
        var seen = written.Select(found => found.Schema.Node).ToHashSet();

        // The list grows while it is read: a block may lead to another.
        for (var index = 0; index < written.Count; index++)
        {
            if (Target(written[index].Schema) is { } target && !seen.Contains(target.Node))
            {
                var path = string.Join('.', JsonPointerText.Segments(target.Pointer));
                written.AddRange(Walk(new WrittenSubschema(target, path, null, []))
                    .Where(found => seen.Add(found.Schema.Node))
                    .ToList());
            }
        }

        return written;
    }

    /// <returns>Every subschema that describes the same value as the given one, itself first.</returns>
    public IReadOnlyList<Subschema> SameValue(Subschema schema) => Reached([schema], Branches);

    /// <returns>The given subschemas and those that hold wherever they do, through "$ref" and "allOf".</returns>
    public IReadOnlyList<Subschema> AlwaysApplying(IEnumerable<Subschema> schemas) =>
        Reached(schemas, schema => Listed(schema, "allOf"));

    /// <returns>
    /// True if following "$ref" and the keywords that judge the same value leads back to the subschema:
    /// the library would never stop. A loop that goes down into the data, such as a tree, is no such case.
    /// </returns>
    public bool LeadsBackToItself(Subschema schema)
    {
        var first = SameValueNext(schema).ToList();
        if (Target(schema) is { } target)
        {
            first.Add(target);
        }

        return Reached(first, SameValueNext).Any(reached => reached.Node == schema.Node);
    }

    private static IEnumerable<Subschema> SameValueNext(Subschema schema) =>
        Branches(schema).Concat(Single(schema, "if")).Concat(Single(schema, "not"));

    private IEnumerable<WrittenSubschema> Walk(WrittenSubschema written)
    {
        var applying = AlwaysApplying(written.Surrounding.Prepend(written.Schema));
        return Inside(written, applying).SelectMany(Walk).Prepend(written);
    }

    private static IEnumerable<WrittenSubschema> Inside(WrittenSubschema written, IReadOnlyList<Subschema> applying)
    {
        var (schema, path) = (written.Schema, written.Path);
        var properties = Named(schema, "properties").Select(member => new WrittenSubschema(
            member.Schema,
            path.Length == 0 ? member.Name : $"{path}.{member.Name}",
            member.Name,
            [.. applying.SelectMany(part => Named(part, "properties"))
                .Where(other => other.Name == member.Name)
                .Select(other => other.Schema)]));
        var definitions = Named(schema, "$defs")
            .Select(member => new WrittenSubschema(member.Schema, $"$defs.{member.Name}", null, []));
        var contained = Contained(schema)
            .Select(inner => new WrittenSubschema(inner, path, null, SamePlace(schema, inner, applying)));
        var branches = Branches(schema).Select(branch => new WrittenSubschema(branch, path, null, applying));
        return properties.Concat(definitions).Concat(contained).Concat(branches);
    }

    /// <returns>What the other subschemas write in the place where the owner writes the inner one.</returns>
    private static List<Subschema> SamePlace(Subschema owner, Subschema inner, IEnumerable<Subschema> others)
    {
        var place = inner.Pointer[owner.Pointer.Length..];
        return [.. others.SelectMany(other => Contained(other)
            .Where(candidate => candidate.Pointer[other.Pointer.Length..] == place))];
    }

    private List<Subschema> Reached(IEnumerable<Subschema> from, Func<Subschema, IEnumerable<Subschema>> next)
    {
        var found = new List<Subschema>();
        var seen = new HashSet<JsonObject>();
        foreach (var schema in from)
        {
            Gather(schema);
        }

        return found;

        void Gather(Subschema current)
        {
            if (!seen.Add(current.Node))
            {
                return;
            }

            found.Add(current);
            if (TextOf(current.Node[Reference]) is { } reference && Follow(reference) is { } target)
            {
                Gather(target);
            }

            foreach (var other in next(current))
            {
                Gather(other);
            }
        }
    }

    private static bool Matches(string name, string pattern) => Regex.IsMatch(name, pattern, RegexOptions.CultureInvariant);

    // Only references into the same file: "#" followed by a JSON pointer.
    private Subschema? Follow(string reference)
    {
        if (reference != "#" && !reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }

        var pointer = reference[1..];
        JsonNode? node = file.Document.Root;
        foreach (var name in JsonPointerText.Segments(pointer))
        {
            node = node is JsonObject members ? members[name] : null;
        }

        return node is JsonObject found ? new Subschema(found, pointer) : null;
    }

    /// <returns>The subschema of a keyword that holds one; none if it is absent or not an object.</returns>
    public static IEnumerable<Subschema> Single(Subschema schema, string keyword) =>
        schema.Node[keyword] is JsonObject node
            ? [new Subschema(node, JsonPointerText.Child(schema.Pointer, keyword))]
            : [];

    /// <returns>The subschemas of a keyword that holds a list of them, such as "allOf".</returns>
    public static IEnumerable<Subschema> Listed(Subschema schema, string keyword)
    {
        if (schema.Node[keyword] is not JsonArray list)
        {
            yield break;
        }

        var pointer = JsonPointerText.Child(schema.Pointer, keyword);
        for (var index = 0; index < list.Count; index++)
        {
            if (list[index] is JsonObject node)
            {
                var position = index.ToString(CultureInfo.InvariantCulture);
                yield return new Subschema(node, JsonPointerText.Child(pointer, position));
            }
        }
    }
}
