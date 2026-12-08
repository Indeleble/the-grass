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
/// <remarks>
/// A wrong value of a mod, or one that would make a text of the base game wrong, is dropped and the earlier one stays:
/// no mod can stop the start or take a language of the game away.
/// </remarks>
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
    private const string EqualSeparatorsDetail = "decimal and group separators must differ";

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
        var fallbacks = new Dictionary<string, Choice>(StringComparer.Ordinal);

        foreach (var code in languages.Keys.Order(StringComparer.Ordinal))
        {
            var reader = new LanguageReader(this, code, languages[code], diagnostics);
            if (reader.TryRead(out var parsed))
            {
                metadata[code] = parsed;
                if (reader.Fallback is { } fallback)
                {
                    fallbacks[code] = fallback;
                }
            }
        }

        CheckFallbacks(metadata, fallbacks, diagnostics);
        return new LanguageMetadataResult([.. metadata.Values], diagnostics);
    }

    private bool IsBase(string origin) => string.Equals(origin, baseOrigin, StringComparison.Ordinal);

    private void CheckFallbacks(
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, Choice> fallbacks,
        List<TextDiagnostic> diagnostics)
    {
        foreach (var code in metadata.Keys.ToList())
        {
            while (metadata[code].Fallback is { } target && !metadata.ContainsKey(target))
            {
                diagnostics.Add(Report(TextDiagnosticKind.FallbackNotInstalled, fallbacks[code].Entry, $"language '{target}' is not installed"));
                DropFallback(code, metadata, fallbacks);
            }
        }

        BreakCycles(metadata, fallbacks, diagnostics);
    }

    private void BreakCycles(
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, Choice> fallbacks,
        List<TextDiagnostic> diagnostics)
    {
        var settled = new HashSet<string>(StringComparer.Ordinal);
        foreach (var start in metadata.Keys.ToList())
        {
            var (path, cycleAt) = Walk(start, metadata, settled);

            // Walked again after each break: the fallback of the game that comes back may close another cycle.
            while (cycleAt >= 0 && HandleCycle(path.GetRange(cycleAt, path.Count - cycleAt), metadata, fallbacks, diagnostics))
            {
                (path, cycleAt) = Walk(start, metadata, settled);
            }

            settled.UnionWith(path);
        }
    }

    // The languages reached from 'start' that are not settled yet, and where in that path a cycle begins (-1 if none).
    private static (List<string> Path, int CycleAt) Walk(
        string start,
        SortedDictionary<string, LanguageMetadata> metadata,
        HashSet<string> settled)
    {
        var path = new List<string>();
        for (var current = start; current is not null && !settled.Contains(current); current = metadata[current].Fallback)
        {
            var at = path.IndexOf(current);
            if (at >= 0)
            {
                return (path, at);
            }

            path.Add(current);
        }

        return (path, -1);
    }

    // A mod that closes a cycle loses its own fallback; a cycle made only of base languages is a game data error.
    private bool HandleCycle(
        List<string> members,
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, Choice> fallbacks,
        List<TextDiagnostic> diagnostics)
    {
        var detail = $"fallback cycle {string.Join(" -> ", members.Append(members[0]))}";
        var modMembers = members.Where(member => !IsBase(fallbacks[member].Entry.Origin)).ToList();
        if (modMembers.Count == 0)
        {
            diagnostics.Add(Report(TextDiagnosticKind.FallbackCycle, fallbacks[members[0]].Entry, detail));
            return false;
        }

        foreach (var member in modMembers)
        {
            diagnostics.Add(Report(TextDiagnosticKind.FallbackCycle, fallbacks[member].Entry, detail));
            DropFallback(member, metadata, fallbacks);
        }

        return true;
    }

    // A wrong fallback of a mod gives way to the one the game declares; a wrong one of the game, to none.
    private static void DropFallback(
        string code,
        SortedDictionary<string, LanguageMetadata> metadata,
        Dictionary<string, Choice> fallbacks)
    {
        var choice = fallbacks[code];
        var restored = choice.IsOfGame ? null : choice.OfGame;
        metadata[code] = metadata[code] with { Fallback = restored?.Text.Trim() };
        if (restored is null)
        {
            fallbacks.Remove(code);
        }
        else
        {
            fallbacks[code] = choice with { Entry = restored };
        }
    }

    private TextDiagnostic Report(TextDiagnosticKind kind, TextEntry entry, string detail) =>
        new(kind, entry.Origin, entry.File, entry.Line, entry.Key, detail, IsBase(entry.Origin));

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    private static partial Regex Identifier();

    /// <summary>The entry in force of a metadata key and, if the base game declares the key, the entry of the game.</summary>
    private sealed record Choice(TextEntry Entry, TextEntry? OfGame)
    {
        public bool IsOfGame => ReferenceEquals(Entry, OfGame);
    }

    /// <summary>Says what is wrong with a value, if anything; <paramref name="ofGame"/> is given only for a value of a mod.</summary>
    private delegate string? Check(string value, string? ofGame);

    private sealed class LanguageReader(
        LanguageMetadataValidator owner,
        string code,
        IReadOnlyList<TextEntry> entries,
        List<TextDiagnostic> diagnostics)
    {
        private bool _failed;

        public Choice? Fallback { get; private set; }

        public bool TryRead(out LanguageMetadata metadata)
        {
            var name = Required(NameKey, TextDiagnosticKind.MissingName, CheckName)?.Entry.Text;
            var (decimalSeparator, groupSeparator) = Separators();
            var genders = Values(Required(GendersKey, TextDiagnosticKind.InvalidGenders, CheckGenders)?.Entry.Text);
            var categories = Values(Required(PluralKey, TextDiagnosticKind.InvalidPluralCategories, CheckCategories)?.Entry.Text);

            metadata = _failed
                ? default
                : new LanguageMetadata(code, name!, ReadFallback(), decimalSeparator, groupSeparator, genders, categories);
            return !_failed;
        }

        private string? ReadFallback()
        {
            Fallback = Choose(FallbackKey, TextDiagnosticKind.EmptyFallback, CheckFallback);
            return Fallback?.Entry.Text.Trim();
        }

        private (char Decimal, char Group) Separators()
        {
            var decimalChoice = Required(DecimalKey, TextDiagnosticKind.InvalidDecimalSeparator, CheckSeparator);
            var groupChoice = Required(GroupKey, TextDiagnosticKind.InvalidGroupSeparator, CheckSeparator);
            if (decimalChoice is null || groupChoice is null)
            {
                return default;
            }

            if (decimalChoice.Entry.Text == groupChoice.Entry.Text)
            {
                decimalChoice = RestoreSeparator(decimalChoice);
                groupChoice = RestoreSeparator(groupChoice);
            }

            if (decimalChoice.Entry.Text == groupChoice.Entry.Text)
            {
                Fail(TextDiagnosticKind.EqualSeparators, groupChoice.Entry, EqualSeparatorsDetail);
            }

            return (decimalChoice.Entry.Text[0], groupChoice.Entry.Text[0]);
        }

        private Choice RestoreSeparator(Choice choice)
        {
            if (choice.OfGame is null || choice.IsOfGame)
            {
                return choice;
            }

            diagnostics.Add(owner.Report(TextDiagnosticKind.EqualSeparators, choice.Entry, EqualSeparatorsDetail));
            return choice with { Entry = choice.OfGame };
        }

        private Choice? Required(string key, TextDiagnosticKind kind, Check check)
        {
            var choice = Choose(key, kind, check);
            if (choice is not null)
            {
                return choice;
            }

            _failed = true;
            if (!entries.Any(entry => entry.Key == key))
            {
                Fail(kind, Placeholder(key), check(string.Empty, null)!);
            }

            return null;
        }

        // The entries of a key come in load order, so the one of the game is judged before those of the mods.
        private Choice? Choose(string key, TextDiagnosticKind kind, Check check)
        {
            TextEntry? chosen = null;
            TextEntry? ofGame = null;
            foreach (var entry in entries.Where(entry => entry.Key == key))
            {
                var isBase = owner.IsBase(entry.Origin);
                if (check(entry.Text, isBase ? null : ofGame?.Text) is { } problem)
                {
                    diagnostics.Add(owner.Report(kind, entry, problem));
                    continue;
                }

                chosen = entry;
                ofGame = isBase ? entry : ofGame;
            }

            return chosen is null ? null : new Choice(chosen, ofGame);
        }

        private static string[] Values(string? list) => (list ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        private static string? CheckName(string value, string? ofGame) =>
            string.IsNullOrWhiteSpace(value) ? "the language has no name" : null;

        private static string? CheckFallback(string value, string? ofGame) =>
            string.IsNullOrWhiteSpace(value) ? "the fallback is empty; remove the entry to declare none" : null;

        private static string? CheckSeparator(string value, string? ofGame) =>
            value.Length == 1 ? null : "the separator must be exactly one character";

        // The names of the game declare their genders (or none at all), so a mod may add genders but not remove or start them.
        private static string? CheckGenders(string value, string? ofGame)
        {
            var values = Values(value);
            if (values.Length == 0)
            {
                return "the list is empty";
            }

            if (values.FirstOrDefault(gender => !Identifier().IsMatch(gender)) is { } bad)
            {
                return $"'{bad}' is not a lowercase ASCII identifier";
            }

            var declared = Values(ofGame);
            var keeps = declared is [AgreementArguments.NoGenders]
                ? values is [AgreementArguments.NoGenders]
                : declared.All(values.Contains);
            return keeps ? null : $"the genders of the base game ('{ofGame}') cannot be changed, only extended";
        }

        private string? CheckCategories(string value, string? ofGame)
        {
            var values = Values(value);
            if (values.Length == 0)
            {
                return "the list is empty";
            }

            if (values.FirstOrDefault(category => !CldrCategories.Contains(category)) is { } bad)
            {
                return $"'{bad}' is not a CLDR plural category";
            }

            string[] required = LanguagesRequiringOne.Contains(code) ? ["one", Other] : [Other];
            return required.Concat(Values(ofGame)).FirstOrDefault(category => !values.Contains(category)) is { } missing
                ? $"category '{missing}' is required"
                : null;
        }

        private void Fail(TextDiagnosticKind kind, TextEntry entry, string detail)
        {
            _failed = true;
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
