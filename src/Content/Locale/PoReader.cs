using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TheGrass.Content.Locale;

/// <summary>Reads the subset of PO that ADR-0027 D3 admits and validates only its form.</summary>
/// <remarks>One reader per origin: it remembers the keys it has seen, so a key repeated in two files of the same origin is an error.</remarks>
public sealed class PoReader
{
    private const string MoExtension = ".mo";
    private const string LanguageField = "Language";
    private const string ContentTypeField = "Content-Type";
    private const string Utf8Charset = "charset=UTF-8";

    private readonly string _origin;
    private readonly string _language;
    private readonly Dictionary<string, (string File, int Line)> _seenKeys = new(StringComparer.Ordinal);

    /// <param name="origin">The layer the files belong to.</param>
    /// <param name="language">The language folder the files are in; the header must say the same.</param>
    public PoReader(string origin, string language)
    {
        _origin = origin;
        _language = language;
    }

    public PoReadResult Read(string file, string text)
    {
        var errors = new List<ContentError>();
        var translated = new List<PoEntry>();
        var untranslated = new List<PoEntry>();
        if (Path.GetExtension(file).Equals(MoExtension, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(new ContentError(file, 1, string.Empty, PoMessages.MoFileNotAllowed));
            return new PoReadResult(translated, untranslated, errors);
        }

        var entries = PoFileParser.Parse(file, text, errors);
        var hasHeader = entries.Count > 0 && entries[0].Key.Length == 0;
        if (hasHeader)
        {
            CheckHeader(file, entries[0], errors);
        }
        else
        {
            errors.Add(new ContentError(file, 1, string.Empty, PoMessages.HeaderMissing));
        }

        foreach (var raw in entries.Skip(hasHeader ? 1 : 0))
        {
            if (IsAcceptedKey(file, raw, errors))
            {
                (IsTranslated(raw) ? translated : untranslated).Add(new PoEntry(raw.Key, raw.Text, _origin, file, raw.Line));
            }
        }

        return new PoReadResult(translated, untranslated, errors);
    }

    private static bool IsTranslated(PoRawEntry raw) => !raw.IsFuzzy && raw.Text.Length > 0;

    private bool IsAcceptedKey(string file, PoRawEntry raw, List<ContentError> errors)
    {
        if (!PoKeyShape.IsValid(raw.Key))
        {
            errors.Add(new ContentError(file, raw.Line, raw.Key, PoMessages.InvalidKeyShape));
            return false;
        }

        if (_seenKeys.TryGetValue(raw.Key, out var first))
        {
            errors.Add(new ContentError(file, raw.Line, raw.Key, PoMessages.RepeatedKey(first.File, first.Line)));
            return false;
        }

        _seenKeys.Add(raw.Key, (file, raw.Line));
        return true;
    }

    private void CheckHeader(string file, PoRawEntry header, List<ContentError> errors)
    {
        var language = HeaderValue(header.Text, LanguageField);
        if (language is null)
        {
            errors.Add(new ContentError(file, header.Line, LanguageField, PoMessages.LanguageMissing));
        }
        else if (language != _language)
        {
            errors.Add(new ContentError(file, header.Line, LanguageField, PoMessages.LanguageDiffersFromFolder(language, _language)));
        }

        var contentType = HeaderValue(header.Text, ContentTypeField);
        if (contentType is null || !contentType.Contains(Utf8Charset, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(new ContentError(file, header.Line, ContentTypeField, PoMessages.CharsetNotUtf8));
        }
    }

    private static string? HeaderValue(string headerText, string field)
    {
        var prefix = field + ":";
        foreach (var line in headerText.Split('\n'))
        {
            if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return line[prefix.Length..].Trim();
            }
        }

        return null;
    }
}
