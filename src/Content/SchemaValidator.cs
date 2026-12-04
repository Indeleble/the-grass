using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;

namespace TheGrass.Content;

/// <summary>First validation step of ADR-0007: one file against its JSON Schema.</summary>
public sealed class SchemaValidator
{
    private const string SchemaReference = "$schema";
    private const string SchemaVersion = "version_esquema";
    private const string RootKey = "$";

    private readonly JsonSchema _schema;

    public SchemaValidator(string schemaText) => _schema = JsonSchema.FromText(schemaText);

    /// <returns>Every error of the file, ordered by line and key; empty if the file is valid.</returns>
    public IReadOnlyList<ContentError> Validate(string file, JsoncDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Root is not JsonObject root)
        {
            return [new ContentError(file, document.LineOf(string.Empty), RootKey, ErrorMessages.RootIsNotAnObject)];
        }

        var report = new FileReport(file, document, root);
        var headerErrors = HeaderErrors(report, root).ToList();
        var headerKeys = headerErrors.Select(error => error.Key).ToHashSet(StringComparer.Ordinal);
        var schemaErrors = SchemaErrors(report, root).Where(error => !headerKeys.Contains(error.Key));
        return [.. headerErrors.Concat(schemaErrors)
            .OrderBy(error => error.Line)
            .ThenBy(error => error.Key, StringComparer.Ordinal)
            .ThenBy(error => error.Reason, StringComparer.Ordinal)];
    }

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

        if (!root.TryGetPropertyValue(SchemaVersion, out var version))
        {
            yield return report.AbsentFromRoot(SchemaVersion, ErrorMessages.SchemaVersionAbsent);
        }
        else if (!IsInteger(version))
        {
            yield return report.At("/" + SchemaVersion, ErrorMessages.SchemaVersionInvalid);
        }
    }

    private static bool IsNonEmptyText(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue(out string? text) && text.Length > 0;

    // As written: 1.0 is not accepted, although JSON Schema would call it an integer.
    private static bool IsInteger(JsonNode? node) => node is JsonValue value && value.TryGetValue(out long _);

    private List<ContentError> SchemaErrors(FileReport report, JsonObject root)
    {
        var results = _schema.Evaluate(root, new EvaluationOptions { OutputFormat = OutputFormat.Hierarchical });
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

    /// <summary>Turns places of one file, given as JSON pointers, into errors that name line and key.</summary>
    private sealed class FileReport(string file, JsoncDocument document, JsonObject root)
    {
        public ContentError At(string pointer, string reason) =>
            new(file, document.LineOf(pointer), pointer.Length == 0 ? RootKey : KeyOf(pointer), reason);

        /// <summary>An absent key has no line of its own: it takes that of the object that lacks it.</summary>
        public ContentError AbsentFrom(string objectPointer, string name, string reason) =>
            new(file, document.LineOf(objectPointer), objectPointer.Length == 0 ? name : $"{KeyOf(objectPointer)}.{name}", reason);

        public ContentError AbsentFromRoot(string name, string reason) => AbsentFrom(string.Empty, name, reason);

        // Dotted names, with the elements of a list named by their ID when they have one.
        private string KeyOf(string pointer)
        {
            JsonNode? node = root;
            var names = new List<string>();
            foreach (var segment in pointer.Split('/').Skip(1))
            {
                var name = segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
                if (node is JsonArray list)
                {
                    node = list[int.Parse(name, CultureInfo.InvariantCulture)];
                    names.Add(IdOf(node) ?? name);
                }
                else
                {
                    node = node![name];
                    names.Add(name);
                }
            }

            return string.Join('.', names);
        }

        private static string? IdOf(JsonNode? element) =>
            element is JsonObject entry && IsNonEmptyText(entry["id"]) ? entry["id"]!.GetValue<string>() : null;
    }
}
