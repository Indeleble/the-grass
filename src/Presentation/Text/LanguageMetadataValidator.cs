using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TheGrass.Presentation.Text;

/// <summary>Result of validating the metadata of every installed language.</summary>
public sealed record LanguageMetadataResult(
    IReadOnlyList<LanguageMetadata> Languages,
    IReadOnlyList<TextDiagnostic> Diagnostics)
{
    public bool BlocksStartup => Diagnostics.Any(diagnostic => diagnostic.BlocksStartup);
}

/// <summary>Validates <c>language.*</c> entries and the fallback chain (ADR-0027 D9, point 1).</summary>
public sealed partial class LanguageMetadataValidator(string baseOrigin)
{
    private const string NameKey = "language.name";
    private const string FallbackKey = "language.fallback";
    private const string GendersKey = "language.genders";
    private const string PluralKey = "language.plural_categories";
    private const string DecimalKey = "language.decimal_separator";
    private const string GroupKey = "language.group_separator";
    private const string Other = "other";
    private const string LanguageFileName = "language.po";

    // Universal constants: the six CLDR plural categories (ADR-0027 D9, point 4).
    private static readonly HashSet<string> CldrCategories =
        new(["zero", "one", "two", "few", "many", Other], StringComparer.Ordinal);

    // ADR-0027 D9 point 4: English and Spanish must declare at least 'one other'; 'other' is checked for all.
    private static readonly HashSet<string> LanguagesRequiringOne = new(["en", "es"], StringComparer.Ordinal);

    public LanguageMetadataResult Validate(IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages)
    {
        ArgumentNullException.ThrowIfNull(languages);

        var diagnostics = new List<TextDiagnostic>();
        var metadata = new SortedDictionary<string, LanguageMetadata>(StringComparer.Ordinal);
        var fallbackEntries = new Dictionary<string, TextEntry>(StringComparer.Ordinal);

        foreach (var code in languages.Keys.Order(StringComparer.Ordinal))
        {
            var reader = new LanguageReader(this, code, languages[code], diagnostics);
            if (reader.TryRead(out var parsed))
            {
                metadata[code] = parsed;
                if (reader.FallbackEntry is { } entry)
                {
                    fallbackEntries[code] = entry;
                }
            }
        }

        CheckFallbacks(metadata, fallbackEntries, diagnostics);
        return new LanguageMetadataResult([.. metadata.Values], diagnostics);
    }

    private bool IsBase(string origin) => string.Equals(origin, baseOrigin, StringComparison.Ordinal);

    private void CheckFallbacks(
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, TextEntry> fallbackEntries,
        List<TextDiagnostic> diagnostics)
    {
        foreach (var code in metadata.Keys.ToList())
        {
            var target = metadata[code].Fallback;
            if (target is not null && !metadata.ContainsKey(target))
            {
                diagnostics.Add(Report(TextDiagnosticKind.FallbackNotInstalled, fallbackEntries[code], $"language '{target}' is not installed"));
                metadata[code] = metadata[code] with { Fallback = null };
            }
        }

        BreakCycles(metadata, fallbackEntries, diagnostics);
    }

    private void BreakCycles(
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, TextEntry> fallbackEntries,
        List<TextDiagnostic> diagnostics)
    {
        var settled = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in metadata.Keys.ToList())
        {
            var path = new List<string>();
            for (var current = start; current is not null && !settled.Contains(current); current = metadata[current].Fallback)
            {
                var at = path.IndexOf(current);
                if (at >= 0)
                {
                    HandleCycle(path.GetRange(at, path.Count - at), metadata, fallbackEntries, diagnostics);
                    break;
                }

                path.Add(current);
            }

            settled.UnionWith(path);
        }
    }

    // A mod that closes a cycle loses its own fallback; a cycle made only of base languages is a game data error.
    private void HandleCycle(
        List<string> members,
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, TextEntry> fallbackEntries,
        List<TextDiagnostic> diagnostics)
    {
        var detail = $"fallback cycle {string.Join(" -> ", members.Append(members[0]))}";
        var modMembers = members.Where(member => !IsBase(fallbackEntries[member].Origin)).ToList();
        if (modMembers.Count == 0)
        {
            diagnostics.Add(Report(TextDiagnosticKind.FallbackCycle, fallbackEntries[members[0]], detail));
            return;
        }

        foreach (var member in modMembers)
        {
            diagnostics.Add(Report(TextDiagnosticKind.FallbackCycle, fallbackEntries[member], detail));
            metadata[member] = metadata[member] with { Fallback = null };
        }
    }

    private TextDiagnostic Report(TextDiagnosticKind kind, TextEntry entry, string detail) =>
        new(kind, entry.Origin, entry.File, entry.Line, entry.Key, detail, IsBase(entry.Origin));

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    private static partial Regex Identifier();

    private sealed class LanguageReader(
        LanguageMetadataValidator owner,
        string code,
        IReadOnlyList<TextEntry> entries,
        List<TextDiagnostic> diagnostics)
    {
        private bool _failed;

        public TextEntry? FallbackEntry { get; private set; }

        public bool TryRead(out LanguageMetadata metadata)
        {
            var name = Text(NameKey);
            var decimalSeparator = Separator(DecimalKey, TextDiagnosticKind.InvalidDecimalSeparator);
            var groupSeparator = Separator(GroupKey, TextDiagnosticKind.InvalidGroupSeparator);
            var genders = List(GendersKey, TextDiagnosticKind.InvalidGenders, IsIdentifierList);
            var categories = List(PluralKey, TextDiagnosticKind.InvalidPluralCategories, HasValidCategories);

            if (string.IsNullOrWhiteSpace(name))
            {
                Fail(TextDiagnosticKind.MissingName, NameKey, "the language has no name");
            }

            if (!_failed && decimalSeparator == groupSeparator)
            {
                Fail(TextDiagnosticKind.EqualSeparators, GroupKey, "decimal and group separators must differ");
            }

            metadata = _failed
                ? default
                : new LanguageMetadata(code, name!, ReadFallback(), decimalSeparator, groupSeparator, genders, categories);
            return !_failed;
        }

        private string? ReadFallback()
        {
            FallbackEntry = Find(FallbackKey);
            if (FallbackEntry is null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(FallbackEntry.Text))
            {
                diagnostics.Add(owner.Report(TextDiagnosticKind.EmptyFallback, FallbackEntry, "the fallback is empty; remove the entry to declare none"));
                return null;
            }

            return FallbackEntry.Text.Trim();
        }

        private char Separator(string key, TextDiagnosticKind kind)
        {
            var value = Text(key);
            if (value is { Length: 1 })
            {
                return value[0];
            }

            Fail(kind, key, "the separator must be exactly one character");
            return default;
        }

        private string[] List(string key, TextDiagnosticKind kind, Func<string[], string?> check)
        {
            var values = (Text(key) ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var problem = values.Length == 0 ? "the list is empty" : check(values);
            if (problem is not null)
            {
                Fail(kind, key, problem);
            }

            return values;
        }

        private static string? IsIdentifierList(string[] values) =>
            values.FirstOrDefault(value => !Identifier().IsMatch(value)) is { } bad
                ? $"'{bad}' is not a lowercase ASCII identifier"
                : null;

        private string? HasValidCategories(string[] values)
        {
            if (values.FirstOrDefault(value => !CldrCategories.Contains(value)) is { } bad)
            {
                return $"'{bad}' is not a CLDR plural category";
            }

            var required = LanguagesRequiringOne.Contains(code) ? new[] { "one", Other } : [Other];
            return required.FirstOrDefault(category => !values.Contains(category)) is { } missing
                ? $"category '{missing}' is required"
                : null;
        }

        private TextEntry? Find(string key) => entries.LastOrDefault(entry => entry.Key == key);

        private string? Text(string key) => Find(key)?.Text;

        private void Fail(TextDiagnosticKind kind, string key, string detail)
        {
            _failed = true;
            var entry = Find(key) ?? Placeholder(key);
            diagnostics.Add(owner.Report(kind, entry, detail));
        }

        // The entry is absent: point at the language file, with the origin of the language as a whole.
        private TextEntry Placeholder(string key)
        {
            var first = entries.Count > 0 ? entries[0] : null;
            return new TextEntry(key, string.Empty, first?.Origin ?? string.Empty, first?.File ?? $"{code}/{LanguageFileName}", 0);
        }
    }
}
