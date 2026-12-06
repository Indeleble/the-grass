using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>Gives another schema file of the content folder.</summary>
/// <param name="path">Its path relative to the content folder, with «/».</param>
/// <param name="errors">Receives why a file that is there cannot be read.</param>
/// <returns>Null if there is no such file or it cannot be read.</returns>
internal delegate ContentFile? SchemaFiles(string path, ICollection<ContentError> errors);

/// <summary>A schema together with what its "$ref" take from other files.</summary>
internal sealed class LinkedSchema
{
    private readonly IReadOnlyList<string> _importNames;

    private LinkedSchema(
        ContentFile file,
        bool isBundle,
        IReadOnlyList<ContentError> errors,
        IReadOnlyList<string> otherFiles,
        IReadOnlyList<(string File, int Line)> elsewhere,
        IReadOnlyList<string> importNames)
    {
        File = file;
        IsBundle = isBundle;
        Errors = errors;
        OtherFiles = otherFiles;
        Elsewhere = elsewhere;
        _importNames = importNames;
    }

    /// <summary>
    /// The schema to read: a bundle that needs no other file or, if it takes nothing from any or its
    /// references cannot be followed, the file as written. A line of a bundle that is not positive stands
    /// for a place in another file: <see cref="AtSource"/> gives it.
    /// </summary>
    public ContentFile File { get; }

    public bool IsBundle { get; }

    /// <summary>Why the references between files cannot be followed; empty if they can.</summary>
    public IReadOnlyList<ContentError> Errors { get; }

    /// <summary>The other files that were reached.</summary>
    public IReadOnlyList<string> OtherFiles { get; }

    private IReadOnlyList<(string File, int Line)> Elsewhere { get; }

    public static LinkedSchema AsWritten(ContentFile file) => new(file, false, [], [], [], []);

    public static LinkedSchema Failed(
        ContentFile file, IReadOnlyList<ContentError> errors, IReadOnlyList<string> otherFiles) =>
        new(file, false, errors, otherFiles, [], []);

    public static LinkedSchema Bundle(
        ContentFile bundle,
        IReadOnlyList<string> otherFiles,
        IReadOnlyList<(string File, int Line)> elsewhere,
        IReadOnlyList<string> importNames) =>
        new(bundle, true, [], otherFiles, elsewhere, importNames);

    /// <returns>The text the validation library compiles.</returns>
    public string TextOr(string written) => IsBundle ? File.Document.Root!.ToJsonString() : written;

    /// <returns>True if the line is that of a place taken from another file.</returns>
    public bool IsElsewhere(int line) => IsBundle && line <= 0;

    /// <returns>The path of a field as its own file writes it; empty at the root of that file.</returns>
    public string PathInItsFile(string path) => Locate(path).Path;

    /// <returns>
    /// An error of a check that read the bundle as text, so that its line is of no file: with the file and
    /// key where it is written.
    /// </returns>
    public ContentError AtSourceByKey(ContentError error)
    {
        var (file, path) = Locate(error.Key);
        return error with { File = file ?? error.File, Line = null, Key = KeyOf(path) };
    }

    private static string KeyOf(string path) => path.Length == 0 ? FileReport.RootKey : path;

    /// <returns>The other file a path of the bundle goes into, null if none, and the path inside it.</returns>
    private (string? File, string Path) Locate(string path)
    {
        for (var index = 0; index < _importNames.Count; index++)
        {
            var import = $"$defs.{_importNames[index]}";
            if (path == import)
            {
                return (OtherFiles[index], string.Empty);
            }

            if (path.StartsWith(import + ".", StringComparison.Ordinal))
            {
                return (OtherFiles[index], path[(import.Length + 1)..]);
            }
        }

        return (null, path);
    }

    /// <returns>An error found in <see cref="File"/>, with the file, line and key where it is written.</returns>
    public ContentError AtSource(ContentError error)
    {
        if (error.Line is not { } line || !IsElsewhere(line))
        {
            return error;
        }

        var (file, written) = Elsewhere[-line];
        return error with { File = file, Line = written, Key = KeyOf(PathInItsFile(error.Key)) };
    }
}

/// <summary>
/// Follows the "$ref" that name another schema file, as a path relative to the file that writes it, with or
/// without a JSON pointer: «../comun/medidas.schema.json#/$defs/paso». Nothing outside the content folder
/// can be named, and files may not refer to each other in a circle.
/// </summary>
internal sealed class SchemaLinker
{
    private const string Reference = "$ref";
    private const string Definitions = "$defs";
    private const string SchemaExtension = ".schema.json";
    private const string ImportPrefix = "x_importado_";

    // They name the file as a schema of its own, which it no longer is inside a bundle.
    private static readonly string[] FileKeywords = ["$id", "$schema", "$vocabulary", "$anchor", "$dynamicAnchor"];

    private readonly SchemaFiles _files;
    private readonly List<ContentError> _errors = [];
    private readonly List<FollowedReference> _followed = [];

    // By path. A file that is still open is one of those that led to the one being read.
    private readonly Dictionary<string, Source> _sources = new(StringComparer.Ordinal);
    private readonly HashSet<string> _unreadable = new(StringComparer.Ordinal);

    private SchemaLinker(SchemaFiles files) => _files = files;

    /// <summary>For a schema that is given alone.</summary>
    public static SchemaFiles NoOtherFiles { get; } = (_, _) => null;

    public static SchemaFiles Among(IReadOnlyList<ContentFile> schemas) =>
        (path, _) => schemas.FirstOrDefault(schema => schema.File == path);

    public static LinkedSchema Link(ContentFile schema, SchemaFiles files) =>
        NamesFiles(schema) ? new SchemaLinker(files).LinkFrom(schema) : LinkedSchema.AsWritten(schema);

    private static bool NamesFiles(ContentFile schema) =>
        SchemaValidator.EverySubschema(new SchemaTree(schema))
            .Any(found => SchemaTree.TextOf(found.Schema.Node[Reference]) is { } reference && !IsLocal(reference));

    private static bool IsLocal(string reference) => reference.StartsWith('#');

    private LinkedSchema LinkFrom(ContentFile root)
    {
        Read(root);

        // Sorted, so that nothing depends on the order the files are reached in.
        var others = _sources.Keys.Where(path => path != root.File).Order(StringComparer.Ordinal).ToList();
        if (_errors.Count == 0)
        {
            return Bundle(root, others);
        }

        var errors = _errors.Distinct()
            .OrderBy(error => error.File, StringComparer.Ordinal)
            .ThenBy(error => error.Line)
            .ThenBy(error => error.Key, StringComparer.Ordinal)
            .ToList();
        return LinkedSchema.Failed(root, errors, [.. others.Concat(_unreadable).Order(StringComparer.Ordinal)]);
    }

    private void Read(ContentFile file)
    {
        var tree = new SchemaTree(file);
        var found = SchemaValidator.EverySubschema(tree).ToList();
        var source = new Source(file, found.Select(each => each.Schema.Pointer).ToHashSet(StringComparer.Ordinal));
        _sources.Add(file.File, source);
        AddOwnFaults(tree, found);
        foreach (var (schema, key) in found)
        {
            if (SchemaTree.TextOf(schema.Node[Reference]) is { } reference && !TryFollow(tree, schema, reference))
            {
                _errors.Add(tree.Error(schema.Pointer, key, ErrorMessages.BrokenReference(reference)));
            }
        }

        source.IsOpen = false;
    }

    // Found here, where the lines are still those of the file.
    private void AddOwnFaults(SchemaTree tree, IEnumerable<(Subschema Schema, string Key)> found)
    {
        var alone = new SchemaValidator(tree.File.Document.Root?.ToJsonString() ?? "null", tree.FileName);
        if (alone.UnusableSchema is { } unusable)
        {
            _errors.Add(unusable);
            return;
        }

        _errors.AddRange(tree.InvalidPatterns());
        _errors.AddRange(
            from each in found
            let pattern = SchemaTree.TextOf(each.Schema.Node["pattern"])
            where pattern is not null && !SchemaTree.IsPattern(pattern)
            select tree.Error(each.Schema.Pointer, each.Key, ErrorMessages.InvalidExpression(pattern)));
    }

    /// <returns>False if the reference leads nowhere and nothing else says why.</returns>
    private bool TryFollow(SchemaTree tree, Subschema schema, string reference)
    {
        if (SchemaValidator.ReferenceFromAnotherBase(schema.Node) is not null)
        {
            return false;
        }

        if (IsLocal(reference))
        {
            _followed.Add(new FollowedReference(tree.FileName, schema.Pointer, tree.FileName, reference[1..]));
            return tree.BrokenReference(schema) is null;
        }

        if (Resolve(tree.FileName, reference) is not var (path, pointer))
        {
            return false;
        }

        if (path != tree.FileName)
        {
            if (!_sources.ContainsKey(path) && !TryReadOther(path))
            {
                return _unreadable.Contains(path);
            }

            if (_sources[path].IsOpen)
            {
                return false;
            }
        }

        _followed.Add(new FollowedReference(tree.FileName, schema.Pointer, path, pointer));
        return _sources[path].Holds(pointer);
    }

    private bool TryReadOther(string path)
    {
        if (_unreadable.Contains(path))
        {
            return false;
        }

        var errorsBefore = _errors.Count;
        if (_files(path, _errors) is { } file)
        {
            Read(file);
            return true;
        }

        if (_errors.Count > errorsBefore)
        {
            _unreadable.Add(path);
        }

        return false;
    }

    /// <returns>
    /// The file a reference names, relative to the content folder, and the pointer inside it; null if it
    /// does not name a schema file of the folder.
    /// </returns>
    private static (string Path, string Pointer)? Resolve(string from, string reference)
    {
        var hash = reference.IndexOf('#', StringComparison.Ordinal);
        var path = hash < 0 ? reference : reference[..hash];
        var pointer = hash < 0 ? string.Empty : reference[(hash + 1)..];
        var isPointer = pointer.Length == 0 || pointer[0] == '/';
        return isPointer && IsRelativeSchemaPath(path) && Combine(from, path) is { } target
            ? (target, pointer)
            : null;
    }

    // A colon would be a scheme or a drive; a leading «/», the root of a disk or a network place.
    private static bool IsRelativeSchemaPath(string path) =>
        path.EndsWith(SchemaExtension, StringComparison.Ordinal)
        && !path.StartsWith('/')
        && path.IndexOfAny(['\\', ':']) < 0;

    /// <returns>The path from the content folder; null if it leaves the folder or has an empty name.</returns>
    private static string? Combine(string from, string path)
    {
        var names = from.Split('/').SkipLast(1).ToList();
        foreach (var name in path.Split('/'))
        {
            if (name.Length == 0 || (name == ".." && names.Count == 0))
            {
                return null;
            }

            if (name == "..")
            {
                names.RemoveAt(names.Count - 1);
            }
            else if (name != ".")
            {
                names.Add(name);
            }
        }

        return string.Join('/', names);
    }

    // One document with every other file as a definition of the root, and every "$ref" pointing inside it.
    private LinkedSchema Bundle(ContentFile root, IReadOnlyList<string> others)
    {
        var bundle = (JsonObject)root.Document.Root!.DeepClone();
        var prefix = ImportPrefixFor(bundle);
        var names = others.Select((_, index) => prefix + index.ToString(CultureInfo.InvariantCulture)).ToList();
        var places = others.Zip(names).ToDictionary(
            pair => pair.First, pair => $"/{Definitions}/{pair.Second}", StringComparer.Ordinal);
        places.Add(root.File, string.Empty);

        var copies = others.ToDictionary(
            path => path, path => _sources[path].File.Document.Root!.DeepClone(), StringComparer.Ordinal);
        copies.Add(root.File, bundle);
        foreach (var followed in _followed)
        {
            NodeAt(copies[followed.From], followed.At)[Reference] = $"#{places[followed.To]}{followed.Pointer}";
        }

        Import(bundle, others.Zip(names, (path, name) => (name, copies[path])));
        var elsewhere = new List<(string File, int Line)>();
        var lines = LinesOf(root, others.Select(path => (_sources[path].File, places[path])), elsewhere);
        var file = new ContentFile(root.File, new JsoncDocument(bundle, lines));
        return LinkedSchema.Bundle(file, others, elsewhere, names);
    }

    private static string ImportPrefixFor(JsonObject root)
    {
        var prefix = ImportPrefix;
        while (root[Definitions] is JsonObject own
            && own.Any(member => member.Key.StartsWith(prefix, StringComparison.Ordinal)))
        {
            prefix = "_" + prefix;
        }

        return prefix;
    }

    private static void Import(JsonObject bundle, IEnumerable<(string Name, JsonNode Copy)> imports)
    {
        foreach (var (name, copy) in imports)
        {
            foreach (var keyword in FileKeywords)
            {
                (copy as JsonObject)?.Remove(keyword);
            }

            if (bundle[Definitions] is not JsonObject definitions)
            {
                definitions = [];
                bundle[Definitions] = definitions;
            }

            definitions[name] = copy;
        }
    }

    private static JsonNode NodeAt(JsonNode root, string pointer) =>
        JsonPointerText.Segments(pointer).Aggregate(root, (node, name) =>
            node is JsonArray list ? list[int.Parse(name, CultureInfo.InvariantCulture)]! : node[name]!);

    /// <summary>
    /// The lines of a bundle: those of its root file as they are, and for what comes from another file the
    /// negated position of its place in <paramref name="elsewhere"/>.
    /// </summary>
    private static Dictionary<string, int> LinesOf(
        ContentFile root,
        IEnumerable<(ContentFile File, string Place)> imports,
        List<(string File, int Line)> elsewhere)
    {
        var lines = Pointers(root.Document.Root, string.Empty)
            .ToDictionary(pointer => pointer, root.Document.LineOf, StringComparer.Ordinal);
        lines.TryAdd($"/{Definitions}", root.Document.LineOf(string.Empty));
        foreach (var (file, place) in imports)
        {
            foreach (var pointer in Pointers(file.Document.Root, string.Empty))
            {
                lines[place + pointer] = -elsewhere.Count;
                elsewhere.Add((file.File, file.Document.LineOf(pointer)));
            }
        }

        return lines;
    }

    private static IEnumerable<string> Pointers(JsonNode? node, string pointer)
    {
        IEnumerable<(string Name, JsonNode? Node)> members = node switch
        {
            JsonObject entry => entry.Select(pair => (pair.Key, pair.Value)),
            JsonArray list => list.Select((element, index) => (index.ToString(CultureInfo.InvariantCulture), element)),
            _ => [],
        };
        return members
            .SelectMany(member => Pointers(member.Node, JsonPointerText.Child(pointer, member.Name)))
            .Prepend(pointer);
    }

    /// <summary>A "$ref" that is followed: the subschema that writes it and where it leads.</summary>
    private sealed record FollowedReference(string From, string At, string To, string Pointer);

    private sealed class Source(ContentFile file, IReadOnlySet<string> pointers)
    {
        public ContentFile File { get; } = file;

        public bool IsOpen { get; set; } = true;

        /// <returns>
        /// True if the file writes a subschema there, and a "$ref" of its own could lead to it: the rest of
        /// the project follows no other.
        /// </returns>
        public bool Holds(string pointer) =>
            pointers.Contains(pointer)
            && new SchemaTree(File).Target(new Subschema(new JsonObject { [Reference] = "#" + pointer }, string.Empty))
                is not null;
    }
}
