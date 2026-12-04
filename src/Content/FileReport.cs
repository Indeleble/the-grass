using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace TheGrass.Content;

/// <summary>Turns places of one file, given as JSON pointers, into errors that name line and key.</summary>
internal sealed class FileReport(string file, JsoncDocument document)
{
    public const string RootKey = "$";

    public ContentError At(string pointer, string reason) =>
        new(file, document.LineOf(pointer), pointer.Length == 0 ? RootKey : KeyOf(pointer), reason);

    /// <summary>An absent key has no line of its own: it takes that of the object that lacks it.</summary>
    public ContentError AbsentFrom(string objectPointer, string name, string reason) =>
        new(file, document.LineOf(objectPointer), objectPointer.Length == 0 ? name : $"{KeyOf(objectPointer)}.{name}", reason);

    public ContentError AbsentFromRoot(string name, string reason) => AbsentFrom(string.Empty, name, reason);

    /// <returns>The node at a pointer of the file; null for the literal null.</returns>
    public JsonNode? NodeAt(string pointer) => Walk(pointer).Node;

    private string KeyOf(string pointer) => Walk(pointer).Key;

    // The key has dotted names, with the elements of a list named by their ID when they have one.
    private (JsonNode? Node, string Key) Walk(string pointer)
    {
        var node = document.Root;
        var names = new List<string>();
        foreach (var segment in pointer.Split('/').Skip(1))
        {
            var name = segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            if (node is JsonArray list)
            {
                node = list[int.Parse(name, CultureInfo.InvariantCulture)];
                names.Add(IdOf(node) ?? name);
            }
            else
            {
                node = node![name];
                names.Add(name);
            }
        }

        return (node, string.Join('.', names));
    }

    private static string? IdOf(JsonNode? element) =>
        element is JsonObject entry && entry["id"] is JsonValue value && value.TryGetValue(out string? id) && id.Length > 0
            ? id
            : null;
}
