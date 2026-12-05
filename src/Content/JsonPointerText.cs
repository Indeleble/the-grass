using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Content;

/// <summary>RFC 6901 JSON pointers written as text, the way this assembly names places of a file.</summary>
internal static class JsonPointerText
{
    private const char Separator = '/';

    public static string Child(string pointer, string segment) => $"{pointer}{Separator}{Escape(segment)}";

    /// <returns>The names and positions a pointer goes through, from the root; none for the root.</returns>
    public static IEnumerable<string> Segments(string pointer) => pointer.Split(Separator).Skip(1).Select(Unescape);

    private static string Escape(string segment) =>
        segment.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static string Unescape(string segment) =>
        segment.Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
}
