using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The schema of the files of a table, applied to the entries of layers.</summary>
internal sealed class LayerTableSchema(LayeredTable table)
{
    private const string Required = "required";
    private const string Properties = "properties";
    private const string Items = "items";
    private static readonly JsonDocumentOptions SchemaOptions =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    // One entry alone cannot meet the rules of the whole list, such as how many it holds.
    private readonly SchemaValidator _oneEntry = ValidatorOf(table, itemsOnly: true);
    private readonly SchemaValidator _wholeList = ValidatorOf(table, itemsOnly: false);

    /// <returns>The errors of the entry of a change, with the file and line where it was written.</returns>
    public IEnumerable<ContentError> ValidateEntry(SourcedChange change)
    {
        var written = change.WrittenEntry();
        var isPatch = change.Operation == LayerOperation.Patch;
        var entry = isPatch && written is JsonObject patch ? WithoutRemovals(patch) : written;
        var entryInList = $"/{table.Name}/0";
        var errors = Validate(_oneEntry, change.Source.File, [entry], pointer =>
            change.Source.Document.LineOf(pointer.StartsWith(entryInList, StringComparison.Ordinal)
                ? change.EntryPointer + pointer[entryInList.Length..]
                : change.EntryPointer));
        return isPatch ? errors.Where(error => !IsAllowedInAPatch(error, entry)) : errors;
    }

    /// <returns>The errors of the composed entries: they name the origin and have no line.</returns>
    public IReadOnlyList<ContentError> ValidateComposed(
        string origin, IReadOnlyList<ContentEntry<JsonObject>> entries) =>
        [.. Validate(_wholeList, origin, entries.Select(entry => entry.Value), _ => 0)
            .Select(error => error with { Line = null })];

    // The entries are validated inside a file made up around them, which has the shape the schema expects.
    private IReadOnlyList<ContentError> Validate(
        SchemaValidator validator, string file, IEnumerable<JsonNode?> entries, Func<string, int> lineOf)
    {
        var text = new JsonObject
        {
            [SchemaValidator.SchemaReference] = table.Name,
            [SchemaValidator.SchemaVersion] = 1,
            [table.Name] = new JsonArray([.. entries.Select(entry => entry?.DeepClone())]),
        }.ToJsonString();

        // Read from text, like a file: the validator expects numbers as they are read.
        var root = JsonNode.Parse(text);
        var lines = new Dictionary<string, int>(StringComparer.Ordinal);
        AddLines(lines, root, string.Empty, lineOf);
        return validator.Validate(file, new JsoncDocument(root, lines));
    }

    private static void AddLines(
        Dictionary<string, int> lines, JsonNode? node, string pointer, Func<string, int> lineOf)
    {
        lines[pointer] = lineOf(pointer);
        IEnumerable<(string Segment, JsonNode? Node)> members = node switch
        {
            JsonObject entry => entry.Select(pair => (pair.Key, pair.Value)),
            JsonArray list => list.Select((element, index) => (index.ToString(CultureInfo.InvariantCulture), element)),
            _ => [],
        };
        foreach (var (segment, member) in members)
        {
            AddLines(lines, member, JsonPointerText.Child(pointer, segment), lineOf);
        }
    }

    // The other required keys of the file, and its header, are not the business of a layer.
    private static SchemaValidator ValidatorOf(LayeredTable table, bool itemsOnly)
    {
        var schema = JsonNode.Parse(table.SchemaText, documentOptions: SchemaOptions)!.AsObject();
        schema.Remove(Required);
        schema[Properties]![SchemaValidator.SchemaReference] = new JsonObject();
        schema[Properties]![SchemaValidator.SchemaVersion] = new JsonObject();
        if (itemsOnly)
        {
            var items = schema[Properties]![table.Name]![Items]!.DeepClone();
            schema[Properties]![table.Name] = new JsonObject { ["type"] = "array", [Items] = items };
        }

        return new SchemaValidator(schema.ToJsonString());
    }

    // In a merge patch null removes a name: it is not a value to validate.
    private static JsonObject WithoutRemovals(JsonObject patch)
    {
        var kept = new JsonObject();
        foreach (var (name, value) in patch)
        {
            if (value is not null)
            {
                kept[name] = value is JsonObject nested ? WithoutRemovals(nested) : value.DeepClone();
            }
        }

        return kept;
    }

    // A patch says only what changes, so it may leave required keys out. Not its id, and not
    // those inside a list, which replaces the old one whole.
    private bool IsAllowedInAPatch(ContentError error, JsonNode? patch)
    {
        if (!error.Reason.StartsWith(ErrorMessages.MissingKey, StringComparison.Ordinal))
        {
            return false;
        }

        var name = EntryListValidator.IdOf(patch) ?? "0";
        var path = error.Key[$"{table.Name}.{name}.".Length..];
        return path != EntryListValidator.Id && !GoesThroughAList(patch, path);
    }

    private static bool GoesThroughAList(JsonNode? node, string path)
    {
        foreach (var segment in path.Split('.'))
        {
            if (node is JsonArray)
            {
                return true;
            }

            node = (node as JsonObject)?[segment];
        }

        return false;
    }
}
