using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A data file and the schema that describes it.</summary>
public sealed record DataFile(ContentFile Content, ContentFile Schema);

/// <summary>One owner per parameter (ADR-0007): no repeated keys, and citations by key that exist.</summary>
public static class ParameterOwnership
{
    private const string OwnerKeyword = "x-duena";
    private const string CitationKeyword = "x-cita";

    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas, IReadOnlyList<DataFile> data)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        ArgumentNullException.ThrowIfNull(data);

        // By file, so that the place reported as the first one does not depend on the order of the input.
        var trees = schemas.Select(schema => new SchemaTree(schema))
            .OrderBy(tree => tree.FileName, StringComparer.Ordinal)
            .ToList();
        var files = data.OrderBy(file => file.Content.File, StringComparer.Ordinal).ToList();
        var defined = trees.SelectMany(Declared).ToList();
        var citable = defined.Where(parameter => parameter.Owner is not null)
            .Select(parameter => $"{parameter.Owner}.{parameter.Name}")
            .ToHashSet(StringComparer.Ordinal);

        var errors = trees.Where(tree => OwnerOf(tree) is null)
            .Select(tree => tree.Error(string.Empty, OwnerKeyword, ErrorMessages.SchemaWithoutOwner))
            .Concat(trees.SelectMany(tree => tree.MalformedMarks(CitationKeyword)))
            .Concat(trees.SelectMany(CitationMarksOutsideText))
            .Concat(trees.SelectMany(InvalidPatterns))
            .Concat(Repeated(defined))
            .Concat(Repeated(files.SelectMany(file => Written(file.Content))))
            .Concat(files.SelectMany(file => UnknownCitations(file, citable)));
        return ConventionReport.Of(schemas.Count, errors);
    }

    // A citation is a key written as text: marked on anything else, nothing would verify it.
    private static IEnumerable<ContentError> CitationMarksOutsideText(SchemaTree tree) =>
        tree.Written()
            .Where(written => IsCitation(written.Schema) && !IsText(tree, written))
            .Select(written => tree.Error(written.Schema.Pointer, written.Key, ErrorMessages.CitationMarkOutsideText));

    private static bool IsText(SchemaTree tree, WrittenSubschema written) =>
        tree.AlwaysApplying(written.Surrounding.Prepend(written.Schema))
            .Any(schema => SchemaTree.TextOf(schema.Node["type"]) == "string");

    private static IEnumerable<ContentError> InvalidPatterns(SchemaTree tree) =>
        from written in tree.Written()
        from member in SchemaTree.Named(written.Schema, "patternProperties")
        where !SchemaTree.IsPattern(member.Name)
        select tree.Error(member.Schema.Pointer, written.Key, ErrorMessages.InvalidPattern(member.Name));

    private static string? OwnerOf(SchemaTree tree) =>
        SchemaTree.TextOf(tree.Root?.Node[OwnerKeyword]) is { Length: > 0 } owner ? owner : null;

    // The parameters of a system are the keys at the root: what is inside them are fields of their values.
    private static IEnumerable<Parameter> Declared(SchemaTree tree)
    {
        if (tree.Root is not { } root)
        {
            return [];
        }

        var owner = OwnerOf(tree);
        return tree.SameValue(root)
            .SelectMany(part => SchemaTree.Named(part, "properties"))
            .Where(member => !SchemaTree.IsHeader(member.Name))
            .DistinctBy(member => member.Name)
            .Select(member => new Parameter(member.Name, owner, tree.FileName, tree.LineOf(member.Schema)));
    }

    private static IEnumerable<Parameter> Written(ContentFile data) =>
        data.Document.Root is JsonObject root
            ? root.Where(member => !SchemaTree.IsHeader(member.Key)).Select(member => new Parameter(
                member.Key, null, data.File, data.Document.LineOf(SchemaTree.Child(string.Empty, member.Key))))
            : [];

    private static IEnumerable<ContentError> Repeated(IEnumerable<Parameter> parameters) =>
        parameters.GroupBy(parameter => parameter.Name, StringComparer.Ordinal)
            .SelectMany(places => places.Skip(1).Select(place => new ContentError(
                place.File, place.Line, place.Name, ErrorMessages.RepeatedParameter(places.First().File, places.First().Line))));

    private static List<ContentError> UnknownCitations(DataFile data, HashSet<string> citable)
    {
        var tree = new SchemaTree(data.Schema);
        var errors = new List<ContentError>();
        if (tree.Root is { } root)
        {
            Visit(data.Content.Document.Root, [root], (string.Empty, string.Empty));
        }

        return errors;

        // Walks the data and, beside it, every subschema that describes each of its values.
        void Visit(JsonNode? node, IEnumerable<Subschema> schemas, (string Pointer, string Key) place)
        {
            var applicable = schemas.SelectMany(tree.SameValue).ToList();
            if (SchemaTree.TextOf(node) is { } cited && applicable.Any(IsCitation) && !citable.Contains(cited))
            {
                var line = data.Content.Document.LineOf(place.Pointer);
                errors.Add(new ContentError(data.Content.File, line, place.Key, ErrorMessages.UnknownCitation(cited)));
            }

            foreach (var (segment, name, child, childSchemas) in Children(node, applicable))
            {
                var key = place.Key.Length == 0 ? name : $"{place.Key}.{name}";
                Visit(child, childSchemas, (SchemaTree.Child(place.Pointer, segment), key));
            }
        }
    }

    private static bool IsCitation(Subschema schema) => SchemaTree.IsMarked(schema.Node, CitationKeyword);

    // Elements of a list are named by their ID when they have one, as in the errors of the schema.
    private static IEnumerable<(string Segment, string Name, JsonNode? Node, IEnumerable<Subschema> Schemas)> Children(
        JsonNode? node, List<Subschema> applicable) => node switch
        {
            JsonObject members => members.Select(member => (
                member.Key,
                member.Key,
                member.Value,
                applicable.SelectMany(schema => SchemaTree.ForMember(schema, member.Key)))),
            JsonArray list => list.Select((element, index) =>
            {
                var position = index.ToString(CultureInfo.InvariantCulture);
                var id = element is JsonObject entry ? SchemaTree.TextOf(entry["id"]) : null;
                return (
                    position,
                    string.IsNullOrEmpty(id) ? position : id,
                    element,
                    applicable.SelectMany(schema => SchemaTree.ForElement(schema, index)));
            }),
            _ => [],
        };

    /// <summary>One place where a parameter is declared by a schema or written by a data file.</summary>
    private sealed record Parameter(string Name, string? Owner, string File, int Line);
}
