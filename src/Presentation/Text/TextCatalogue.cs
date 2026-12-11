using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TheGrass.Presentation.Text;

/// <summary>
/// The texts of every language, already validated. It never reads files and never throws when a text
/// is missing: it answers <c>[[key]]</c> and records a diagnostic (ADR-0027 D3).
/// </summary>
public sealed class TextCatalogue : ITextCatalogue
{
    private const string MetadataPrefix = "language.";
    private const string GenderSuffix = ".gender";

    private readonly Dictionary<string, Dictionary<string, string>> _texts;
    private readonly Dictionary<string, LanguageMetadata> _metadata;
    private readonly List<TextDiagnostic> _diagnostics = [];
    private readonly HashSet<(TextDiagnosticKind Kind, string Language, string Key)> _reported = [];
    private readonly ParameterCollector _collector = new();
    private readonly MessageComposer _composer = new();
    private readonly Dictionary<string, CultureInfo> _cultures = new(StringComparer.Ordinal);

    /// <summary>
    /// Entries of a key follow each other in load order and the last one is in force. Pass
    /// <see cref="EntryValidationResult.Accepted"/>: <paramref name="discarded"/> removes every entry of a key,
    /// the earlier texts included.
    /// </summary>
    public TextCatalogue(
        IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> languages,
        IReadOnlyList<LanguageMetadata> metadata,
        IReadOnlySet<(string Language, string Key)>? discarded = null)
    {
        ArgumentNullException.ThrowIfNull(languages);
        ArgumentNullException.ThrowIfNull(metadata);

        _metadata = metadata.ToDictionary(language => language.Code, StringComparer.Ordinal);
        _texts = _metadata.Keys.ToDictionary(
            code => code,
            code => TextsOf(code, languages.TryGetValue(code, out var entries) ? entries : [], discarded),
            StringComparer.Ordinal);
    }

    public string Language { get; private set; } = LanguageChain.English;

    /// <summary>What went wrong while resolving texts, once per language and key; read by the game and the mod manager.</summary>
    public IReadOnlyList<TextDiagnostic> Diagnostics => _diagnostics;

    public event Action? LanguageChanged;

    public void SelectLanguage(string language)
    {
        EnsureKnown(language);
        if (language == Language)
        {
            return;
        }

        Language = language;
        NotifyLanguageChanged();
    }

    public string Text(TextKey key) => Format(key, default);

    public string Format(TextKey key, TextArguments arguments)
    {
        if (!TryResolve(Language, key.Value, out var pattern, out var foundIn))
        {
            return MissingKey(key.Value);
        }

        var completed = AgreementArguments.Complete(arguments, SexParametersOf(pattern), ContentNameOf);
        return ComposeOrMark(foundIn, key.Value, pattern, completed);
    }

    public IReadOnlyDictionary<TextKey, string> StaticTexts(string language)
    {
        EnsureKnown(language);
        var result = new Dictionary<TextKey, string>();
        var keys = LanguageChain.Resolve(language, _metadata)
            .SelectMany(code => _texts.TryGetValue(code, out var texts) ? texts.Keys : Enumerable.Empty<string>())
            .Where(key => !key.EndsWith(GenderSuffix, StringComparison.Ordinal))
            .Distinct()
            .Order(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            if (TryResolve(language, key, out var pattern, out var foundIn)
                && _collector.Collect(pattern).Parameters.Count == 0
                && TextKey.TryCreate(key, out var textKey)
                && TryCompose(foundIn, pattern, default, out var text, out _))
            {
                result[textKey] = text;
            }
        }

        return result;
    }

    // One by one: a view that fails to recompose must not leave the others in the previous language.
    private void NotifyLanguageChanged()
    {
        foreach (var subscriber in LanguageChanged?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action)subscriber)();
            }
            catch (Exception exception)
            {
                _diagnostics.Add(new TextDiagnostic(
                    TextDiagnosticKind.SubscriberFailed,
                    string.Empty,
                    string.Empty,
                    0,
                    string.Empty,
                    $"a subscriber of the language change failed: {exception}",
                    BlocksStartup: false));
            }
        }
    }

    private static Dictionary<string, string> TextsOf(
        string code,
        IReadOnlyList<TextEntry> entries,
        IReadOnlySet<(string Language, string Key)>? discarded) =>
        entries
            .Where(entry => !entry.Key.StartsWith(MetadataPrefix, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(entry.Text)
                && discarded?.Contains((code, entry.Key)) != true)
            .GroupBy(entry => entry.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last().Text, StringComparer.Ordinal);

    private void EnsureKnown(string language)
    {
        ArgumentNullException.ThrowIfNull(language);
        if (!_metadata.ContainsKey(language))
        {
            throw new ArgumentException($"Language '{language}' is not installed.", nameof(language));
        }
    }

    private bool TryResolve(string language, string key, out string text, out string foundIn)
    {
        foreach (var code in LanguageChain.Resolve(language, _metadata))
        {
            if (_texts.TryGetValue(code, out var texts) && texts.TryGetValue(key, out var found))
            {
                text = found;
                foundIn = code;
                if (code != language)
                {
                    Report(TextDiagnosticKind.MissingTranslation, language, key, $"language '{language}' has no text; used '{code}'", TextSeverity.Warning);
                }

                return true;
            }
        }

        text = string.Empty;
        foundIn = string.Empty;
        return false;
    }

    private bool TryCompose(string language, string pattern, TextArguments arguments, out string text, out string error)
    {
        try
        {
            return _composer.TryCompose(pattern, arguments, CultureOf(language), out text, out error);
        }
        catch (ArgumentException exception)
        {
            text = string.Empty;
            error = exception.Message;
            return false;
        }
    }

    private string ComposeOrMark(string language, string key, string pattern, TextArguments arguments)
    {
        if (TryCompose(language, pattern, arguments, out var text, out var error))
        {
            return text;
        }

        Report(TextDiagnosticKind.CompositionFailed, language, key, error, TextSeverity.Error);
        return Marked(key);
    }

    // Parsed only when the pattern mentions the suffix, which few phrases do.
    private IEnumerable<string> SexParametersOf(string pattern) =>
        pattern.Contains(ReservedSuffixes.Sex, StringComparison.Ordinal) ? _collector.Collect(pattern).Parameters : [];

    // The gender is read from the language that gave the name; a missing name shows its marked key, never the bare ID.
    private ContentName ContentNameOf(ContentArgument content, object count)
    {
        var key = content.NameKey;
        if (!TryResolve(Language, key, out var pattern, out var foundIn))
        {
            return new ContentName(MissingKey(key), AgreementArguments.Other);
        }

        var name = ComposeOrMark(foundIn, key, pattern, TextArguments.Of((AgreementArguments.Count, count)));
        return new ContentName(name, GenderOf(foundIn, key));
    }

    private string GenderOf(string language, string nameKey)
    {
        var gender = _texts[language].TryGetValue(nameKey + GenderSuffix, out var declared) ? declared.Trim() : null;
        return gender is not null && gender != AgreementArguments.NoGenders && _metadata[language].Genders.Contains(gender)
            ? gender
            : AgreementArguments.Other;
    }

    private CultureInfo CultureOf(string language)
    {
        if (!_cultures.TryGetValue(language, out var culture))
        {
            var metadata = _metadata[language];
            culture = TextCulture.Create(language, metadata.DecimalSeparator, metadata.GroupSeparator);
            _cultures[language] = culture;
        }

        return culture;
    }

    private static string Marked(string key) => $"[[{key}]]";

    private string MissingKey(string key)
    {
        Report(TextDiagnosticKind.MissingKey, Language, key, "no text for the key in any language of the fallback chain", TextSeverity.Error);
        return Marked(key);
    }

    private void Report(TextDiagnosticKind kind, string language, string key, string detail, TextSeverity severity)
    {
        if (_reported.Add((kind, language, key)))
        {
            _diagnostics.Add(new TextDiagnostic(kind, string.Empty, string.Empty, 0, key, detail, BlocksStartup: false, severity));
        }
    }
}
