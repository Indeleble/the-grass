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
        var sources = tables.Select(
            table => new TableSource(table.Name, null, table.SchemaFile ?? table.Name, table.SchemaText));
        if (!TryPrepare(sources, out var states, out var schemaErrors))
        {
            // The schemas are part of the base game.
            withError = [new LayerWithError(layers[0].Origin, schemaErrors)];
            return false;
        }

        var loadOrder = new List<string>();
        var rejected = new List<LayerWithError>();
        withError = rejected;
        var target = new LayerTarget(states, new HashSet<string>(StringComparer.Ordinal));
        for (var index = 0; index < layers.Count; index++)
        {
            var isBaseGame = index == 0;
            var errors = Apply(layers[index], target, isBaseGame, static (_, _) => []);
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
            tables.Zip(states).ToDictionary(pair => pair.First.Name, pair => pair.First.Build(pair.Second.Entries)),
            loadOrder);
        return true;
    }

    /// <summary>Applies mods in load order on a base game that is already valid.</summary>
    /// <param name="baseGame">
    /// Each table and file of parameters with the data and schema of the base game. Layers change the tables only.
    /// </param>
    /// <param name="mods">The layers of the mods.</param>
    /// <param name="judge">Has the last word on each mod that fits its tables.</param>
    /// <returns>The mods left out.</returns>
    /// <exception cref="ContentLoadException">A schema of the base game cannot take layers.</exception>
    internal static IReadOnlyList<LayerWithError> ApplyMods(
        IReadOnlyList<TableSource> baseGame, IReadOnlyList<SourcedLayer> mods, ContentJudge judge)
    {
        var tables = baseGame.Where(source => source.HasEntries).ToList();
        var parameterFiles = baseGame.Where(source => !source.HasEntries)
            .Select(source => source.Table)
            .ToHashSet(StringComparer.Ordinal);
        if (!TryPrepare(tables, out var states, out var schemaErrors))
        {
            throw new ContentLoadException(schemaErrors);
        }

        foreach (var (table, state) in tables.Zip(states))
        {
            state.Seed(table.Data!);
        }

        var rejected = new List<LayerWithError>();
        var target = new LayerTarget(states, parameterFiles);
        foreach (var mod in mods)
        {
            var errors = Apply(mod, target, isBaseGame: false, judge);
            if (errors.Count > 0)
            {
                rejected.Add(new LayerWithError(mod.Origin, errors));
            }
        }

        return rejected;
    }

    private static bool TryPrepare(
        IEnumerable<TableSource> tables, out List<TableState> states, out List<ContentError> errors)
    {
        states = [];
        errors = [];
        foreach (var table in tables)
        {
            if (LayerTableSchema.TryCreate(table, out var schema, out var found))
            {
                states.Add(new TableState(table.Table, schema));
            }

            errors.AddRange(found);
        }

        return errors.Count == 0;
    }

    // A layer goes in whole or not at all: no table changes unless every one of them accepts it.
    private static IReadOnlyList<ContentError> Apply(
        SourcedLayer layer, LayerTarget target, bool isBaseGame, ContentJudge judge)
    {
        var states = target.Tables;
        var findings = layer.Changes.SelectMany(change => EntryFindings(change, target)).ToList();
        if (findings.Count > 0 && !CanBeSecondGuessed(layer, findings))
        {
            return [.. findings.Select(finding => finding.Error)];
        }

        // The base game answers for every table, even for one it says nothing about.
        var attempts = states
            .Where(state => isBaseGame || layer.Changes.Any(change => change.Table == state.Name))
            .Select(state => state.Try(layer))
            .ToList();
        var errors = Verdict(findings, attempts);
        if (errors.Count == 0)
        {
            errors = judge(layer.Origin, WouldHold(states, attempts));
        }

        if (errors.Count == 0)
        {
            attempts.ForEach(attempt => attempt.Accept());
        }

        return errors;
    }

    /// <returns>The entries every table would hold if the attempts were accepted.</returns>
    private static Dictionary<string, IReadOnlyList<ContentEntry<JsonObject>>> WouldHold(
        List<TableState> states, List<Attempt> attempts) =>
        states.ToDictionary(
            state => state.Name,
            state => attempts.Find(attempt => attempt.Table == state.Name)?.Entries ?? state.Entries,
            StringComparer.Ordinal);

    // An entry that is no object cannot be composed.
    private static bool CanBeSecondGuessed(SourcedLayer layer, List<Finding> findings) =>
        findings.Any(finding => finding.FromPartialChange)
        && layer.Changes.All(change => change.WrittenEntry() is JsonObject);

    // A partial change read on its own may seem to break a rule of the whole entry, such as "oneOf" or
    // "minItems". What the composed result does not break is dropped; the rest keeps its line.
    private static IReadOnlyList<ContentError> Verdict(List<Finding> findings, List<Attempt> attempts)
    {
        var standing = findings
            .Where(finding => !finding.FromPartialChange || !attempts.Any(attempt => attempt.Disproves(finding)))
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

    private static IEnumerable<Finding> EntryFindings(SourcedChange change, LayerTarget target)
    {
        var state = target.Tables.Find(state => state.Name == change.Table);

        // 'patch', 'add_to' and 'remove_from' say only what changes: on its own, each is read as a patch.
        var isPartial = change.Operation is LayerOperation.Patch or LayerOperation.AddTo or LayerOperation.RemoveFrom;
        IEnumerable<ContentError> errors = state is null
            ? [new ContentError(
                change.Source.File,
                change.Source.Document.LineOf(change.EntryPointer),
                FileReport.RootKey,
                ErrorMessages.NoSuchTable(change.Table, target.ParameterFiles))]
            : state.Schema.ValidateEntry(isPartial ? change with { Operation = LayerOperation.Patch } : change);
        return errors.Select(error => new Finding(change.Table, isPartial, error));
    }

    /// <summary>What layers apply on, and the names they could mistake for one of its tables.</summary>
    private sealed record LayerTarget(List<TableState> Tables, IReadOnlySet<string> ParameterFiles);

    /// <summary>What one change, read on its own, seems to do wrong.</summary>
    private sealed record Finding(string Table, bool FromPartialChange, ContentError Error);

    private sealed record Attempt(
        string Table,
        bool Composed,
        IReadOnlyList<ContentEntry<JsonObject>> Entries,
        IReadOnlyList<ContentError> Errors,
        Action Accept)
    {
        public bool Disproves(Finding finding) =>
            Composed && Table == finding.Table && !Errors.Any(error => error.Key == finding.Error.Key);
    }

    /// <summary>What the accepted layers have made of one table.</summary>
    private sealed class TableState(string name, LayerTableSchema schema)
    {
        private readonly List<ContentLayer> _accepted = [];

        public string Name { get; } = name;

        public LayerTableSchema Schema { get; } = schema;

        public IReadOnlyList<ContentEntry<JsonObject>> Entries { get; private set; } = [];

        /// <summary>Starts from the data of a base game that has been validated as files.</summary>
        public void Seed(ContentFile baseGame)
        {
            var layer = new ContentLayer(
                ContentLoader.BaseOrigin,
                [.. baseGame.Document.Root![Name]!.AsArray()
                    .Select(entry => new ContentChange(LayerOperation.Add, entry!.AsObject()))]);

            // Validation has already made sure that its ids compose.
            LayerComposer.TryCompose([layer], out var entries, out _);
            Accept(layer, entries);
        }

        public Attempt Try(SourcedLayer layer)
        {
            var added = new ContentLayer(
                layer.Origin,
                [.. layer.Changes
                    .Where(change => change.Table == Name)
                    .Select(change => new ContentChange(change.Operation, change.WrittenEntry()!.AsObject()))]);
            var composed = LayerComposer.TryCompose([.. _accepted, added], out var entries, out var errors);
            if (composed)
            {
                errors = Schema.ValidateComposed(layer.Origin, entries);
            }

            return new Attempt(Name, composed, entries, errors, () => Accept(added, entries));
        }

        private void Accept(ContentLayer layer, IReadOnlyList<ContentEntry<JsonObject>> entries)
        {
            _accepted.Add(layer);
            Entries = entries;
        }
    }
}
