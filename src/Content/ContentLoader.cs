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

/// <summary>Reads, migrates, validates and types the content of a folder (ADR-0007).</summary>
public sealed class ContentLoader(
    string folder,
    IReadOnlyList<TableBinding> tables,
    IReadOnlyList<ICrossValidator> validators,
    IReadOnlyList<SourcedLayer>? mods = null) : IContentSource
{
    public LoadedContent LoadWithMods() => throw new NotImplementedException($"{mods?.Count}");

    /// <summary>The origin of the base game: a technical id, part of the content hash.</summary>
    public const string BaseOrigin = "base";

    // Stands for an absent schema, so that its table still exists for the others.
    private const string NoSchema = "{}";

    // The default encoding would silently replace what is not UTF-8.
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <exception cref="ContentLoadException">Any file has errors: there is no content then.</exception>
    /// <exception cref="InvalidOperationException">The validators cannot be ordered.</exception>
    public ContentSet Load()
    {
        // By name, so that nothing depends on the order the tables are given in.
        var read = tables.OrderBy(table => table.Table, StringComparer.Ordinal).Select(Read).ToList();
        List<ContentError> errors =
        [
            .. read.SelectMany(table => table.Errors),
            .. ValidationPipeline.Validate([.. read.Select(table => table.Source)], validators),
        ];
        var typed = Type(read, errors);
        return errors.Count == 0
            ? ContentSet.Create(typed, [BaseOrigin])
            : throw new ContentLoadException(errors);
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
                && binding.Build(data, errors) is { } table)
            {
                typed.Add(binding.Table, table);
            }
        }

        return typed;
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
