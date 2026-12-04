using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace TheGrass.Content;

/// <summary>An object of a schema and the JSON pointer of its place in the file.</summary>
internal sealed record Subschema(JsonObject Node, string Pointer);

/// <summary>Navigation of one schema file through the keywords that lead to other subschemas.</summary>
internal sealed class SchemaTree(ContentFile file)
{
    private const string Reference = "$ref";

    public Subschema? Root { get; } = file.Document.Root is JsonObject root ? new Subschema(root, string.Empty) : null;

    /// <summary>True for the two keys every file of data/ carries, which are not parameters.</summary>
    public static bool IsHeader(string rootName) => rootName is "$schema" or "version_esquema";

    public string FileName => file.File;

    public ContentError Error(string pointer, string key, string reason) =>
        new(FileName, file.Document.LineOf(pointer), key, reason);

    public int LineOf(Subschema schema) => file.Document.LineOf(schema.Pointer);

    public static string Child(string pointer, string segment) =>
        $"{pointer}/{segment.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal)}";

    public static string? TextOf(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;

    /// <returns>The subschemas of a keyword that holds them by name, such as "properties".</returns>
    public static IEnumerable<(string Name, Subschema Schema)> Named(Subschema schema, string keyword)
    {
        if (schema.Node[keyword] is not JsonObject members)
        {
            yield break;
        }

        var pointer = Child(schema.Pointer, keyword);
        foreach (var (name, member) in members)
        {
            if (member is JsonObject node)
            {
                yield return (name, new Subschema(node, Child(pointer, name)));
            }
        }
    }

    /// <returns>The subschemas that describe the values inside a list or a map.</returns>
    public static IEnumerable<Subschema> Contained(Subschema schema) =>
        Single(schema, "items")
            .Concat(Listed(schema, "prefixItems"))
            .Concat(Single(schema, "additionalProperties"))
            .Concat(Named(schema, "patternProperties").Select(member => member.Schema));

    /// <returns>The subschemas that also describe the same value. "if" and "not" only ask questions.</returns>
    public static IEnumerable<Subschema> Branches(Subschema schema) =>
        Listed(schema, "allOf")
            .Concat(Listed(schema, "anyOf"))
            .Concat(Listed(schema, "oneOf"))
            .Concat(Single(schema, "then"))
            .Concat(Single(schema, "else"));

    public static IEnumerable<Subschema> ForMember(Subschema schema, string name)
    {
        var declared = Named(schema, "properties").Where(member => member.Name == name)
            .Concat(Named(schema, "patternProperties")
                .Where(member => Regex.IsMatch(name, member.Name, RegexOptions.CultureInvariant)))
            .Select(member => member.Schema)
            .ToList();
        return declared.Count > 0 ? declared : Single(schema, "additionalProperties");
    }

    public static IEnumerable<Subschema> ForElement(Subschema schema, int index)
    {
        var prefix = Listed(schema, "prefixItems").ToList();
        return index < prefix.Count ? [prefix[index]] : Single(schema, "items");
    }

    /// <returns>The text of a "$ref" that leads nowhere inside this file; null otherwise.</returns>
    public string? BrokenReference(Subschema schema) =>
        TextOf(schema.Node[Reference]) is { } reference && Follow(reference) is null ? reference : null;

    /// <returns>Every subschema that describes the same value as the given one, itself first.</returns>
    public IReadOnlyList<Subschema> SameValue(Subschema schema)
    {
        var found = new List<Subschema>();
        var seen = new HashSet<JsonObject>();
        Gather(schema);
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

            foreach (var branch in Branches(current))
            {
                Gather(branch);
            }
        }
    }

    // Only references into the same file: "#" followed by a JSON pointer.
    private Subschema? Follow(string reference)
    {
        if (reference != "#" && !reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }

        var pointer = reference[1..];
        JsonNode? node = file.Document.Root;
        foreach (var segment in pointer.Split('/').Skip(1))
        {
            var name = segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            node = node is JsonObject members ? members[name] : null;
        }

        return node is JsonObject found ? new Subschema(found, pointer) : null;
    }

    private static IEnumerable<Subschema> Single(Subschema schema, string keyword) =>
        schema.Node[keyword] is JsonObject node ? [new Subschema(node, Child(schema.Pointer, keyword))] : [];

    private static IEnumerable<Subschema> Listed(Subschema schema, string keyword)
    {
        if (schema.Node[keyword] is not JsonArray list)
        {
            yield break;
        }

        var pointer = Child(schema.Pointer, keyword);
        for (var index = 0; index < list.Count; index++)
        {
            if (list[index] is JsonObject node)
            {
                yield return new Subschema(node, Child(pointer, index.ToString(CultureInfo.InvariantCulture)));
            }
        }
    }
}
