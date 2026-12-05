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
public sealed record LayeredTable(
    string Name, string SchemaText, Func<IReadOnlyList<ContentEntry<JsonObject>>, object> Build);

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

    private sealed record Attempt(IReadOnlyList<ContentError> Errors, Action Accept);

    /// <summary>What the accepted layers have made of one table.</summary>
    private sealed class TableState(LayeredTable table)
    {
        private readonly List<ContentLayer> _accepted = [];

        public LayeredTable Table { get; } = table;

        public LayerTableSchema Schema { get; } = new(table);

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

            return new Attempt(errors, () =>
            {
                _accepted.Add(added);
                Entries = entries;
            });
        }
    }
}
