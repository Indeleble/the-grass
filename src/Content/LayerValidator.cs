using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One kind of content that layers can change.</summary>
/// <param name="Name">The name of the table and of the list that holds its entries in the schema.</param>
/// <param name="SchemaText">The JSON Schema of the files of the table.</param>
/// <param name="Build">Turns the composed entries, already valid, into the typed table of the content set.</param>
public sealed record LayeredTable(
    string Name, string SchemaText, Func<IReadOnlyList<ContentEntry<JsonObject>>, object> Build);

/// <summary>One change of a layer and where its entry was written.</summary>
public sealed record SourcedChange(string Table, LayerOperation Operation, ContentFile Source, string EntryPointer);

/// <summary>The changes one origin, the base game or a mod, makes to the tables, in the order they apply.</summary>
public sealed record SourcedLayer(string Origin, IReadOnlyList<SourcedChange> Changes);

/// <summary>A layer in the state «Con error»: none of its changes is applied.</summary>
public sealed record LayerWithError(string Origin, IReadOnlyList<ContentError> Errors);

/// <summary>Validates each layer before and after composing it (ADR-0007, Decision 5 and question 1).</summary>
public static class LayerValidator
{
    /// <summary>Applies the layers in load order, the base game first, leaving out those with errors.</summary>
    /// <returns>False, with no content, if the base game has errors.</returns>
    public static bool TryBuild(
        IReadOnlyList<LayeredTable> tables,
        IReadOnlyList<SourcedLayer> layers,
        [NotNullWhen(true)] out ContentSet? content,
        out IReadOnlyList<LayerWithError> withError)
    {
        ArgumentNullException.ThrowIfNull(tables);
        ArgumentNullException.ThrowIfNull(layers);
        ArgumentOutOfRangeException.ThrowIfZero(layers.Count);

        var states = tables.Select(table => new TableState(table)).ToList();
        var loadOrder = new List<string>();
        var rejected = new List<LayerWithError>();
        withError = rejected;
        content = null;
        for (var index = 0; index < layers.Count; index++)
        {
            var isBaseGame = index == 0;
            var errors = Apply(layers[index], states, isBaseGame);
            if (errors.Count == 0)
            {
                loadOrder.Add(layers[index].Origin);
                continue;
            }

            rejected.Add(new LayerWithError(layers[index].Origin, errors));
            if (isBaseGame)
            {
                return false;
            }
        }

        content = ContentSet.Create(
            states.ToDictionary(state => state.Table.Name, state => state.Table.Build(state.Entries)), loadOrder);
        return true;
    }

    // A layer goes in whole or not at all: no table changes unless every one of them accepts it.
    private static List<ContentError> Apply(SourcedLayer layer, List<TableState> states, bool isBaseGame)
    {
        var errors = layer.Changes.SelectMany(change => EntryErrors(change, states)).ToList();
        if (errors.Count > 0)
        {
            return errors;
        }

        // The base game answers for every table, even for one it says nothing about.
        var attempts = states
            .Where(state => isBaseGame || layer.Changes.Any(change => change.Table == state.Table.Name))
            .Select(state => state.Try(layer))
            .ToList();
        errors = attempts.SelectMany(attempt => attempt.Errors).ToList();
        if (errors.Count == 0)
        {
            attempts.ForEach(attempt => attempt.Accept());
        }

        return errors;
    }

    private static IEnumerable<ContentError> EntryErrors(SourcedChange change, List<TableState> states)
    {
        var state = states.Find(state => state.Table.Name == change.Table);
        return state is null
            ? [new ContentError(
                change.Source.File,
                change.Source.Document.LineOf(change.EntryPointer),
                FileReport.RootKey,
                ErrorMessages.UnknownTable(change.Table))]
            : state.Schema.ValidateEntry(change);
    }

    private static JsonNode? EntryOf(SourcedChange change) =>
        new FileReport(change.Source.File, change.Source.Document).NodeAt(change.EntryPointer);

    private sealed record Attempt(IReadOnlyList<ContentError> Errors, Action Accept);

    /// <summary>What the accepted layers have made of one table.</summary>
    private sealed class TableState(LayeredTable table)
    {
        private readonly List<ContentLayer> _accepted = [];

        public LayeredTable Table { get; } = table;

        public TableSchema Schema { get; } = new(table);

        public IReadOnlyList<ContentEntry<JsonObject>> Entries { get; private set; } = [];

        public Attempt Try(SourcedLayer layer)
        {
            var added = new ContentLayer(
                layer.Origin,
                [.. layer.Changes
                    .Where(change => change.Table == Table.Name)
                    .Select(change => new ContentChange(change.Operation, EntryOf(change)!.AsObject()))]);
            var composed = LayerComposer.TryCompose([.. _accepted, added], out var entries, out var errors);
            if (composed)
            {
                errors = Schema.ValidateComposed(layer.Origin, entries);
            }

            return new Attempt(errors, () =>
            {
                _accepted.Add(added);
                Entries = entries;
            });
        }
    }

    /// <summary>The schema of the files of a table, applied to the entries of layers.</summary>
    private sealed class TableSchema(LayeredTable table)
    {
        private const string Required = "required";
        private const string Properties = "properties";
        private const string Items = "items";
        private const string Id = "id";
        private const string SchemaReference = "$schema";

        private static readonly JsonDocumentOptions SchemaOptions =
            new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

        // One entry alone cannot meet the rules of the whole list, such as how many it holds.
        private readonly SchemaValidator _oneEntry = ValidatorOf(table, itemsOnly: true);
        private readonly SchemaValidator _wholeList = ValidatorOf(table, itemsOnly: false);

        /// <returns>The errors of the entry of a change, with the file and line where it was written.</returns>
        public IEnumerable<ContentError> ValidateEntry(SourcedChange change)
        {
            var written = EntryOf(change);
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
                [SchemaReference] = table.Name,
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
                AddLines(lines, member, SchemaTree.Child(pointer, segment), lineOf);
            }
        }

        // The other required keys of the file, and its header, are not the business of a layer.
        private static SchemaValidator ValidatorOf(LayeredTable table, bool itemsOnly)
        {
            var schema = JsonNode.Parse(table.SchemaText, documentOptions: SchemaOptions)!.AsObject();
            schema.Remove(Required);
            schema[Properties]![SchemaReference] = new JsonObject();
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

            var name = SchemaTree.TextOf((patch as JsonObject)?[Id]) is { Length: > 0 } id ? id : "0";
            var path = error.Key[$"{table.Name}.{name}.".Length..];
            return path != Id && !GoesThroughAList(patch, path);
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
}
