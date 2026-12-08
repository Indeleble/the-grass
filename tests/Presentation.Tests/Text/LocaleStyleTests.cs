using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>Spelling, forbidden subjects and the form rules of style (specification, rules 5 to 7).</summary>
public class LocaleStyleTests
{
    [Fact]
    public void Ca28_TheEnglishTextsHaveNoAmericanSpelling() =>
        AssertNone(LocaleStyle.AmericanSpellings(LocaleData.Base().All("en")));

    [Theory]
    [InlineData("Choose a color", 1)]
    [InlineData("The CENTER of town", 1)]
    [InlineData("3 meters of gray stone", 2)]
    [InlineData("Choose a colour", 0)]
    [InlineData("A centred, parametered centre", 0)]
    public void Ca28_OnlyWholeAmericanWordsMatch(string text, int matches) =>
        Assert.Equal(matches, LocaleStyle.AmericanSpellings([Entry("ui.a.title", text)]).Count);

    [Fact]
    public void Ca28_AQuotedLiteralInATranslatorNote_DoesNotCount()
    {
        var data = LocaleData.From("#. Godot calls it \"color\".\nmsgid \"ui.a.title\"\nmsgstr \"Colour\"", string.Empty);

        AssertNone(LocaleStyle.AmericanSpellings(data.All("en")));
    }

    [Fact]
    public void Ca16_NoKeyOrTextMentionsOrientation()
    {
        var data = LocaleData.Base();

        AssertNone(LocaleStyle.OrientationMentions(data.Languages.SelectMany(data.All)));
    }

    [Theory]
    [InlineData("ui.settler.orientation", "x")]
    [InlineData("ui.settler.sexual_orientation.label", "x")]
    [InlineData("ui.settler.line", "Orientación: x")]
    [InlineData("ui.settler.line", "Gay")]
    public void Ca16_AKeyOrATextAboutOrientation_IsReported(string key, string text) =>
        Assert.Single(LocaleStyle.OrientationMentions([Entry(key, text)]));

    [Fact]
    public void Ca16_TheSexLine_IsAccepted() =>
        AssertNone(LocaleStyle.OrientationMentions([Entry("ui.settler.sex.label", "Sexo")]));

    [Fact]
    public void Style_TheBaseTextsKeepTheirForm()
    {
        var data = LocaleData.Base();

        AssertNone(LocaleStyle.FormViolations(data.Languages.SelectMany(data.All)));
    }

    [Theory]
    [InlineData("ui.options.title.label", "Opciones Del Juego")]
    [InlineData("ui.options.title.label", "Opciones del Juego")]
    [InlineData("ui.options.reset.button", "Reset.")]
    [InlineData("ui.options.reset.button", "reset")]
    [InlineData("ui.options.reset.button", "{name} Settings")]
    [InlineData("ui.stock.count.label", "{count, plural, one {Item} other {Items.}}")]
    [InlineData("alerts.death.body", "{settler} has died")]
    [InlineData("alerts.death.body", "{count, plural, one {One has died.} other {{count} have died}}")]
    [InlineData("reasons.work.no_tool", "No tool")]
    [InlineData("reasons.work.no_tool", "{settler} has no tool for this job")]
    public void Style_AWrongForm_IsReported(string key, string text) =>
        Assert.NotEmpty(LocaleStyle.FormViolations([Entry(key, text)]));

    [Theory]
    [InlineData("ui.options.title.label", "Opciones del juego")]
    [InlineData("ui.options.language.label", "Language: English")]
    [InlineData("ui.options.reset.button", "Reset…")]
    [InlineData("ui.stock.volume.label", "{count} m³ of SI units")]
    [InlineData("ui.stock.count.label", "{count, plural, one {{count} item} other {{count} items}}")]
    [InlineData("alerts.death.body", "{settler_sex, select, female {{settler} has died.} other {{settler} has died.}}")]
    [InlineData("alerts.death.title", "A death")]
    [InlineData("ui.options.help.tooltip", "Any form is left to text review.")]
    // A cause of death is a short name that the death alert puts inside its own sentence, and rule 6 asks for a
    // full stop only on complete sentences.
    [InlineData("reasons.lifecycle.water_deprivation", "Thirst")]
    public void Style_ARightFormOrOneThatFormCannotDecide_IsAccepted(string key, string text) =>
        AssertNone(LocaleStyle.FormViolations([Entry(key, text)]));

    private static TextEntry Entry(string key, string text) => new(key, text, "base", "test.po", 1);

    private static void AssertNone(IReadOnlyList<string> problems) =>
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
}

internal static partial class LocaleStyle
{
    /// <summary>Only the texts are read, so a literal quoted in a translator's note never counts.</summary>
    public static IReadOnlyList<string> AmericanSpellings(IEnumerable<TextEntry> english)
    {
        var words = WordList("american-spellings.txt");
        return
        [
            .. english.SelectMany(entry => Found(entry.Text, words)
                .Select(word => $"{entry.File}:{entry.Line}: '{entry.Key}' uses the American spelling '{word}'")),
        ];
    }

    public static IReadOnlyList<string> OrientationMentions(IEnumerable<TextEntry> entries)
    {
        var words = WordList("orientation-terms.txt");
        return
        [
            .. entries
                .Where(entry => Found(entry.Key, words).Any() || Found(entry.Text, words).Any())
                .Select(entry => $"{entry.File}:{entry.Line}: '{entry.Key}' mentions sexual orientation"),
        ];
    }

    /// <summary>
    /// Rule 6, only where the form decides: labels and buttons carry one initial capital and no final full stop;
    /// the sentences of alerts and reasons end with one (the causes of death are not sentences). Everything else is
    /// left to text review.
    /// </summary>
    public static IReadOnlyList<string> FormViolations(IEnumerable<TextEntry> entries)
    {
        var properNouns = WordList("capitalised-words.txt").ToHashSet(StringComparer.Ordinal);
        var violations = new List<string>();
        foreach (var entry in entries.Where(entry => entry.Text.Length > 0))
        {
            var problems = Variants(entry.Text).SelectMany(shown => ProblemsOf(entry.Key, shown.Trim(), properNouns));
            violations.AddRange(problems.Distinct().Select(problem => $"{entry.File}:{entry.Line}: '{entry.Key}' {problem}"));
        }

        return violations;
    }

    private static IEnumerable<string> ProblemsOf(string key, string shown, HashSet<string> properNouns)
    {
        if (IsLabelOrButton(key))
        {
            return LabelProblems(shown, properNouns);
        }

        return IsSentence(key) && !SentenceEnd().IsMatch(shown) ? ["is a sentence without a final full stop"] : [];
    }

    private static bool IsLabelOrButton(string key) =>
        key.StartsWith("ui.", StringComparison.Ordinal)
        && (key.EndsWith(".label", StringComparison.Ordinal) || key.EndsWith(".button", StringComparison.Ordinal));

    // 'reasons.lifecycle.*' holds the names of the causes of death, not sentences: the death alert takes one as a
    // parameter of its own sentence.
    private static bool IsSentence(string key) =>
        (key.StartsWith("reasons.", StringComparison.Ordinal) && !key.StartsWith("reasons.lifecycle.", StringComparison.Ordinal))
        || (key.StartsWith("alerts.", StringComparison.Ordinal) && key.EndsWith(".body", StringComparison.Ordinal));

    private static IEnumerable<string> LabelProblems(string shown, HashSet<string> properNouns)
    {
        if (shown.EndsWith('.'))
        {
            yield return "ends with a full stop";
        }

        var start = shown.TakeWhile(character => !char.IsLetterOrDigit(character)).Count();
        if (start < shown.Length && char.IsLower(shown[start]))
        {
            yield return "does not start with a capital";
        }

        // A capital followed by a lower-case letter is a capitalised word; 'SI' or 'A' are not.
        foreach (var word in Word().Matches(shown).Where(match => match.Index > start).Select(match => match.Value))
        {
            if (char.IsUpper(word[0]) && word.Any(char.IsLower) && !properNouns.Contains(word))
            {
                yield return $"capitalises '{word}'";
            }
        }
    }

    // Every text a pattern can show: each branch of a plural or select, and a digit in place of any other hole.
    private static IEnumerable<string> Variants(string pattern)
    {
        var open = pattern.IndexOf('{', StringComparison.Ordinal);
        var close = open < 0 ? -1 : ClosingBrace(pattern, open);
        if (close < 0)
        {
            return [pattern];
        }

        var branches = Blocks(pattern[(open + 1)..close]).ToList();
        IEnumerable<string> shown = branches.Count > 0 ? branches : ["0"];
        return shown.SelectMany(text => Variants(pattern[..open] + text + pattern[(close + 1)..]));
    }

    private static IEnumerable<string> Blocks(string body)
    {
        for (var open = body.IndexOf('{', StringComparison.Ordinal); open >= 0; open = body.IndexOf('{', open + 1))
        {
            var close = ClosingBrace(body, open);
            if (close < 0)
            {
                yield break;
            }

            yield return body[(open + 1)..close];
            open = close;
        }
    }

    private static int ClosingBrace(string text, int open)
    {
        var depth = 0;
        for (var index = open; index < text.Length; index++)
        {
            depth += text[index] switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth == 0)
            {
                return index;
            }
        }

        return -1;
    }

    private static IEnumerable<string> Found(string text, IEnumerable<string> words) => words.Where(word =>
        Regex.IsMatch(text, $@"(?<!\p{{L}}){Regex.Escape(word)}(?!\p{{L}})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

    // The lists are read from the source tree: they grow without touching the tests.
    private static string[] WordList(string name) =>
    [
        .. File.ReadAllLines(Path.Combine(LocaleData.RepositoryRoot(), "tests", "Presentation.Tests", "Text", "Fixtures", name))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && line[0] != '#'),
    ];

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"[.?!][”»')]*$")]
    private static partial Regex SentenceEnd();
}
