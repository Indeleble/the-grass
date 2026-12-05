using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>One file of loose parameters: its keys are at the root, without a list of entries.</summary>
public sealed class ParameterBinding
{
    private ParameterBinding(
        string name,
        string dataPath,
        SchemaMigrations migrations,
        Func<ContentFile, ICollection<ContentError>, object> build,
        IReadOnlyList<ICrossValidator> validators)
    {
        Name = name;
        DataPath = dataPath;
        Migrations = migrations;
        Build = build;
        Validators = validators;
    }

    /// <returns>The same binding, which also brings these checks to whoever loads it.</returns>
    public ParameterBinding CheckedBy(params ICrossValidator[] validators) =>
        new(Name, DataPath, Migrations, Build, [.. Validators, .. validators]);

    internal string Name { get; }

    /// <summary>The checks the loader runs along with those it is given.</summary>
    internal IReadOnlyList<ICrossValidator> Validators { get; }

    internal string DataPath { get; }

    internal string SchemaPath => Path.ChangeExtension(DataPath, ".schema.json");

    internal SchemaMigrations Migrations { get; }

    /// <summary>Types a file already valid for its schema; the errors receive what only typing finds.</summary>
    internal Func<ContentFile, ICollection<ContentError>, object> Build { get; }

    /// <param name="name">
    /// The name of the parameters in the content set. They are delivered as a table with a single entry,
    /// whose text id is this name too.
    /// </param>
    /// <param name="dataPath">
    /// The data file, relative to the content folder and with «/»; its schema is next to it, as «.schema.json».
    /// </param>
    /// <param name="migrations">The migrations of its schema.</param>
    /// <param name="build">
    /// Types the whole file: the entry it receives is its root. If it adds errors, what it returns is discarded.
    /// </param>
    public static ParameterBinding Of<T>(
        string name, string dataPath, SchemaMigrations migrations, Func<SourceEntry, ICollection<ContentError>, T> build)
        where T : IContentRecord =>
        new(name, dataPath, migrations, (data, errors) =>
        {
            var quantities = new QuantityConverter(data.File, data.Document);
            var root = new SourceEntry(name, data.Document.Root!.AsObject(), string.Empty, quantities);
            return new ContentTable<T>([new ContentEntry<T>(name, build(root, errors), ContentLoader.BaseOrigin)]);
        }, []);
}

/// <summary>
/// A cross check as layers see it. Mods do not change parameter files, so those it reads are always the
/// ones of the base game and only its tables are asked of the composed content.
/// </summary>
internal sealed class WithBaseParameters(ICrossValidator inner, IReadOnlyDictionary<string, ContentFile> parameters)
    : ICrossValidator
{
    public string Id => inner.Id;

    public IReadOnlyList<string> Reads => [.. inner.Reads.Where(name => !parameters.ContainsKey(name))];

    public IReadOnlyList<string> RunsAfter => inner.RunsAfter;

    public IEnumerable<ContentError> Validate(IReadOnlyDictionary<string, ContentFile> tables) =>
        inner.Validate(inner.Reads.ToImmutableSortedDictionary(
            name => name,
            name => parameters.TryGetValue(name, out var file) ? file : tables[name],
            StringComparer.Ordinal));
}
