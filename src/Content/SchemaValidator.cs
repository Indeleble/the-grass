using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Json.Schema;

namespace TheGrass.Content;

/// <summary>First validation step of ADR-0007: one file against its JSON Schema.</summary>
public sealed class SchemaValidator
{
    internal const string SchemaReference = "$schema";
    internal const string SchemaVersion = "version_esquema";

    private readonly string? _schemaFile;

    // Null when the schema cannot judge any file; its own errors then say why.
    private readonly JsonSchema? _schema;
    private readonly IReadOnlyList<ContentError> _schemaErrors = [];

    /// <param name="schemaText">The JSON Schema.</param>
    /// <param name="schemaFile">Its file, for the errors of the schema itself; null if it has no name here.</param>
    public SchemaValidator(string schemaText, string? schemaFile = null)
    {
        _schemaFile = schemaFile;
        try
        {
            // The library compiles every expression of the schema here.
            // It gives null, without complaint, for the literal null.
            var schema = JsonSchema.FromText(schemaText) ?? throw new JsonException("null is not a schema");

            // It only follows a "$ref" when some data reaches it, and then throws.
            _schemaErrors = BrokenReferences(schemaText, schemaFile ?? string.Empty);
            _schema = _schemaErrors.Count == 0 ? schema : null;
        }
        catch (RegexParseException exception)
        {
            _schemaErrors = ExpressionErrors(schemaText, schemaFile ?? string.Empty, exception);
        }
        catch (JsonException exception)
        {
            var reason = ErrorMessages.NotASchema(exception.Message.ReplaceLineEndings(" "));
            UnusableSchema = new ContentError(schemaFile ?? string.Empty, null, FileReport.RootKey, reason);
            _schemaErrors = [UnusableSchema];
        }
    }

    /// <summary>Why the schema cannot judge any file; empty if it can.</summary>
    internal IReadOnlyList<ContentError> WhyUnusable => _schemaErrors;

    /// <summary>The error of a text that is no JSON Schema at all; null if it is one.</summary>
    internal ContentError? UnusableSchema { get; }

    /// <summary>The version as written: 1.0 is not accepted, although JSON Schema would call it an integer.</summary>
    internal static bool TryReadVersion(JsonObject root, out long version)
    {
        version = 0;
        return root[SchemaVersion] is JsonValue value && value.TryGetValue(out version);
    }

    /// <returns>
    /// Every error of the file, ordered by line and key; empty if the file is valid. A schema that is no
    /// JSON Schema, or has an expression that does not compile or a "$ref" that leads nowhere, cannot judge
    /// the file: its own errors are then the ones returned.
    /// </returns>
    public IReadOnlyList<ContentError> Validate(string file, JsoncDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Root is not JsonObject root)
        {
            return [new ContentError(file, document.LineOf(string.Empty), FileReport.RootKey, ErrorMessages.RootIsNotAnObject)];
        }

        if (_schema is null)
        {
            var schemaFile = _schemaFile ?? SchemaTree.TextOf(root[SchemaReference]) ?? file;
            return [.. _schemaErrors.Select(error => error with { File = schemaFile })];
        }

        var report = new FileReport(file, document);
        var headerErrors = HeaderErrors(report, root).ToList();
        var headerKeys = headerErrors.Select(error => error.Key).ToHashSet(StringComparer.Ordinal);
        var schemaErrors = SchemaErrors(_schema, report, root).Where(error => !headerKeys.Contains(error.Key));
        return [.. headerErrors.Concat(schemaErrors)
            .OrderBy(error => error.Line)
            .ThenBy(error => error.Key, StringComparer.Ordinal)
            .ThenBy(error => error.Reason, StringComparer.Ordinal)];
    }

    // The walk of the schema gives line and key. Where it does not go, such as "not" or "pattern",
    // only the text of the exception is left.
    private static List<ContentError> ExpressionErrors(string schemaText, string schemaFile, RegexParseException exception)
    {
        var located = TreeOf(schemaText, schemaFile) is { } tree ? InFileOrder(tree.InvalidPatterns()) : [];
        return located.Count > 0
            ? located
            : [new ContentError(schemaFile, null, FileReport.RootKey, ErrorMessages.InvalidExpression(exception.Message))];
    }

    private static List<ContentError> BrokenReferences(string schemaText, string schemaFile) =>
        TreeOf(schemaText, schemaFile) is { } tree
            ? InFileOrder(EverySubschema(tree).Select(found => ReferenceFault(tree, found)).OfType<ContentError>())
            : [];

    // A loop of references that never goes down into the data would overflow the stack of the library,
    // which no code can catch: it has to be found before any data reaches it.
    private static ContentError? ReferenceFault(SchemaTree tree, (Subschema Schema, string Key) found)
    {
        var (schema, key) = found;
        if ((tree.BrokenReference(schema) ?? ReferenceFromAnotherBase(schema.Node)) is { } broken)
        {
            return tree.Error(schema.Pointer, key, ErrorMessages.BrokenReference(broken));
        }

        return SchemaTree.TextOf(schema.Node["$ref"]) is { } reference && tree.LeadsBackToItself(schema)
            ? tree.Error(schema.Pointer, key, ErrorMessages.ReferenceLoop(reference))
            : null;
    }

    // The library follows a "$ref" from the nearest "$id", while the project reads it from the root of
    // the file. Under a subschema with its own "$id" the two differ, so no reference is accepted there.
    internal static string? ReferenceFromAnotherBase(JsonObject schema)
    {
        for (JsonNode node = schema; node.Parent is { } parent; node = parent)
        {
            if (node is JsonObject members && SchemaTree.TextOf(members["$id"]) is not null)
            {
                return SchemaTree.TextOf(schema["$ref"]);
            }
        }

        return null;
    }

    private static SchemaTree? TreeOf(string schemaText, string schemaFile) =>
        JsoncReader.TryRead(schemaFile, schemaText, out var document, out _)
            ? new SchemaTree(new ContentFile(schemaFile, document))
            : null;

    private static List<ContentError> InFileOrder(IEnumerable<ContentError> errors) =>
        [.. errors.OrderBy(error => error.Line).ThenBy(error => error.Key, StringComparer.Ordinal)];

    // The walk of the tree leaves out "if" and "not", which only ask questions: their references
    // must lead somewhere too. What is found inside them goes by the key of the field that asks.
    internal static IEnumerable<(Subschema Schema, string Key)> EverySubschema(SchemaTree tree)
    {
        var pending = new Queue<(Subschema Schema, string Key)>(
            tree.Written().Select(written => (written.Schema, written.Key)));
        var seen = new HashSet<JsonObject>();
        while (pending.TryDequeue(out var next))
        {
            if (!seen.Add(next.Schema.Node))
            {
                continue;
            }

            yield return next;
            foreach (var inner in Inside(tree, next.Schema))
            {
                pending.Enqueue((inner, next.Key));
            }
        }
    }

    private static IEnumerable<Subschema> Inside(SchemaTree tree, Subschema schema) =>
        SchemaTree.Named(schema, "properties")
            .Concat(SchemaTree.Named(schema, "$defs"))
            .Select(member => member.Schema)
            .Concat(SchemaTree.Contained(schema))
            .Concat(SchemaTree.Branches(schema))
            .Concat(SchemaTree.Single(schema, "if"))
            .Concat(SchemaTree.Single(schema, "not"))
            .Concat(tree.Target(schema) is { } target ? [target] : []);

    // Mandatory in every file of data/, even if its schema forgets to ask for them.
    private static IEnumerable<ContentError> HeaderErrors(FileReport report, JsonObject root)
    {
        if (!root.TryGetPropertyValue(SchemaReference, out var reference))
        {
            yield return report.AbsentFromRoot(SchemaReference, ErrorMessages.SchemaReferenceAbsent);
        }
        else if (!IsNonEmptyText(reference))
        {
            yield return report.At("/" + SchemaReference, ErrorMessages.SchemaReferenceInvalid);
        }

        if (!root.ContainsKey(SchemaVersion))
        {
            yield return report.AbsentFromRoot(SchemaVersion, ErrorMessages.SchemaVersionAbsent);
        }
        else if (!TryReadVersion(root, out _))
        {
            yield return report.At("/" + SchemaVersion, ErrorMessages.SchemaVersionInvalid);
        }
    }

    private static bool IsNonEmptyText(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue(out string? text) && text.Length > 0;

    private static List<ContentError> SchemaErrors(JsonSchema schema, FileReport report, JsonObject root)
    {
        var results = schema.Evaluate(root, new EvaluationOptions { OutputFormat = OutputFormat.Hierarchical });
        var errors = new List<ContentError>();
        if (!results.IsValid)
        {
            Collect(report, results, errors);
        }

        return errors;
    }

    private static void Collect(FileReport report, EvaluationResults failed, List<ContentError> errors)
    {
        var countBefore = errors.Count;
        foreach (var (keyword, technicalText) in failed.Errors ?? new Dictionary<string, string>())
        {
            errors.AddRange(Explain(report, failed, keyword, technicalText));
        }

        foreach (var detail in failed.Details.Where(detail => !detail.IsValid && Applies(detail, failed)))
        {
            Collect(report, detail, errors);
        }

        // An invalid file must never pass for valid because the library gave no text.
        if (errors.Count == countBefore)
        {
            errors.Add(Unexplained(report, failed));
        }
    }

    private static ContentError Unexplained(FileReport report, EvaluationResults failed) =>
        report.At(failed.InstanceLocation.ToString(), ErrorMessages.Unexplained(failed.EvaluationPath.ToString()));

    private static IEnumerable<ContentError> Explain(
        FileReport report, EvaluationResults failed, string keyword, string technicalText)
    {
        var pointer = failed.InstanceLocation.ToString();

        // A "false" subschema reports without a keyword: only the path tells where it came from.
        if (keyword.Length == 0)
        {
            keyword = LastSegment(failed.EvaluationPath.ToString());
            if (keyword != "additionalProperties")
            {
                return [Unexplained(report, failed)];
            }
        }

        var reason = ErrorMessages.ForKeyword(keyword, technicalText);
        return keyword == "required"
            ? MissingNames(technicalText).Select(name => report.AbsentFrom(pointer, name, reason))
            : [report.At(pointer, reason)];
    }

    // The library gives one text per object; the names are the JSON list inside it (version pinned in the csproj).
    private static string[] MissingNames(string technicalText)
    {
        var start = technicalText.IndexOf('[', StringComparison.Ordinal);
        var end = technicalText.LastIndexOf(']');
        return JsonSerializer.Deserialize<string[]>(technicalText.AsSpan(start, end - start + 1))!;
    }

    /// <summary>False for the branches whose failure is not an error of the file.</summary>
    private static bool Applies(EvaluationResults branch, EvaluationResults parent)
    {
        var segments = branch.EvaluationPath.ToString().Split('/');
        if (segments[^1] == "if")
        {
            return false;
        }

        // Alternatives are written as "anyOf/<index>": once one holds, the others are irrelevant.
        if (segments.Length < 2 || segments[^2] is not ("anyOf" or "oneOf"))
        {
            return true;
        }

        var prefix = string.Join('/', segments[..^1]) + "/";
        return !parent.Details.Any(sibling =>
            sibling.IsValid && sibling.EvaluationPath.ToString().StartsWith(prefix, StringComparison.Ordinal));
    }

    private static string LastSegment(string path) => path[(path.LastIndexOf('/') + 1)..];
}
