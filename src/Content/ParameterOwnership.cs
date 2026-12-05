using System;
using System.Collections.Generic;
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
            .Concat(trees.SelectMany(tree => tree.InvalidPatterns()))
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

    private static IEnumerable<ContentError> UnknownCitations(DataFile data, HashSet<string> citable)
    {
        var report = new FileReport(data.Content.File, data.Content.Document);
        return
            from value in new SchemaTree(data.Schema).Describe(data.Content.Document.Root)
            let cited = SchemaTree.TextOf(value.Node)
            where cited is not null && value.Schemas.Any(IsCitation) && !citable.Contains(cited)
            select report.At(value.Pointer, ErrorMessages.UnknownCitation(cited));
    }

    private static bool IsCitation(Subschema schema) => SchemaTree.IsMarked(schema.Node, CitationKeyword);

    /// <summary>One place where a parameter is declared by a schema or written by a data file.</summary>
    private sealed record Parameter(string Name, string? Owner, string File, int Line);
}
