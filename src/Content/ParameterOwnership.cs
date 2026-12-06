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
    private const string OwnerKeyword = "x-owner";
    private const string CitationKeyword = "x-cites";

    public static ConventionReport Check(IReadOnlyList<ContentFile> schemas, IReadOnlyList<DataFile> data)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        ArgumentNullException.ThrowIfNull(data);

        // By file, so that the place reported as the first one does not depend on the order of the input.
        var others = SchemaLinker.Among(schemas);
        var read = schemas.OrderBy(schema => schema.File, StringComparer.Ordinal)
            .Select(schema => SchemaLinker.Link(schema, others))
            .Select(linked => (Linked: linked, Tree: new SchemaTree(linked.File)))
            .ToList();
        var files = data.OrderBy(file => file.Content.File, StringComparer.Ordinal).ToList();
        var defined = read.SelectMany(schema => Declared(schema.Linked, schema.Tree)).ToList();
        var citable = defined.Where(parameter => parameter.Owner is not null)
            .Select(parameter => $"{parameter.Owner}.{parameter.Name}")
            .ToHashSet(StringComparer.Ordinal);

        var errors = read.SelectMany(schema => schema.Linked.Errors)
            .Concat(read.SelectMany(schema => SchemaFaults(schema.Tree).Select(schema.Linked.AtSource)))
            .Concat(Repeated(defined))
            .Concat(Repeated(files.SelectMany(file => Written(file.Content))))
            .Concat(files.SelectMany(file => UnknownCitations(file, others, citable)));
        return ConventionReport.Of(schemas.Count, errors);
    }

    private static IEnumerable<ContentError> SchemaFaults(SchemaTree tree) =>
        (OwnerOf(tree) is null
            ? new[] { tree.Error(string.Empty, OwnerKeyword, ErrorMessages.SchemaWithoutOwner) }
            : [])
        .Concat(tree.MalformedMarks(CitationKeyword))
        .Concat(CitationMarksOutsideText(tree))
        .Concat(tree.InvalidPatterns());

    // A citation is a key written as text: marked on anything else, nothing would verify it.
    private static IEnumerable<ContentError> CitationMarksOutsideText(SchemaTree tree) =>
        tree.Written()
            .Where(written => IsCitation(written.Schema) && !tree.IsText(written))
            .Select(written => tree.Error(written.Schema.Pointer, written.Key, ErrorMessages.CitationMarkOutsideText));

    private static string? OwnerOf(SchemaTree tree) =>
        SchemaTree.TextOf(tree.Root?.Node[OwnerKeyword]) is { Length: > 0 } owner ? owner : null;

    // The parameters of a system are the keys at the root: what is inside them are fields of their values.
    private static IEnumerable<Parameter> Declared(LinkedSchema linked, SchemaTree tree)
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
            .Select(member => new Parameter(member.Name, owner, tree.FileName, DeclaringLine(member.Schema)));

        // What is taken from another file is declared by the system that takes it: its root stands for it.
        int DeclaringLine(Subschema member) =>
            linked.IsElsewhere(tree.LineOf(member)) ? tree.LineOf(root) : tree.LineOf(member);
    }

    private static IEnumerable<Parameter> Written(ContentFile data) =>
        data.Document.Root is JsonObject root
            ? root.Where(member => !SchemaTree.IsHeader(member.Key)).Select(member => new Parameter(
                member.Key,
                null,
                data.File,
                data.Document.LineOf(JsonPointerText.Child(string.Empty, member.Key)),
                data.Document.MigratedFrom))
            : [];

    private static IEnumerable<ContentError> Repeated(IEnumerable<Parameter> parameters) =>
        parameters.GroupBy(parameter => parameter.Name, StringComparer.Ordinal)
            .SelectMany(places => places.Skip(1).Select(place => RepeatOf(places.First(), place)));

    private static ContentError RepeatOf(Parameter first, Parameter again) =>
        new(again.File, again.Line, again.Name, ErrorMessages.RepeatedParameter(first.File, first.Line, first.MigratedFrom));

    private static IEnumerable<ContentError> UnknownCitations(
        DataFile data, SchemaFiles others, HashSet<string> citable)
    {
        var report = new FileReport(data.Content.File, data.Content.Document);
        var schema = new SchemaTree(SchemaLinker.Link(data.Schema, others).File);
        return
            from written in new DataDescription(schema).Texts(data.Content.Document.Root)
            where written.Reading.Marks(CitationOf).Any() && !citable.Contains(written.Text)
            select report.At(written.Pointer, ErrorMessages.UnknownCitation(written.Text));
    }

    /// <returns>The keyword if the subschema is marked as a citation; null otherwise.</returns>
    internal static string? CitationOf(Subschema schema) => IsCitation(schema) ? CitationKeyword : null;

    private static bool IsCitation(Subschema schema) => SchemaTree.IsMarked(schema.Node, CitationKeyword);

    /// <summary>One place where a parameter is declared by a schema or written by a data file.</summary>
    private sealed record Parameter(string Name, string? Owner, string File, int Line, long? MigratedFrom = null);
}
