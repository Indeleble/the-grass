using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>Result of validating the meaning of every entry (ADR-0027 D9, points 2 to 6).</summary>
/// <param name="Discarded">The keys with at least one discarded entry; an earlier entry of the key may still be in force.</param>
/// <param name="Accepted">The entries that were not discarded, in their order: what the catalogue is built from.</param>
public sealed record EntryValidationResult(
    IReadOnlyList<TextDiagnostic> Diagnostics,
    IReadOnlySet<(string Language, string Key)> Discarded,
    IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> Accepted)
{
    public bool BlocksStartup => Diagnostics.Any(diagnostic => diagnostic.BlocksStartup);
}

/// <summary>
/// Validates patterns, holes, plurals, genders and sex. <paramref name="signatures"/> maps a text key to the kind of
/// each of its parameters; a parameter not listed is plain. In the base game an error blocks the start; in a mod it
/// drops only that entry (ADR-0027 D9). Holes are compared with the English of the base game, never with a mod's
/// rewrite of it, so that no mod can make a base phrase wrong.
/// </summary>
public sealed class EntryValidator(
    string baseOrigin,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, ParameterKind>> signatures)
{
    private const string English = "en";
    private const string MetadataPrefix = "language.";
    private const string GenderSuffix = ".gender";

    // Key tables that are not content: the others are '<table>.<id>.name' content names (ADR-0027 D2).
    private static readonly HashSet<string> NonContentTables =
        new(["ui", "alerts", "reasons", "language", "mods"], StringComparer.Ordinal);

    private readonly PatternValidator _patterns = new();
    private readonly ParameterCollector _collector = new();

    public EntryValidationResult Validate(
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages,
        IReadOnlyList<LanguageMetadata> metadata)
    {
        ArgumentNullException.ThrowIfNull(languages);
        ArgumentNullException.ThrowIfNull(metadata);

        var run = new Run(this, languages.TryGetValue(English, out var english) ? english : []);
        foreach (var language in metadata.OrderBy(language => language.Code, StringComparer.Ordinal))
        {
            if (languages.TryGetValue(language.Code, out var entries))
            {
                run.CheckLanguage(language, entries);
            }
        }

        return new EntryValidationResult(run.Diagnostics, run.Discarded, run.Without(languages));
    }

    private bool IsBase(string origin) => string.Equals(origin, baseOrigin, StringComparison.Ordinal);

    private EnglishReference ReferenceOf(IGrouping<string, TextEntry> english)
    {
        var original = english.LastOrDefault(entry => IsBase(entry.Origin));
        var winner = original is null ? english.LastOrDefault(IsValidPattern) : original;
        var shape = winner is not null && IsValidPattern(winner) ? _collector.Collect(winner.Text) : null;
        return new EnglishReference(shape, original is not null);
    }

    private bool IsValidPattern(TextEntry entry) =>
        _patterns.Validate(new PatternSource(entry.File, entry.Line, entry.Key), entry.Text).Count == 0;

    private IReadOnlyDictionary<string, ParameterKind>? KindsOf(string key) =>
        signatures.TryGetValue(key, out var kinds) ? kinds : null;

    private static bool IsContentName(string key)
    {
        var segments = key.Split('.');
        return segments is [var table, _, "name"] && !NonContentTables.Contains(table);
    }

    private static bool HasGenders(LanguageMetadata language) => language.Genders.Any(gender => gender != AgreementArguments.NoGenders);

    // The English phrase a key is compared with: the one of the base game or, for a key only mods have, the winning one.
    // Shape is null when that phrase is not a valid pattern: there is then nothing to compare holes with.
    private sealed record EnglishReference(PatternShape? Shape, bool FromBase);

    private sealed class Run(EntryValidator owner, IReadOnlyList<TextEntry> english)
    {
        private readonly Dictionary<string, EnglishReference> _references =
            english.Where(entry => !entry.Key.StartsWith(MetadataPrefix, StringComparison.Ordinal))
                .GroupBy(entry => entry.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, owner.ReferenceOf, StringComparer.Ordinal);

        // By instance: two layers may hold equal texts and only one of them be wrong.
        private readonly HashSet<TextEntry> _rejected = new(ReferenceEqualityComparer.Instance);

        public List<TextDiagnostic> Diagnostics { get; } = [];

        public HashSet<(string Language, string Key)> Discarded { get; } = [];

        public Dictionary<string, IReadOnlyList<TextEntry>> Without(IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages) =>
            languages.ToDictionary(
                language => language.Key,
                language => (IReadOnlyList<TextEntry>)language.Value.Where(entry => !_rejected.Contains(entry)).ToArray(),
                StringComparer.Ordinal);

        public void CheckLanguage(LanguageMetadata language, IReadOnlyList<TextEntry> entries)
        {
            var keys = entries.Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
            foreach (var entry in entries.Where(entry => !entry.Key.StartsWith(MetadataPrefix, StringComparison.Ordinal)))
            {
                if (entry.Key.EndsWith(GenderSuffix, StringComparison.Ordinal))
                {
                    CheckGenderEntry(language, entry);
                    continue;
                }

                CheckPattern(language, entry);
                CheckContentName(language, entry, keys);
            }
        }

        private void CheckGenderEntry(LanguageMetadata language, TextEntry entry)
        {
            if (!HasGenders(language))
            {
                Error(language, entry, TextDiagnosticKind.GenderNotAllowed, $"language '{language.Code}' declares no genders");
            }
            else if (!language.Genders.Contains(entry.Text.Trim()))
            {
                Error(language, entry, TextDiagnosticKind.InvalidGenderValue, $"gender '{entry.Text.Trim()}' is not declared in language.genders");
            }
        }

        private void CheckContentName(LanguageMetadata language, TextEntry entry, HashSet<string> keys)
        {
            if (!IsContentName(entry.Key))
            {
                return;
            }

            if (language.Code != English && !_references.ContainsKey(entry.Key))
            {
                Report(language, entry, TextDiagnosticKind.MissingEnglishName, "the English text has no such name", discard: false);
            }

            if (HasGenders(language) && !keys.Contains(entry.Key + GenderSuffix))
            {
                Error(language, entry, TextDiagnosticKind.MissingGender, $"the name has no '{entry.Key}{GenderSuffix}' entry");
            }
        }

        private void CheckPattern(LanguageMetadata language, TextEntry entry)
        {
            var issues = owner._patterns.Validate(new PatternSource(entry.File, entry.Line, entry.Key), entry.Text);
            foreach (var issue in issues)
            {
                Error(language, entry, TextDiagnosticKind.InvalidPattern, issue.Describe());
            }

            if (issues.Count > 0)
            {
                return;
            }

            var shape = owner._collector.Collect(entry.Text);
            CheckParameters(language, entry, shape);
            foreach (var branches in shape.Branches)
            {
                CheckBranches(language, entry, branches);
            }
        }

        private void CheckParameters(LanguageMetadata language, TextEntry entry, PatternShape shape)
        {
            var reference = ReferenceFor(entry);
            CheckDelivered(language, entry, shape, reference);
            if (language.Code == English && reference is { FromBase: true, Shape: { } original } && !owner.IsBase(entry.Origin))
            {
                CheckKeepsHoles(language, entry, shape, original);
            }
        }

        private void CheckDelivered(LanguageMetadata language, TextEntry entry, PatternShape shape, EnglishReference? reference)
        {
            var delivered = DeliveredExtras(entry.Key);

            // English texts of a key only mods have are not compared with each other: none of them is the original.
            var original = language.Code != English || reference is { FromBase: true } ? reference?.Shape : null;
            foreach (var name in shape.Parameters.Order(StringComparer.Ordinal).Where(name => !delivered.Contains(name)))
            {
                if (ReservedSuffixes.TryGetStem(name, out var stem))
                {
                    Error(language, entry, SuffixErrorKind(stem, shape, reference?.Shape), $"parameter '{name}' is not delivered for '{stem}'");
                }
                else if (original is not null && !original.Parameters.Contains(name))
                {
                    Error(language, entry, TextDiagnosticKind.UnknownParameter, $"parameter '{name}' does not exist in the English text");
                }
            }
        }

        private static TextDiagnosticKind SuffixErrorKind(string stem, PatternShape shape, PatternShape? english) =>
            shape.Parameters.Contains(stem) || english?.Parameters.Contains(stem) == true
                ? TextDiagnosticKind.UnknownParameter
                : TextDiagnosticKind.ReservedSuffix;

        // A translation may leave a hole out (ADR-0027 D9, point 3); a rewrite of the English original may not (CA-T023-1).
        private void CheckKeepsHoles(LanguageMetadata language, TextEntry entry, PatternShape shape, PatternShape original)
        {
            var missing = original.Parameters
                .Where(name => !ReservedSuffixes.TryGetStem(name, out _) && !shape.Parameters.Contains(name))
                .Order(StringComparer.Ordinal);
            foreach (var name in missing)
            {
                Error(language, entry, TextDiagnosticKind.UnknownParameter, $"parameter '{name}' of the English text of the game is missing");
            }
        }

        // A base entry is only ever compared with base English: what a mod adds cannot make it wrong.
        private EnglishReference? ReferenceFor(TextEntry entry) =>
            _references.TryGetValue(entry.Key, out var reference) && (reference.FromBase || !owner.IsBase(entry.Origin))
                ? reference
                : null;

        private HashSet<string> DeliveredExtras(string key)
        {
            var extras = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (name, kind) in owner.KindsOf(key) ?? new Dictionary<string, ParameterKind>())
            {
                if (kind == ParameterKind.Content)
                {
                    extras.Add(ReservedSuffixes.GenderOf(name));
                }
                else if (kind == ParameterKind.Settler)
                {
                    extras.Add(ReservedSuffixes.SexOf(name));
                }
            }

            return extras;
        }

        private void CheckBranches(LanguageMetadata language, TextEntry entry, BranchSet branches)
        {
            foreach (var repeated in branches.Keys.GroupBy(key => key).Where(group => group.Count() > 1))
            {
                Error(language, entry, TextDiagnosticKind.DuplicateBranch, $"branch '{repeated.Key}' is repeated in '{branches.Variable}'");
            }

            if (branches.IsPlural)
            {
                CheckPluralKeys(language, entry, branches);
            }
            else if (ReservedSuffixes.EndsWithGender(branches.Variable))
            {
                CheckAllowed(language, entry, branches, [.. language.Genders, AgreementArguments.Other], TextDiagnosticKind.InvalidGenderBranch);
            }
            else if (ReservedSuffixes.EndsWithSex(branches.Variable))
            {
                CheckAllowed(language, entry, branches, AgreementArguments.SexValues, TextDiagnosticKind.InvalidSexBranch);
            }
        }

        private void CheckPluralKeys(LanguageMetadata language, TextEntry entry, BranchSet branches)
        {
            foreach (var key in branches.Keys.Where(key => !key.StartsWith('=') && !language.PluralCategories.Contains(key)).Distinct())
            {
                Error(language, entry, TextDiagnosticKind.UndeclaredPluralCategory, $"plural category '{key}' is not declared in language.plural_categories");
            }
        }

        private void CheckAllowed(LanguageMetadata language, TextEntry entry, BranchSet branches, IEnumerable<string> allowed, TextDiagnosticKind kind)
        {
            var allowedSet = allowed.ToHashSet(StringComparer.Ordinal);
            foreach (var key in branches.Keys.Where(key => !allowedSet.Contains(key)).Distinct())
            {
                Error(language, entry, kind, $"branch '{key}' of '{branches.Variable}' is not allowed");
            }
        }

        private void Error(LanguageMetadata language, TextEntry entry, TextDiagnosticKind kind, string detail) =>
            Report(language, entry, kind, detail, discard: true);

        private void Report(LanguageMetadata language, TextEntry entry, TextDiagnosticKind kind, string detail, bool discard)
        {
            var isBase = owner.IsBase(entry.Origin);
            var isError = discard || isBase;
            Diagnostics.Add(new TextDiagnostic(
                kind,
                entry.Origin,
                entry.File,
                entry.Line,
                entry.Key,
                detail,
                BlocksStartup: isBase && isError,
                isError ? TextSeverity.Error : TextSeverity.Warning));
            if (discard && !isBase)
            {
                Discarded.Add((language.Code, entry.Key));
                _rejected.Add(entry);
            }
        }
    }
}
