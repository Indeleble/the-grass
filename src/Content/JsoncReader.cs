using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A content file read as a tree that remembers the line of every node.</summary>
public sealed class JsoncDocument
{
    private readonly Dictionary<string, int> _lines;

    internal JsoncDocument(JsonNode? root, Dictionary<string, int> lines)
    {
        Root = root;
        _lines = lines;
    }

    /// <summary>Null when the whole file is the literal null.</summary>
    public JsonNode? Root { get; }

    /// <summary>Line where the value of the node at an RFC 6901 JSON pointer starts; "" is the root.</summary>
    public int LineOf(string jsonPointer) => _lines[jsonPointer];

    /// <summary>
    /// A changed copy of a document whose root is an object. A node keeps its line wherever it is moved;
    /// a new one takes that of what had its name in the same object, or else that of its holder.
    /// </summary>
    internal JsoncDocument Rewrite(Action<JsonObject> change)
    {
        var root = (JsonObject)Root!.DeepClone();
        var ofNode = new Dictionary<JsonNode, int>(ReferenceEqualityComparer.Instance);
        var ofName = new Dictionary<(JsonNode Holder, string Name), int>();
        foreach (var member in MembersUnder(root, string.Empty))
        {
            if (member.Node is not null)
            {
                ofNode[member.Node] = LineOf(member.Pointer);
            }

            // Positions in a list shift, so only the names of an object say what was replaced.
            if (member.Holder is JsonObject)
            {
                ofName[(member.Holder, member.Segment)] = LineOf(member.Pointer);
            }
        }

        change(root);

        var lines = new Dictionary<string, int>(StringComparer.Ordinal) { [string.Empty] = LineOf(string.Empty) };
        foreach (var member in MembersUnder(root, string.Empty))
        {
            lines[member.Pointer] =
                member.Node is not null && ofNode.TryGetValue(member.Node, out var own) ? own
                : ofName.TryGetValue((member.Holder, member.Segment), out var replaced) ? replaced
                : lines[member.HolderPointer];
        }

        // Read again so that a number a step wrote has a text to convert from, like one of the file.
        return new JsoncDocument(JsonNode.Parse(root.ToJsonString()), lines);
    }

    // Every node below another, each holder before its own members.
    private static IEnumerable<Member> MembersUnder(JsonNode holder, string pointer)
    {
        IEnumerable<(string Segment, JsonNode? Node)> members = holder switch
        {
            JsonObject entry => entry.Select(pair => (pair.Key, pair.Value)),
            JsonArray list => list.Select((node, index) => (index.ToString(CultureInfo.InvariantCulture), node)),
            _ => [],
        };
        foreach (var (segment, node) in members)
        {
            var member = new Member(holder, pointer, segment, node, SchemaTree.Child(pointer, segment));
            yield return member;
            if (node is null)
            {
                continue;
            }

            foreach (var below in MembersUnder(node, member.Pointer))
            {
                yield return below;
            }
        }
    }

    private readonly record struct Member(
        JsonNode Holder, string HolderPointer, string Segment, JsonNode? Node, string Pointer);
}

/// <summary>Reads JSON with comments and trailing commas, the format of data/ (ADR-0007).</summary>
public static class JsoncReader
{
    private static readonly JsonReaderOptions ReaderOptions =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private static readonly JsonDocumentOptions TreeOptions =
        new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static bool TryRead(
        string file,
        string text,
        [NotNullWhen(true)] out JsoncDocument? document,
        [NotNullWhen(false)] out ContentError? error)
    {
        var utf8 = Encoding.UTF8.GetBytes(text);
        var index = new NodeIndex();
        error = FindFirstError(file, utf8, index);
        document = error is null
            ? new JsoncDocument(JsonNode.Parse(utf8, documentOptions: TreeOptions), index.Lines)
            : null;
        return error is null;
    }

    // A single pass over the tokens: JsonNode keeps neither line numbers nor a useful report of repeated names.
    private static ContentError? FindFirstError(string file, ReadOnlySpan<byte> utf8, NodeIndex index)
    {
        var reader = new Utf8JsonReader(utf8, ReaderOptions);
        var lines = new LineCounter();
        try
        {
            while (reader.Read())
            {
                if (index.Add(ref reader, lines.AdvanceTo(utf8, (int)reader.TokenStartIndex)) is var (key, reason))
                {
                    return new ContentError(file, lines.Current, key, reason);
                }
            }
        }
        catch (JsonException exception)
        {
            var failedLine = (int)exception.LineNumber.GetValueOrDefault() + 1;
            return SyntaxError(file, failedLine, index.CurrentKey, WithoutLineNumber(exception));
        }
        catch (InvalidOperationException exception)
        {
            // Raised for a string that cannot be decoded, such as an unpaired surrogate escape.
            return SyntaxError(file, lines.Current, index.CurrentKey, exception.Message);
        }

        return null;
    }

    // The library counts lines from 0, which would contradict the line of the message.
    private static string WithoutLineNumber(JsonException exception) =>
        exception.Message.Replace(
            string.Create(CultureInfo.InvariantCulture, $"LineNumber: {exception.LineNumber} | "),
            string.Empty,
            StringComparison.Ordinal);

    private static ContentError SyntaxError(string file, int line, string key, string detail) =>
        new(file, line, key, $"sintaxis no válida ({detail})");

    /// <summary>The reader gives byte offsets only; this turns increasing offsets into line numbers.</summary>
    private sealed class LineCounter
    {
        private int _counted;

        public int Current { get; private set; } = 1;

        public int AdvanceTo(ReadOnlySpan<byte> utf8, int offset)
        {
            Current += utf8[_counted..offset].Count((byte)'\n');
            _counted = offset;
            return Current;
        }
    }

    /// <summary>Follows the tokens to know where each node is and which names each object already has.</summary>
    private sealed class NodeIndex
    {
        private readonly Stack<Container> _open = new();

        public Dictionary<string, int> Lines { get; } = new(StringComparer.Ordinal);

        /// <summary>The innermost key identified so far.</summary>
        public string CurrentKey
        {
            get
            {
                if (!_open.TryPeek(out var container))
                {
                    return NodePath.Root.Key;
                }

                return container.PendingName is { } name ? container.Path.Child(name).Key : container.Path.Key;
            }
        }

        /// <returns>Where and why the token cannot be accepted; null if it can.</returns>
        public (string Key, string Reason)? Add(ref Utf8JsonReader reader, int line)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.PropertyName:
                    return _open.Peek().TryName(reader.GetString()!) ? null : (CurrentKey, ErrorMessages.RepeatedName);
                case JsonTokenType.EndObject or JsonTokenType.EndArray:
                    _open.Pop();
                    return null;
                case JsonTokenType.String:
                    // Decoding now reports a broken string here, not later when the tree is used.
                    _ = reader.GetString();
                    break;
            }

            var path = _open.TryPeek(out var parent) ? parent.TakeChildPath() : NodePath.Root;
            Lines[path.Pointer] = line;
            if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
            {
                _open.Push(new Container(path, reader.TokenType == JsonTokenType.StartArray));
            }

            // The schema validator reads every number as a decimal and throws on one that does not fit.
            return reader.TokenType == JsonTokenType.Number && !reader.TryGetDecimal(out _)
                ? (path.Key, ErrorMessages.NumberTooLarge)
                : null;
        }
    }

    private sealed class Container(NodePath path, bool isArray)
    {
        private readonly HashSet<string> _names = new(StringComparer.Ordinal);
        private int _nextElement;

        public NodePath Path { get; } = path;

        public string? PendingName { get; private set; }

        public bool TryName(string name)
        {
            PendingName = name;
            return _names.Add(name);
        }

        public NodePath TakeChildPath()
        {
            var segment = isArray ? (_nextElement++).ToString(CultureInfo.InvariantCulture) : PendingName!;
            PendingName = null;
            return Path.Child(segment);
        }
    }

    /// <summary>The same place written as a JSON pointer, for lookups, and as a dotted key, for messages.</summary>
    private readonly record struct NodePath(string Pointer, string Key)
    {
        public static NodePath Root { get; } = new(string.Empty, "$");

        public NodePath Child(string segment)
        {
            var escaped = segment.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
            return new($"{Pointer}/{escaped}", Pointer.Length == 0 ? segment : $"{Key}.{segment}");
        }
    }
}
