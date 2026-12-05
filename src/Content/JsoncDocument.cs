using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

    /// <summary>The schema version of the file, if the tree has been migrated from it; null if not.</summary>
    internal long? MigratedFrom { get; private init; }

    /// <summary>The schema that says what the numbers of the file are; null if none has been given.</summary>
    internal ContentFile? Schema { get; private set; }

    /// <summary>
    /// Gives the document its schema, which must need no other file. The validation of the content does it
    /// for every file it judges.
    /// </summary>
    public void DescribeWith(ContentFile schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        Schema = schema;
    }

    /// <summary>Line where the value of the node at an RFC 6901 JSON pointer starts; "" is the root.</summary>
    public int LineOf(string jsonPointer) => _lines[jsonPointer];

    /// <summary>
    /// A changed copy of a document whose root is an object. A node keeps its line wherever it is moved;
    /// a new one takes that of what had its name in the same object, or else that of its holder.
    /// </summary>
    internal JsoncDocument Rewrite(long fromVersion, Action<JsonObject> change)
    {
        var root = (JsonObject)Root!.DeepClone();
        var written = new WrittenLines(root, LineOf);
        change(root);

        // Read again so that a number a step wrote has a text to convert from, like one of the file.
        return new JsoncDocument(JsonNode.Parse(root.ToJsonString()), written.LinesOf(root))
        {
            MigratedFrom = fromVersion,
        };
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
            var member = new Member(holder, pointer, segment, node, JsonPointerText.Child(pointer, segment));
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

    /// <summary>Where each node and each name of a tree was written, to find them again once it changes.</summary>
    private sealed class WrittenLines
    {
        private readonly int _ofRoot;
        private readonly Dictionary<JsonNode, int> _ofNode = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<(JsonNode Holder, string Name), int> _ofName = [];

        public WrittenLines(JsonObject root, Func<string, int> lineOf)
        {
            _ofRoot = lineOf(string.Empty);
            foreach (var member in MembersUnder(root, string.Empty))
            {
                Remember(member, lineOf(member.Pointer));
            }
        }

        /// <returns>The line of every pointer of the tree as it is now.</returns>
        public Dictionary<string, int> LinesOf(JsonObject changed)
        {
            var lines = new Dictionary<string, int>(StringComparer.Ordinal) { [string.Empty] = _ofRoot };
            foreach (var member in MembersUnder(changed, string.Empty))
            {
                lines[member.Pointer] = Recall(member) ?? lines[member.HolderPointer];
            }

            return lines;
        }

        private void Remember(Member member, int line)
        {
            if (member.Node is not null)
            {
                _ofNode[member.Node] = line;
            }

            // Positions in a list shift, so only the names of an object say what was replaced.
            if (member.Holder is JsonObject)
            {
                _ofName[(member.Holder, member.Segment)] = line;
            }
        }

        private int? Recall(Member member)
        {
            if (member.Node is not null && _ofNode.TryGetValue(member.Node, out var own))
            {
                return own;
            }

            return _ofName.TryGetValue((member.Holder, member.Segment), out var replaced) ? replaced : null;
        }
    }
}
