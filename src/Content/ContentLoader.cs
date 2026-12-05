using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheGrass.Simulation.Content;

namespace TheGrass.Content;

/// <summary>The content cannot be loaded: every error that was found.</summary>
public sealed class ContentLoadException(IReadOnlyList<ContentError> errors) : Exception(string.Join('\n', errors))
{
    public IReadOnlyList<ContentError> Errors { get; } = errors;
}

/// <summary>The content of a load and the mods that were left out of it.</summary>
public sealed record LoadedContent(ContentSet Content, IReadOnlyList<LayerWithError> WithError);

/// <summary>Reads, migrates, validates and types the content of a folder and its mods (ADR-0007).</summary>
/// <param name="folder">The content folder of the base game.</param>
/// <param name="tables">The tables of content.</param>
/// <param name="validators">The cross checks.</param>
/// <param name="mods">The changes of each mod, already read, in the order they load.</param>
public sealed class ContentLoader(
    string folder,
    IReadOnlyList<TableBinding> tables,
    IReadOnlyList<ICrossValidator> validators,
    IReadOnlyList<SourcedLayer>? mods = null,
    IReadOnlyList<ParameterBinding>? parameters = null) : IContentSource
{
    /// <summary>The origin of the base game: a technical id, part of the content hash.</summary>
    public const string BaseOrigin = "base";

    // Stands for an absent schema, so that its table still exists for the others.
    private const string NoSchema = "{}";

    // The default encoding would silently replace what is not UTF-8.
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>The content alone: <see cref="LoadWithMods"/> also tells which mods were left out.</summary>
    /// <exception cref="ContentLoadException">As in <see cref="LoadWithMods"/>.</exception>
    /// <exception cref="InvalidOperationException">The validators cannot be ordered.</exception>
    public ContentSet Load() => LoadWithMods().Content;

    /// <summary>Loads the base game and applies on it the mods that have no errors.</summary>
    /// <exception cref="ContentLoadException">
    /// The base game has errors, or there are mods and one of its schemas cannot take layers.
    /// </exception>
    /// <exception cref="InvalidOperationException">The validators cannot be ordered.</exception>
    public LoadedContent LoadWithMods()
    {
        if (parameters is { Count: > 0 })
        {
            throw new NotImplementedException();
        }

        // By name, so that nothing depends on the order the tables are given in.
        var read = tables.OrderBy(table => table.Table, StringComparer.Ordinal).Select(Read).ToList();
        List<ContentError> errors =
        [
            .. read.SelectMany(table => table.Errors),
            .. ValidationPipeline.Validate([.. read.Select(table => table.Source)], validators),
        ];
        var typed = Type(read, errors);
        if (errors.Count > 0)
        {
            throw new ContentLoadException(SayingWhichWereMigrated(errors, read));
        }

        // Without mods nothing asks the schemas to take layers.
        return mods is { Count: > 0 }
            ? Apply(mods, read, typed)
            : new LoadedContent(ContentSet.Create(typed, [BaseOrigin]), []);
    }

    private LoadedContent Apply(
        IReadOnlyList<SourcedLayer> layers, IReadOnlyList<ReadTable> read, Dictionary<string, object> baseTables)
    {
        var modded = new ModdedContent(
            [.. read.Select(table => (table.Binding, table.Source))], validators, baseTables);
        var withError = LayerValidator.ApplyMods([.. read.Select(table => table.Source)], layers, modded.Judge);
        return new LoadedContent(ContentSet.Create(modded.Tables, modded.LoadOrder), withError);
    }

    /// <summary>Types the tables without errors, so that what typing finds is reported along with the rest.</summary>
    private static Dictionary<string, object> Type(IEnumerable<ReadTable> read, List<ContentError> errors)
    {
        var faulty = errors.Select(error => error.File).ToHashSet(StringComparer.Ordinal);
        var typed = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (binding, source, _) in read)
        {
            if (source.Data is { } data
                && !faulty.Contains(data.File)
                && !faulty.Contains(source.SchemaFile)
                && binding.Build(data, errors, _ => BaseOrigin) is { } table)
            {
                typed.Add(binding.Table, table);
            }
        }

        return typed;
    }

    // Done here, on every error at once: a cross check or typing may build theirs in their own way.
    private static List<ContentError> SayingWhichWereMigrated(
        IEnumerable<ContentError> errors, IEnumerable<ReadTable> read)
    {
        var migrated = read
            .Select(table => table.Source.Data)
            .OfType<ContentFile>()
            .Where(data => data.Document.MigratedFrom is not null)
            .DistinctBy(data => data.File, StringComparer.Ordinal) // two tables may be lists of one file
            .ToDictionary(data => data.File, data => data.Document.MigratedFrom!.Value, StringComparer.Ordinal);
        return [.. errors.Select(error => migrated.TryGetValue(error.File, out var version)
            ? error with { Reason = ErrorMessages.InMigratedFile(error.Reason, version) }
            : error)];
    }

    private ReadTable Read(TableBinding table)
    {
        var errors = new List<ContentError>();
        var schema = ReadText(table.SchemaPath, errors);
        var data = ReadData(table, errors);

        // Without its schema nothing can judge the data.
        var source = new TableSource(
            table.Table, schema is null ? null : data, table.SchemaPath, schema ?? NoSchema);
        return new ReadTable(table, source, errors);
    }

    private ContentFile? ReadData(TableBinding table, List<ContentError> errors)
    {
        if (ReadText(table.DataPath, errors) is not { } text)
        {
            return null;
        }

        if (JsoncReader.TryRead(table.DataPath, text, out var document, out var error)
            && table.Migrations.TryMigrate(table.DataPath, document, out var migrated, out error))
        {
            return new ContentFile(table.DataPath, migrated);
        }

        errors.Add(error);
        return null;
    }

    private string? ReadText(string path, List<ContentError> errors)
    {
        var fullPath = Path.Combine(folder, path);
        if (!File.Exists(fullPath))
        {
            errors.Add(WholeFileError(path, ErrorMessages.FileAbsent));
            return null;
        }

        ReadOnlySpan<byte> bytes = File.ReadAllBytes(fullPath);

        // Some editors write a byte order mark: it is not part of the text.
        if (bytes.StartsWith(Encoding.UTF8.Preamble))
        {
            bytes = bytes[Encoding.UTF8.Preamble.Length..];
        }

        try
        {
            return StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            errors.Add(WholeFileError(path, ErrorMessages.NotUtf8));
            return null;
        }
    }

    private static ContentError WholeFileError(string path, string reason) => new(path, null, FileReport.RootKey, reason);

    private sealed record ReadTable(TableBinding Binding, TableSource Source, IReadOnlyList<ContentError> Errors);
}
