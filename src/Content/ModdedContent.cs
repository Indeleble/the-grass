using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>Judges the whole content once a layer fits every table it changes (ADR-0007, Decision 6).</summary>
/// <returns>The errors that leave the layer out; none if it is accepted.</returns>
internal delegate IReadOnlyList<ContentError> ContentJudge(
    string origin, IReadOnlyDictionary<string, IReadOnlyList<ContentEntry<JsonObject>>> entries);

/// <summary>The content of the base game and what the accepted mods have made of it.</summary>
/// <param name="tables">Each table with the data and schema of the base game, already valid.</param>
/// <param name="validators">The cross checks.</param>
/// <param name="baseTables">The typed tables of the base game alone.</param>
internal sealed class ModdedContent(
    IReadOnlyList<(TableBinding Binding, TableSource Base)> tables,
    IReadOnlyList<ICrossValidator> validators,
    IReadOnlyDictionary<string, object> baseTables)
{
    private readonly List<string> _loadOrder = [ContentLoader.BaseOrigin];

    public IReadOnlyList<string> LoadOrder => _loadOrder;

    public IReadOnlyDictionary<string, object> Tables { get; private set; } = baseTables;

    /// <summary>Validates and types the composed content, and keeps it if nothing is wrong with it.</summary>
    /// <returns>The errors, which name the origin and have no line (ADR-0007, question 1).</returns>
    public IReadOnlyList<ContentError> Judge(
        string origin, IReadOnlyDictionary<string, IReadOnlyList<ContentEntry<JsonObject>>> entries)
    {
        var errors = new List<ContentError>();
        var composed = tables
            .Select(table => AsFile(table.Base, origin, entries[table.Base.Table], errors))
            .ToList();
        if (errors.Count == 0)
        {
            errors.AddRange(ValidationPipeline.Validate(composed, validators));
        }

        if (errors.Count == 0)
        {
            var typed = Type(composed, entries, errors);
            if (errors.Count == 0)
            {
                Tables = typed;
                _loadOrder.Add(origin);
            }
        }

        return [.. errors.Select(error => error with { Line = null })];
    }

    // Validation and typing read files: the composed entries are written as one named after the layer.
    private static TableSource AsFile(
        TableSource baseGame, string origin, IReadOnlyList<ContentEntry<JsonObject>> entries, List<ContentError> errors)
    {
        var root = baseGame.Data!.Document.Root!.DeepClone();
        root[baseGame.Table] = new JsonArray([.. entries.Select(entry => entry.Value.DeepClone())]);
        if (JsoncReader.TryRead(origin, root.ToJsonString(), out var document, out var error))
        {
            return baseGame with { Data = new ContentFile(origin, document) };
        }

        errors.Add(NamingTheEntry(error, baseGame.Table, entries));
        return baseGame;
    }

    // The reader stops before there is a tree to name the entry from: its key only has the position.
    private static ContentError NamingTheEntry(
        ContentError error, string table, IReadOnlyList<ContentEntry<JsonObject>> entries)
    {
        var list = $"{table}.";
        if (!error.Key.StartsWith(list, StringComparison.Ordinal))
        {
            return error;
        }

        var names = error.Key[list.Length..].Split('.');
        if (!int.TryParse(names[0], NumberStyles.None, CultureInfo.InvariantCulture, out var position))
        {
            return error;
        }

        names[0] = entries[position].TextId;
        return error with { Key = list + string.Join('.', names) };
    }

    private Dictionary<string, object> Type(
        IReadOnlyList<TableSource> composed,
        IReadOnlyDictionary<string, IReadOnlyList<ContentEntry<JsonObject>>> entries,
        List<ContentError> errors)
    {
        var typed = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var ((binding, _), source) in tables.Zip(composed))
        {
            var origins = entries[source.Table].ToDictionary(entry => entry.TextId, entry => entry.Origin, StringComparer.Ordinal);
            if (binding.Build(source.Data!, errors, id => origins[id]) is { } table)
            {
                typed.Add(source.Table, table);
            }
        }

        return typed;
    }
}
