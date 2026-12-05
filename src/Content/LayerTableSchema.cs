using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The schema of the files of a table, applied to the entries of layers.</summary>
internal sealed class LayerTableSchema
{
    private const string Properties = "properties";
    private const string Items = "items";
    private const string AdditionalProperties = "additionalProperties";
    private const string UnevaluatedProperties = "unevaluatedProperties";
    private const string DependentSchemas = "dependentSchemas";

    // An entry may use the whole depth of the file it was read from; the made up file puts a root and
    // a list around it. If the composed content is then too deep for a file, that is said of the mod.
    private static readonly JsonDocumentOptions MadeUpFileOptions = new() { MaxDepth = JsoncReader.MaxDepth + 2 };

    // What the root of a file asks only in some cases cannot be judged without the rest of the file.
    private static readonly string[] ConditionalKeywords =
        ["if", "then", "else", "anyOf", "oneOf", "not", DependentSchemas];

    private readonly string _table;

    // One entry alone cannot meet the rules of the whole list, such as how many it holds.
    private readonly SchemaValidator _oneEntry;
    private readonly SchemaValidator _wholeList;

    private LayerTableSchema(string table, SchemaValidator oneEntry, SchemaValidator wholeList) =>
        (_table, _oneEntry, _wholeList) = (table, oneEntry, wholeList);

    /// <returns>False, with the reasons, if the schema of the table cannot judge entries.</returns>
    public static bool TryCreate(
        TableSource table,
        [NotNullWhen(true)] out LayerTableSchema? schema,
        out IReadOnlyList<ContentError> errors)
    {
        schema = null;
        if (!TryReadEntriesSchema(table, out var document, out var error))
        {
            errors = [error];
            return false;
        }

        var root = (JsonObject)document.Root!;

        // Before the conditions are taken away, and with them any rule of the list they hold.
        var unmet = ListRulesUnderConditions(table.Table, table.SchemaFile, document);
        KeepWhatLayersCanMeet(table.Table, document);
        var wholeList = new SchemaValidator(root.ToJsonString());
        var items = root[Properties]![table.Table]![Items]!.DeepClone();
        root[Properties]![table.Table] = new JsonObject { ["type"] = "array", [Items] = items };
        var oneEntry = new SchemaValidator(root.ToJsonString());

        // The validators compile a rewritten schema: its lines are not those of the file.
        errors = [.. unmet, .. wholeList.WhyUnusable.Select(found => Unusable(table, found with { Line = null }))];
        schema = errors.Count == 0 ? new LayerTableSchema(table.Table, oneEntry, wholeList) : null;
        return schema is not null;
    }

    /// <returns>
    /// An error for each condition at the root of the schema that holds a rule of the list: layers could not be
    /// held to it. None if the schema cannot be read, which others report.
    /// </returns>
    public static IReadOnlyList<ContentError> ListRulesUnderConditions(TableSource table) =>
        JsoncReader.TryRead(table.SchemaFile, table.SchemaText, out var document, out _)
            ? ListRulesUnderConditions(table.Table, table.SchemaFile, document)
            : [];

    private static List<ContentError> ListRulesUnderConditions(string table, string schemaFile, JsoncDocument document)
    {
        var tree = new SchemaTree(new ContentFile(schemaFile, document));
        if (tree.Root is not { } root)
        {
            return [];
        }

        return
        [
            .. from applying in tree.AlwaysApplying([root])
               from keyword in ConditionalKeywords
               where Under(applying, keyword).Any(held => SpeaksOfList(tree, held, table, []))
               let pointer = JsonPointerText.Child(applying.Pointer, keyword)
               let key = string.Join('.', JsonPointerText.Segments(pointer))
               select tree.Error(pointer, key, ErrorMessages.UnusableTableSchema(table, ErrorMessages.ListRuleUnderCondition(keyword))),
        ];
    }

    private static IEnumerable<Subschema> Under(Subschema schema, string keyword) =>
        keyword == DependentSchemas
            ? SchemaTree.Named(schema, keyword).Select(member => member.Schema)
            : SchemaTree.Single(schema, keyword).Concat(SchemaTree.Listed(schema, keyword));

    /// <param name="seen">The subschemas already looked into: references may go round.</param>
    private static bool SpeaksOfList(SchemaTree tree, Subschema schema, string table, HashSet<JsonObject> seen) =>
        seen.Add(schema.Node)
        && tree.SameValue(schema).Any(same =>
            SchemaTree.IsNamed(same, table)
            || SchemaTree.Single(same, AdditionalProperties).Any()
            || RulesTheUnevaluated(tree, same)
            // «if» and «not» do not describe the value, so SameValue leaves them out.
            || ConditionalKeywords.SelectMany(keyword => Under(same, keyword))
                .Any(held => SpeaksOfList(tree, held, table, seen)));

    // A list nobody names there is left to «unevaluatedProperties», unless «additionalProperties» takes it.
    private static bool RulesTheUnevaluated(SchemaTree tree, Subschema schema) =>
        SchemaTree.Single(schema, UnevaluatedProperties).Any()
        && !tree.AlwaysApplying([schema]).Any(applying => applying.Node.ContainsKey(AdditionalProperties));

    /// <returns>The errors of the entry of a change, with the file and line where it was written.</returns>
    public IEnumerable<ContentError> ValidateEntry(SourcedChange change)
    {
        var written = change.WrittenEntry();
        var isPatch = change.Operation == LayerOperation.Patch;
        var entry = isPatch && written is JsonObject patch ? WithoutRemovals(patch) : written;
        var entryInList = $"/{_table}/0";
        var errors = Validate(_oneEntry, change.Source.File, [entry], pointer =>
            change.Source.Document.LineOf(pointer.StartsWith(entryInList, StringComparison.Ordinal)
                ? change.EntryPointer + pointer[entryInList.Length..]
                : change.EntryPointer));
        var found = isPatch ? errors.Where(error => !IsAllowedInAPatch(error, entry)).ToList() : [.. errors];

        // A schema may not ask for objects with an id; a table holds nothing else.
        if (found.Count == 0 && EntryListValidator.IdOf(written) is null)
        {
            var line = change.Source.Document.LineOf(change.EntryPointer);
            found.Add(new ContentError(change.Source.File, line, _table, ErrorMessages.EntryWithoutId));
        }

        return found;
    }

    /// <returns>The errors of the composed entries: they name the origin and have no line.</returns>
    public IReadOnlyList<ContentError> ValidateComposed(
        string origin, IReadOnlyList<ContentEntry<JsonObject>> entries) =>
        [.. Validate(_wholeList, origin, entries.Select(entry => entry.Value), _ => 0)
            .Select(error => error with { Line = null })];

    private static bool TryReadEntriesSchema(
        TableSource table,
        [NotNullWhen(true)] out JsoncDocument? document,
        [NotNullWhen(false)] out ContentError? error)
    {
        if (!JsoncReader.TryRead(table.SchemaFile, table.SchemaText, out document, out var unreadable))
        {
            error = Unusable(table, unreadable);
            return false;
        }

        var list = ((document.Root as JsonObject)?[Properties] as JsonObject)?[table.Table] as JsonObject;
        error = list?[Items] is null
            ? Unusable(table, new ContentError(
                table.SchemaFile, null, $"{Properties}.{table.Table}.{Items}", ErrorMessages.SchemaWithoutEntries(table.Table)))
            : null;
        return error is null;
    }

    private static ContentError Unusable(TableSource table, ContentError found) =>
        found with { File = table.SchemaFile, Reason = ErrorMessages.UnusableTableSchema(table.Table, found.Reason) };

    // The header and the other keys of the file are not the business of a layer.
    private static void KeepWhatLayersCanMeet(string table, JsoncDocument document)
    {
        var tree = new SchemaTree(new ContentFile(table, document));
        foreach (var applying in tree.AlwaysApplying([tree.Root!]))
        {
            foreach (var keyword in ConditionalKeywords)
            {
                applying.Node.Remove(keyword);
            }
        }

        var properties = tree.Root!.Node[Properties]!;
        properties[SchemaValidator.SchemaReference] = new JsonObject();
        properties[SchemaValidator.SchemaVersion] = new JsonObject();
    }

    // The entries are validated inside a file made up around them, which has the shape the schema expects.
    // Only what it says of the list counts: the made up file lacks the rest of what its root may ask.
    private IEnumerable<ContentError> Validate(
        SchemaValidator validator, string file, IEnumerable<JsonNode?> entries, Func<string, int> lineOf)
    {
        var text = new JsonObject
        {
            [SchemaValidator.SchemaReference] = _table,
            [SchemaValidator.SchemaVersion] = 1,
            [_table] = new JsonArray([.. entries.Select(entry => entry?.DeepClone())]),
        }.ToJsonString();

        // Read from text, like a file: the validator expects numbers as they are read.
        var root = JsonNode.Parse(text, documentOptions: MadeUpFileOptions);
        var lines = new Dictionary<string, int>(StringComparer.Ordinal);
        AddLines(lines, root, string.Empty, lineOf);
        return validator.Validate(file, new JsoncDocument(root, lines)).Where(IsAboutTheList);
    }

    private bool IsAboutTheList(ContentError error) =>
        error.Key == _table || error.Key.StartsWith($"{_table}.", StringComparison.Ordinal);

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
        var path = error.Key[$"{_table}.{name}.".Length..];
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
