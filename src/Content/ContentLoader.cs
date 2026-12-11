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
public sealed record LoadedContent(
    ContentSet Content, IReadOnlyList<LayerWithError> WithError, PresentationData Presentation);

/// <summary>Reads, migrates, validates and types the content of a folder and its mods (ADR-0007).</summary>
/// <param name="folder">
/// The content folder of the base game. Every «.jsonc» in it must have a binding, unless it or one of its
/// folders is hidden or starts with a dot.
/// </param>
/// <param name="tables">The tables of content.</param>
/// <param name="validators">The cross checks, other than those the files of parameters bring.</param>
/// <param name="mods">The changes of each mod, already read, in the order they load. They change tables only.</param>
/// <param name="parameters">The files of loose parameters.</param>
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

    private const string DataFiles = "*.jsonc";

    // The default encoding would silently replace what is not UTF-8.
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    // Hidden files and folders are not content. The defaults would also pass over system files,
    // unreadable folders and, outside Windows, «.JSONC».
    private static readonly EnumerationOptions VisibleFiles = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.Hidden,
        IgnoreInaccessible = false,
        MatchCasing = MatchCasing.CaseInsensitive,
    };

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
        // By name, so that nothing depends on the order the bindings are given in.
        var read = Bindings().OrderBy(binding => binding.Name, StringComparer.Ordinal).Select(Read).ToList();
        List<ContentError> errors =
        [
            .. read.SelectMany(file => file.Errors),
            .. ValidationPipeline.Validate([.. read.Select(file => file.Source)], AllValidators()),
            // Whether or not there are mods: it is a fault of the schema.
            .. read.Where(file => file.Binding.Table is not null)
                .SelectMany(file => ListRulesUnderConditions(file.Source)),
            .. Unclaimed(read.Select(file => file.Binding.DataPath)),
        ];
        var typed = Type(read, errors);
        if (errors.Count > 0)
        {
            throw new ContentLoadException(SayingWhichWereMigrated(errors, read));
        }

        // Without mods nothing asks the schemas to take layers.
        return mods is { Count: > 0 }
            ? Apply(mods, read, typed)
            : PresentationData.Deliver(typed, PresentationTables(), [BaseOrigin], []);
    }

    private HashSet<string> PresentationTables() =>
        tables.Where(table => table.IsPresentation).Select(table => table.Table).ToHashSet(StringComparer.Ordinal);

    private List<ICrossValidator> AllValidators() =>
        [.. validators, .. (parameters ?? []).SelectMany(file => file.Validators)];

    private IEnumerable<Binding> Bindings() =>
        tables
            .Select(table => new Binding(
                table.Table,
                table.DataPath,
                table.SchemaPath,
                table.Migrations,
                (data, errors) => table.Build(data, errors, _ => BaseOrigin),
                [],
                table))
            .Concat((parameters ?? []).Select(file => new Binding(
                file.Name,
                file.DataPath,
                file.SchemaPath,
                file.Migrations,
                file.Build,
                [.. file.Validators.SelectMany(validator => validator.Reads)],
                null)));

    // Layers see the tables only: what they leave of the parameters is what the base game says.
    private LoadedContent Apply(
        IReadOnlyList<SourcedLayer> layers, IReadOnlyList<ReadFile> read, Dictionary<string, object> baseTables)
    {
        var layered = read.Where(file => file.Binding.Table is not null).ToList();
        var fixedFiles = read.Where(file => file.Binding.Table is null).ToList();
        var parameterData = fixedFiles.ToDictionary(
            file => file.Binding.Name, file => file.Source.Data!, StringComparer.Ordinal);
        var modded = new ModdedContent(
            [.. layered.Select(file => (file.Binding.Table!, file.Source.SelfContained()))],
            [.. AllValidators().Select(validator => new WithBaseParameters(validator, parameterData))],
            layered.ToDictionary(file => file.Binding.Name, file => baseTables[file.Binding.Name], StringComparer.Ordinal));
        var withError = LayerValidator.ApplyMods(
            [.. read.Select(file => file.Source.SelfContained())], layers, modded.Judge);
        var content = new Dictionary<string, object>(modded.Tables, StringComparer.Ordinal);
        fixedFiles.ForEach(file => content.Add(file.Binding.Name, baseTables[file.Binding.Name]));
        var presentation = PresentationTables();
        var origins = PresentationData.SimulationOrigins(modded.LoadOrder, layers, presentation);
        return PresentationData.Deliver(content, presentation, origins, withError);
    }

    /// <summary>Types the files that are ready, so that what typing finds is reported along with the rest.</summary>
    private static Dictionary<string, object> Type(IReadOnlyList<ReadFile> read, List<ContentError> errors)
    {
        var typed = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var (binding, source, _) in ReadyToType(read, errors))
        {
            if (binding.Build(source.Data!, errors) is { } table)
            {
                typed.Add(binding.Name, table);
            }
        }

        return typed;
    }

    /// <returns>The files without errors, and without them either in whatever their own checks read.</returns>
    private static IEnumerable<ReadFile> ReadyToType(IReadOnlyList<ReadFile> read, IReadOnlyList<ContentError> errors)
    {
        // Taken now: typing adds errors of its own while the files are gone through.
        var faulty = errors.Select(error => error.File).ToHashSet(StringComparer.Ordinal);
        var sound = read
            .Where(file => file.Source.Data is { } data
                && !faulty.Contains(data.File)
                && !faulty.Contains(file.Source.SchemaFile)
                && !(file.Source.Linked?.OtherFiles.Any(faulty.Contains) ?? false))
            .ToList();
        var names = sound.Select(file => file.Binding.Name).ToHashSet(StringComparer.Ordinal);

        // A check is left out if what it reads has errors, and typing may count on what it says.
        return sound.Where(file => file.Binding.CheckReads.All(names.Contains));
    }

    private IEnumerable<ContentError> Unclaimed(IEnumerable<string> claimed)
    {
        // Without its folder, every binding already says that its file is absent.
        if (!Directory.Exists(folder))
        {
            return [];
        }

        var read = claimed.ToHashSet(StringComparer.Ordinal);
        return Directory.EnumerateFiles(folder, DataFiles, VisibleFiles)
            .Select(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(path => !read.Contains(path) && !StartsWithADot(path))
            .Order(StringComparer.Ordinal)
            .Select(path => WholeFileError(path, ErrorMessages.UnclaimedFile));
    }

    /// <returns>True if the file or one of its folders, within the content folder, starts with a dot.</returns>
    private static bool StartsWithADot(string relativePath) => relativePath.Split('/').Any(name => name.StartsWith('.'));

    // Done here, on every error at once: a cross check or typing may build theirs in their own way.
    private static List<ContentError> SayingWhichWereMigrated(
        IEnumerable<ContentError> errors, IEnumerable<ReadFile> read)
    {
        var migrated = read
            .Select(file => file.Source.Data)
            .OfType<ContentFile>()
            .Where(data => data.Document.MigratedFrom is not null)
            .DistinctBy(data => data.File, StringComparer.Ordinal) // two tables may be lists of one file
            .ToDictionary(data => data.File, data => data.Document.MigratedFrom!.Value, StringComparer.Ordinal);
        return [.. errors.Select(error => migrated.TryGetValue(error.File, out var version)
            ? error with { Reason = ErrorMessages.InMigratedFile(error.Reason, version) }
            : error)];
    }

    private ReadFile Read(Binding binding)
    {
        var errors = new List<ContentError>();
        var schema = ReadText(binding.SchemaPath, errors);
        var data = ReadData(binding, errors);

        // Without its schema nothing can judge the data.
        var source = new TableSource(
            binding.Name,
            schema is null ? null : data,
            binding.SchemaPath,
            schema ?? NoSchema,
            HasEntries: binding.Table is not null)
        {
            IsPresentation = binding.Table?.IsPresentation ?? false,
            Linked = schema is null ? null : Link(binding.SchemaPath, schema),
        };
        return new ReadFile(binding, source, errors);
    }

    /// <returns>Null if the schema cannot be read, which the validation says.</returns>
    private LinkedSchema? Link(string path, string schema) =>
        JsoncReader.TryRead(path, schema, out var document, out _)
            ? SchemaLinker.Link(new ContentFile(path, document), ReadOtherSchema)
            : null;

    private ContentFile? ReadOtherSchema(string path, ICollection<ContentError> errors)
    {
        if (!IsFileAsWritten(path) || ReadText(path, errors) is not { } text)
        {
            return null;
        }

        if (JsoncReader.TryRead(path, text, out var document, out var error))
        {
            return new ContentFile(path, document);
        }

        errors.Add(error);
        return null;
    }

    // The file system may take another case, or a trailing dot, for the same name: the content would then
    // load on one system and not on another, and one file would pass for two.
    private bool IsFileAsWritten(string relativePath)
    {
        var path = folder;
        foreach (var name in relativePath.Split('/'))
        {
            if (!Directory.Exists(path)
                || !Directory.EnumerateFileSystemEntries(path)
                    .Any(entry => string.Equals(Path.GetFileName(entry), name, StringComparison.Ordinal)))
            {
                return false;
            }

            path = Path.Combine(path, name);
        }

        return File.Exists(path);
    }

    // In a schema that takes from other files, the lines the check sees are of none of them.
    private static IEnumerable<ContentError> ListRulesUnderConditions(TableSource table)
    {
        var errors = LayerTableSchema.ListRulesUnderConditions(table.SelfContained());
        return table.Linked is { IsBundle: true } linked ? errors.Select(linked.AtSourceByKey) : errors;
    }

    private ContentFile? ReadData(Binding binding, List<ContentError> errors)
    {
        if (ReadText(binding.DataPath, errors) is not { } text)
        {
            return null;
        }

        if (JsoncReader.TryRead(binding.DataPath, text, out var document, out var error)
            && binding.Migrations.TryMigrate(binding.DataPath, document, out var migrated, out error))
        {
            return new ContentFile(binding.DataPath, migrated);
        }

        errors.Add(error);
        return null;
    }

    private string? ReadText(string path, ICollection<ContentError> errors)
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

    /// <summary>One file to load. Its table is null if it holds loose parameters.</summary>
    /// <param name="CheckReads">The names read by the checks the file brings; none for a table.</param>
    private sealed record Binding(
        string Name,
        string DataPath,
        string SchemaPath,
        SchemaMigrations Migrations,
        Func<ContentFile, ICollection<ContentError>, object?> Build,
        IReadOnlyList<string> CheckReads,
        TableBinding? Table);

    private sealed record ReadFile(Binding Binding, TableSource Source, IReadOnlyList<ContentError> Errors);
}
