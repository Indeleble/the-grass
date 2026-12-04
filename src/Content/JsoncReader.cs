using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>A content file read as a tree that remembers the line of every node.</summary>
public sealed class JsoncDocument
{
    internal JsoncDocument(JsonNode? root) => Root = root;

    public JsonNode? Root { get; }

    /// <summary>Line of the node at an RFC 6901 JSON pointer; "" is the root.</summary>
    public int LineOf(string jsonPointer) => throw new NotImplementedException();
}

public static class JsoncReader
{
    public static bool TryRead(
        string file,
        string text,
        [NotNullWhen(true)] out JsoncDocument? document,
        [NotNullWhen(false)] out ContentError? error) => throw new NotImplementedException();
}
