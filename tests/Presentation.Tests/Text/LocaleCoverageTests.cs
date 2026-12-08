using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Jeffijoe.MessageFormat;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Settlers.Lifecycle;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Coverage and coherence of the base game texts (ADR-0027 «Tests» 1 and 2).</summary>
public class LocaleCoverageTests
{
    private const string Name = "msgid \"resources.firewood.name\"\nmsgstr ";

    private static readonly string[] ShippedLanguages = ["en", "es"];

    [Fact]
    public void TheBaseLocale_IsReadWithoutFormErrorsAndOffersEnglishAndSpanish()
    {
        var data = LocaleData.Base();

        AssertNone(data.FormErrors);
        Assert.Contains(data.All("en"), entry => entry.Key == "language.name");
        Assert.Contains(data.All("es"), entry => entry.Key == "language.name");
    }

    [Fact]
    public void Ca24_SpanishHasEveryEnglishKeyAndEveryGender() => AssertNone(LocaleCoverage.Missing(LocaleData.Base()));

    [Theory]
    [InlineData(DeathCauses.NaturalCauses, "Natural causes", "Causas naturales")]
    [InlineData(DeathCauses.WaterDeprivation, "Thirst", "Sed")]
    [InlineData(DeathCauses.FoodDeprivation, "Hunger", "Hambre")]
    [InlineData(DeathCauses.HeatDeprivation, "Cold", "Frío")]
    public void Ca67_ACauseOfDeath_HasItsTextInEnglishAndSpanish(string cause, string english, string spanish)
    {
        var translated = LocaleData.Base().Translated;
        var key = ReasonKeyOf(cause);

        Assert.Equal(english, Assert.Single(translated["en"], entry => entry.Key == key).Text);
        Assert.Equal(spanish, Assert.Single(translated["es"], entry => entry.Key == key).Text);
    }

    // Read from the type, so that a cause added to the game cannot stay without a text.
    [Fact]
    public void Ca67_EveryCauseOfDeathOfTheGame_HasAText()
    {
        var causes = typeof(DeathCauses).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .ToList();
        var translated = LocaleData.Base().Translated;

        Assert.NotEmpty(causes);
        AssertNone(
        [
            .. ShippedLanguages.SelectMany(language => causes
                .Select(ReasonKeyOf)
                .Where(key => translated[language].All(entry => entry.Key != key))
                .Select(key => $"'{key}' is missing in '{language}'")),
        ]);
    }

    [Fact]
    public void Coherence_TheBaseLanguagesHaveNoHolePluralOrGenderError() =>
        AssertNone(LocaleCoverage.Incoherences(LocaleData.Base()));

    [Fact]
    public void Coherence_TheBaseLanguagesDeclareTheCategoriesTheLibraryReturns() =>
        AssertNone(LocaleCoverage.CategoryMismatches(LocaleData.Base()));

    [Fact]
    public void OnlyLanguageFiles_PassEveryCheck()
    {
        var data = LocaleData.From(string.Empty, string.Empty);

        AssertNone(LocaleCoverage.Missing(data));
        AssertNone(LocaleCoverage.Incoherences(data));
        AssertNone(LocaleCoverage.CategoryMismatches(data));
    }

    [Theory]
    [InlineData("")]
    [InlineData("msgid \"ui.menu.play.button\"\nmsgstr \"\"")]
    [InlineData("#, fuzzy\nmsgid \"ui.menu.play.button\"\nmsgstr \"Jugar\"")]
    public void Ca24_AnAbsentEmptyOrFuzzySpanishText_IsListedWithItsFile(string spanish)
    {
        var data = LocaleData.From("msgid \"ui.menu.play.button\"\nmsgstr \"Play\"", spanish);

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("'ui.menu.play.button'", missing, StringComparison.Ordinal);
        Assert.Contains(spanish.Length == 0 ? "en/test.po" : "es/test.po", missing, StringComparison.Ordinal);
    }

    [Fact]
    public void Ca24_AnEmptyEnglishText_IsListed()
    {
        var data = LocaleData.From("msgid \"ui.menu.play.button\"\nmsgstr \"\"", "msgid \"ui.menu.play.button\"\nmsgstr \"Jugar\"");

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("en/test.po", missing, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\nmsgid \"resources.firewood.name.gender\"\nmsgstr \"\"")]
    public void Ca24_ASpanishNameWithoutGender_IsListed(string gender)
    {
        var data = LocaleData.From(Name + "\"Firewood\"", Name + "\"Leña\"" + gender);

        var missing = Assert.Single(LocaleCoverage.Missing(data));

        Assert.Contains("resources.firewood.name.gender", missing, StringComparison.Ordinal);
        Assert.Contains("es/test.po", missing, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{resource_gender, select, feminine {{resource} agotada} other {{resource} agotado}}")]
    [InlineData("{settler_sex, select, female {{settler} y {resource}} other {{settler} y {resource}}}")]
    public void Coherence_AGenderOrSexSelectOverAnEnglishParameter_IsAccepted(string spanish)
    {
        var data = LocaleData.From(
            "msgid \"alerts.empty.body\"\nmsgstr \"{settler} has no {resource}.\"",
            $"msgid \"alerts.empty.body\"\nmsgstr \"{spanish}\"");

        AssertNone(LocaleCoverage.Incoherences(data));
    }

    [Theory]
    [InlineData("{amount}", TextDiagnosticKind.UnknownParameter)]
    [InlineData("{amount_sex, select, other {x}}", TextDiagnosticKind.ReservedSuffix)]
    [InlineData("{count, plural, few {x} other {y}}", TextDiagnosticKind.UndeclaredPluralCategory)]
    public void Coherence_AHoleOrPluralThatEnglishDoesNotAllow_IsReported(string spanish, TextDiagnosticKind kind)
    {
        var data = LocaleData.From(
            "msgid \"ui.stock.title\"\nmsgstr \"{count}\"",
            $"msgid \"ui.stock.title\"\nmsgstr \"{spanish}\"");

        var incoherences = LocaleCoverage.Incoherences(data);

        Assert.Contains(incoherences, line => line.Contains(kind.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("one few other")]
    [InlineData("other")]
    public void Coherence_CategoriesThatDifferFromTheLibrary_AreReported(string spanishCategories)
    {
        var data = LocaleData.From(string.Empty, string.Empty, spanishCategories);

        var mismatch = Assert.Single(LocaleCoverage.CategoryMismatches(data));

        Assert.Contains("'es'", mismatch, StringComparison.Ordinal);
    }

    private static string ReasonKeyOf(string cause) => $"reasons.lifecycle.{cause}";

    private static void AssertNone(IReadOnlyList<string> problems) =>
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
}

/// <summary>
/// The PO entries of a set of languages, read with the game's own reader, so that empty and '#, fuzzy' texts count
/// as absent exactly as they do for the catalogue (ADR-0027 D3).
/// </summary>
internal sealed class LocaleData
{
    public const string Origin = "base";

    private readonly Dictionary<string, List<TextEntry>> _translated = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<TextEntry>> _untranslated = new(StringComparer.Ordinal);
    private readonly List<string> _formErrors = [];

    public IReadOnlyList<string> FormErrors => _formErrors;

    public IEnumerable<string> Languages => _translated.Keys.Order(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, IReadOnlyList<TextEntry>> Translated =>
        _translated.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<TextEntry>)pair.Value, StringComparer.Ordinal);

    /// <summary>The texts of the base game: the real 'data/locale', never a copy.</summary>
    public static LocaleData Base()
    {
        var data = new LocaleData();
        var root = RepositoryRoot();
        foreach (var folder in Directory.GetDirectories(Path.Combine(root, "data", "locale")).Order(StringComparer.Ordinal))
        {
            var language = Path.GetFileName(folder);
            var reader = new PoReader(Origin, language);
            foreach (var file in Directory.GetFiles(folder, "*.po").Order(StringComparer.Ordinal))
            {
                var shown = Path.GetRelativePath(root, file).Replace('\\', '/');
                data.Add(language, reader.Read(shown, File.ReadAllText(file)));
            }
        }

        return data;
    }

    /// <summary>English and Spanish with their metadata plus the given entries, for boundary cases.</summary>
    public static LocaleData From(string english, string spanish, string spanishCategories = "one other")
    {
        var data = new LocaleData();
        data.AddSource("en", Metadata("English", "none", "one other") + english);
        data.AddSource("es", Metadata("Español", "masculine feminine", spanishCategories) + spanish);
        return data;
    }

    /// <summary>Every entry of a language, translated or not.</summary>
    public IReadOnlyList<TextEntry> All(string language) =>
        [.. _translated.GetValueOrDefault(language, []), .. _untranslated.GetValueOrDefault(language, [])];

    public static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("TheGrass.sln not found above the test binaries.");
    }

    private static string Metadata(string name, string genders, string categories) =>
        $"msgid \"language.name\"\nmsgstr \"{name}\"\n\n" +
        $"msgid \"language.genders\"\nmsgstr \"{genders}\"\n\n" +
        $"msgid \"language.plural_categories\"\nmsgstr \"{categories}\"\n\n" +
        "msgid \"language.decimal_separator\"\nmsgstr \".\"\n\n" +
        "msgid \"language.group_separator\"\nmsgstr \",\"\n\n";

    private void AddSource(string language, string body)
    {
        var header = $"msgid \"\"\nmsgstr \"Language: {language}\\nContent-Type: text/plain; charset=UTF-8\\n\"\n\n";
        Add(language, new PoReader(Origin, language).Read($"{language}/test.po", header + body));
    }

    private void Add(string language, PoReadResult result)
    {
        Append(_translated, language, result.Translated);
        Append(_untranslated, language, result.Untranslated);
        _formErrors.AddRange(result.Errors.Select(error => error.ToString()));
    }

    private static void Append(Dictionary<string, List<TextEntry>> target, string language, IEnumerable<PoEntry> entries)
    {
        if (!target.TryGetValue(language, out var list))
        {
            target[language] = list = [];
        }

        list.AddRange(entries.Select(entry => new TextEntry(entry.Key, entry.Text, entry.Origin, entry.File, entry.Line)));
    }
}

internal static partial class LocaleCoverage
{
    private const string English = "en";

    // The languages the game ships with (CLAUDE.md, «Idioma»): both must be complete.
    private static readonly string[] Shipped = [English, "es"];

    /// <summary>Texts and '.gender' entries that a shipped language lacks, each with the file to look at.</summary>
    public static IReadOnlyList<string> Missing(LocaleData data)
    {
        var translated = data.Translated;
        var required = data.All(English);
        var missing = new List<string>();
        foreach (var language in Shipped)
        {
            var present = translated.GetValueOrDefault(language, []).Select(entry => entry.Key).ToHashSet(StringComparer.Ordinal);
            var written = data.All(language).ToDictionary(entry => entry.Key, StringComparer.Ordinal);
            missing.AddRange(required
                .Where(entry => !present.Contains(entry.Key) && !entry.Key.EndsWith(".gender", StringComparison.Ordinal))
                .Select(entry => $"'{entry.Key}' is missing in '{language}' ({written.GetValueOrDefault(entry.Key, entry).File})"));
        }

        missing.AddRange(Validate(data)
            .Where(diagnostic => diagnostic.Kind == TextDiagnosticKind.MissingGender)
            .Select(diagnostic => diagnostic.Describe()));
        return missing;
    }

    public static IReadOnlyList<string> Incoherences(LocaleData data) =>
        [.. Validate(data).Select(diagnostic => diagnostic.Describe())];

    /// <summary>
    /// Every declared category must be one the library can return, and every category it returns for an everyday count
    /// must be declared. Rarer ones stay optional ('many' in Spanish, ADR-0027 D9 point 4).
    /// </summary>
    public static IReadOnlyList<string> CategoryMismatches(LocaleData data)
    {
        var mismatches = new List<string>();
        foreach (var (code, entries) in data.Translated)
        {
            // Read as written, not through the metadata validator: it drops a language it rejects, which would hide it here.
            var declared = entries.Where(entry => entry.Key == "language.plural_categories")
                .SelectMany(entry => entry.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .ToHashSet(StringComparer.Ordinal);
            var culture = TextCulture.Create(code, '.', ',');
            var everyday = Enumerable.Range(0, 1000).Select(number => (decimal)number).ToList();
            var reachable = CategoriesOf(culture, [.. everyday, 0.5m, 1.5m, 1_000_000m]);
            mismatches.AddRange(declared.Where(category => !reachable.Contains(category))
                .Select(category => $"'{code}' declares '{category}', which the library never returns"));
            mismatches.AddRange(CategoriesOf(culture, everyday).Where(category => !declared.Contains(category))
                .Select(category => $"'{code}' does not declare '{category}', which the library returns"));
        }

        return mismatches;
    }

    private static HashSet<string> CategoriesOf(CultureInfo culture, IEnumerable<decimal> numbers)
    {
        const string Pattern = "{n, plural, zero {zero} one {one} two {two} few {few} many {many} other {other}}";
        var formatter = new MessageFormatter(useCache: true);
        return numbers
            .Select(number => formatter.FormatMessage(Pattern, new Dictionary<string, object?> { ["n"] = number }, culture))
            .ToHashSet(StringComparer.Ordinal);
    }

    private static LanguageMetadataResult Metadata(LocaleData data) =>
        new LanguageMetadataValidator(LocaleData.Origin).Validate(data.Translated);

    private static IEnumerable<TextDiagnostic> Validate(LocaleData data)
    {
        var metadata = Metadata(data);
        var entries = new EntryValidator(LocaleData.Origin, Signatures(data)).Validate(data.Translated, metadata.Languages);
        return metadata.Diagnostics.Concat(entries.Diagnostics);
    }

    // The game has no table of parameter kinds yet, so a '{x_gender}' or '{x_sex}' is taken as delivered when English
    // has the parameter 'x' in that key. Any other reserved name is still reported by the validator.
    private static Dictionary<string, IReadOnlyDictionary<string, ParameterKind>> Signatures(LocaleData data)
    {
        var translated = data.Translated;
        var english = translated.GetValueOrDefault("en", []).ToDictionary(entry => entry.Key, entry => entry.Text, StringComparer.Ordinal);
        var signatures = new Dictionary<string, Dictionary<string, ParameterKind>>(StringComparer.Ordinal);
        foreach (var entry in translated.Values.SelectMany(entries => entries))
        {
            foreach (Match match in DerivedParameter().Matches(entry.Text))
            {
                var stem = match.Groups["stem"].Value;
                if (english.TryGetValue(entry.Key, out var reference) && Regex.IsMatch(reference, $@"\{{\s*{stem}\s*[,}}]"))
                {
                    signatures.TryAdd(entry.Key, new Dictionary<string, ParameterKind>(StringComparer.Ordinal));
                    signatures[entry.Key][stem] = match.Groups["suffix"].Value == "sex" ? ParameterKind.Settler : ParameterKind.Content;
                }
            }
        }

        return signatures.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyDictionary<string, ParameterKind>)pair.Value,
            StringComparer.Ordinal);
    }

    [GeneratedRegex(@"\{\s*(?<stem>[a-z0-9_]+)_(?<suffix>gender|sex)\s*[,}]")]
    private static partial Regex DerivedParameter();
}
