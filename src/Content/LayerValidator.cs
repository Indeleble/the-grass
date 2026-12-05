using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One kind of content that layers can change.</summary>
/// <param name="Name">The name of the table and of the list that holds its entries in the schema.</param>
/// <param name="SchemaText">The JSON Schema of the files of the table.</param>
/// <param name="Build">Turns the composed entries, already valid, into the typed table of the content set.</param>
/// <param name="SchemaFile">The name of the schema file, for its errors; the table names them if absent.</param>
public sealed record LayeredTable(
    string Name,
    string SchemaText,
    Func<IReadOnlyList<ContentEntry<JsonObject>>, object> Build,
    string? SchemaFile = null);

/// <summary>One change of a layer and where its entry was written.</summary>
public sealed record SourcedChange(string Table, LayerOperation Operation, ContentFile Source, string EntryPointer)
{
    internal JsonNode? WrittenEntry() => new FileReport(Source.File, Source.Document).NodeAt(EntryPointer);
}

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

        content = null;
        if (!TryPrepare(tables, out var states, out var schemaErrors))
        {
            // The schemas are part of the base game.
            withError = [new LayerWithError(layers[0].Origin, schemaErrors)];
            return false;
        }

        var loadOrder = new List<string>();
        var rejected = new List<LayerWithError>();
        withError = rejected;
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

    private static bool TryPrepare(
        IReadOnlyList<LayeredTable> tables, out List<TableState> states, out List<ContentError> errors)
    {
        states = [];
        errors = [];
        foreach (var table in tables)
        {
            if (LayerTableSchema.TryCreate(table, out var schema, out var found))
            {
                states.Add(new TableState(table, schema));
            }

            errors.AddRange(found);
        }

        return errors.Count == 0;
    }

    // A layer goes in whole or not at all: no table changes unless every one of them accepts it.
    private static IReadOnlyList<ContentError> Apply(SourcedLayer layer, List<TableState> states, bool isBaseGame)
    {
        var findings = layer.Changes.SelectMany(change => EntryFindings(change, states)).ToList();
        if (findings.Count > 0 && !CanBeSecondGuessed(layer, findings))
        {
            return [.. findings.Select(finding => finding.Error)];
        }

        // The base game answers for every table, even for one it says nothing about.
        var attempts = states
            .Where(state => isBaseGame || layer.Changes.Any(change => change.Table == state.Table.Name))
            .Select(state => state.Try(layer))
            .ToList();
        var errors = Verdict(findings, attempts);
        if (errors.Count == 0)
        {
            attempts.ForEach(attempt => attempt.Accept());
        }

        return errors;
    }

    // An entry that is no object cannot be composed.
    private static bool CanBeSecondGuessed(SourcedLayer layer, List<Finding> findings) =>
        findings.Any(finding => finding.FromPatch) && layer.Changes.All(change => change.WrittenEntry() is JsonObject);

    // A patch read on its own may seem to break a rule of the whole entry, such as "oneOf" or
    // "minProperties". What the composed result does not break is dropped; the rest keeps its line.
    private static IReadOnlyList<ContentError> Verdict(List<Finding> findings, List<Attempt> attempts)
    {
        var standing = findings
            .Where(finding => !finding.FromPatch || !attempts.Any(attempt => attempt.Disproves(finding)))
            .Select(finding => finding.Error)
            .ToList();
        if (standing.Count == 0)
        {
            return [.. attempts.SelectMany(attempt => attempt.Errors)];
        }

        // Why a table could not be composed is told too. A change without id is already among the findings.
        var uncomposed = attempts
            .Where(attempt => !attempt.Composed)
            .SelectMany(attempt => attempt.Errors)
            .Where(error => error.Key != FileReport.RootKey);
        return [.. standing, .. uncomposed];
    }

    private static IEnumerable<Finding> EntryFindings(SourcedChange change, List<TableState> states)
    {
        var state = states.Find(state => state.Table.Name == change.Table);
        IEnumerable<ContentError> errors = state is null
            ? [new ContentError(
                change.Source.File,
                change.Source.Document.LineOf(change.EntryPointer),
                FileReport.RootKey,
                ErrorMessages.UnknownTable(change.Table))]
            : state.Schema.ValidateEntry(change);
        return errors.Select(error => new Finding(change.Table, change.Operation == LayerOperation.Patch, error));
    }

    /// <summary>What one change, read on its own, seems to do wrong.</summary>
    private sealed record Finding(string Table, bool FromPatch, ContentError Error);

    private sealed record Attempt(string Table, bool Composed, IReadOnlyList<ContentError> Errors, Action Accept)
    {
        public bool Disproves(Finding finding) =>
            Composed && Table == finding.Table && !Errors.Any(error => error.Key == finding.Error.Key);
    }

    /// <summary>What the accepted layers have made of one table.</summary>
    private sealed class TableState(LayeredTable table, LayerTableSchema schema)
    {
        private readonly List<ContentLayer> _accepted = [];

        public LayeredTable Table { get; } = table;

        public LayerTableSchema Schema { get; } = schema;

        public IReadOnlyList<ContentEntry<JsonObject>> Entries { get; private set; } = [];

        public Attempt Try(SourcedLayer layer)
        {
            var added = new ContentLayer(
                layer.Origin,
                [.. layer.Changes
                    .Where(change => change.Table == Table.Name)
                    .Select(change => new ContentChange(change.Operation, change.WrittenEntry()!.AsObject()))]);
            var composed = LayerComposer.TryCompose([.. _accepted, added], out var entries, out var errors);
            if (composed)
            {
                errors = Schema.ValidateComposed(layer.Origin, entries);
            }

            return new Attempt(Table.Name, composed, errors, () =>
            {
                _accepted.Add(added);
                Entries = entries;
            });
        }
    }
}
