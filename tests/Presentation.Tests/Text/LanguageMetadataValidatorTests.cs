using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class LanguageMetadataValidatorTests
{
    private const string Base = "base";
    private const string Mod = "mod:extra";

    private readonly LanguageMetadataValidator _validator = new(Base);

    [Fact]
    public void ValidLanguage_IsOfferedWithItsMetadata()
    {
        var result = Validate(Language("es", Base, ("language.fallback", "en")), Language("en", Base));

        Assert.Empty(result.Diagnostics);
        Assert.False(result.BlocksStartup);
        var es = result.Languages.Single(language => language.Code == "es");
        Assert.True(es.IsValid);
        Assert.Equal("es name", es.Name);
        Assert.Equal("en", es.Fallback);
        Assert.Equal(',', es.GroupSeparator);
        Assert.Equal('.', es.DecimalSeparator);
        Assert.Equal(["masculine", "feminine"], es.Genders);
        Assert.Equal(["one", "other"], es.PluralCategories);
        Assert.Null(result.Languages.Single(language => language.Code == "en").Fallback);
    }

    [Fact]
    public void DefaultMetadata_IsNotAValidLanguage()
    {
        Assert.False(default(LanguageMetadata).IsValid);
    }

    [Fact]
    public void Ca07_CycleOfTwoBaseLanguages_BlocksStartupAndNamesTheCycle()
    {
        var result = Validate(
            Language("a", Base, ("language.fallback", "b")),
            Language("b", Base, ("language.fallback", "a")),
            Language("en", Base));

        Assert.True(result.BlocksStartup);
        var diagnostic = Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.FallbackCycle);
        Assert.Contains("a -> b -> a", diagnostic.Detail);
        Assert.Equal("language.fallback", diagnostic.Key);
    }

    [Theory]
    [InlineData("a", "a", "a -> a")]
    [InlineData("a", "b", "a -> b -> c -> a")]
    public void Cycle_OfLengthOneOrThree_IsDetected(string first, string second, string expected)
    {
        var entries = first == second
            ? new[] { Language("a", Base, ("language.fallback", "a")) }
            : [
                Language("a", Base, ("language.fallback", "b")),
                Language("b", Base, ("language.fallback", "c")),
                Language("c", Base, ("language.fallback", "a")),
            ];

        var result = Validate(entries);

        Assert.True(result.BlocksStartup);
        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.FallbackCycle && d.Detail.Contains(expected));
    }

    [Fact]
    public void FallbackToEnglish_IsNotACycle()
    {
        var result = Validate(Language("en", Base), Language("es", Base, ("language.fallback", "en")));

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Ca33_ModCycle_IgnoresTheModFallbackAndKeepsBaseLanguages()
    {
        var result = Validate(
            Language("en", Base),
            Language("es", Base, ("language.fallback", "en")),
            Language("xx", Mod, ("language.fallback", "yy")),
            Language("yy", Mod, ("language.fallback", "xx")));

        Assert.False(result.BlocksStartup);
        Assert.Contains(result.Languages, language => language.Code == "es" && language.Fallback == "en");
        Assert.Contains(result.Languages, language => language.Code == "en");
        Assert.All(["xx", "yy"], code =>
            Assert.Null(result.Languages.Single(language => language.Code == code).Fallback));
        var diagnostics = result.Diagnostics.Where(d => d.Kind == TextDiagnosticKind.FallbackCycle).ToList();
        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, d => Assert.Equal(Mod, d.Origin));
    }

    [Fact]
    public void ModClosingACycleWithABaseLanguage_LosesOnlyItsOwnFallback()
    {
        var result = Validate(
            Language("a", Base, ("language.fallback", "m")),
            Language("m", Mod, ("language.fallback", "a")),
            Language("en", Base));

        Assert.False(result.BlocksStartup);
        Assert.Equal("m", result.Languages.Single(language => language.Code == "a").Fallback);
        Assert.Null(result.Languages.Single(language => language.Code == "m").Fallback);
    }

    [Fact]
    public void FallbackNotInstalled_InBaseGame_BlocksStartup()
    {
        var result = Validate(Language("es", Base, ("language.fallback", "zz")), Language("en", Base));

        Assert.True(result.BlocksStartup);
        Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.FallbackNotInstalled);
    }

    [Fact]
    public void FallbackNotInstalled_InAMod_IsIgnoredWithoutBlocking()
    {
        var result = Validate(Language("xx", Mod, ("language.fallback", "zz")), Language("en", Base));

        Assert.False(result.BlocksStartup);
        Assert.Null(result.Languages.Single(language => language.Code == "xx").Fallback);
        Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.FallbackNotInstalled && d.Origin == Mod);
    }

    [Fact]
    public void EmptyFallback_IsAnErrorDistinctFromAbsent()
    {
        var result = Validate(Language("xx", Mod, ("language.fallback", "")), Language("en", Base));

        Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.EmptyFallback);
        Assert.Null(result.Languages.Single(language => language.Code == "xx").Fallback);
    }

    [Theory]
    [InlineData("language.name", "", TextDiagnosticKind.MissingName)]
    [InlineData("language.decimal_separator", "", TextDiagnosticKind.InvalidDecimalSeparator)]
    [InlineData("language.decimal_separator", ".,", TextDiagnosticKind.InvalidDecimalSeparator)]
    [InlineData("language.group_separator", "", TextDiagnosticKind.InvalidGroupSeparator)]
    [InlineData("language.group_separator", "'' ", TextDiagnosticKind.InvalidGroupSeparator)]
    [InlineData("language.group_separator", ".", TextDiagnosticKind.EqualSeparators)]
    [InlineData("language.genders", "", TextDiagnosticKind.InvalidGenders)]
    [InlineData("language.genders", "Feminine", TextDiagnosticKind.InvalidGenders)]
    [InlineData("language.genders", "femenino!", TextDiagnosticKind.InvalidGenders)]
    [InlineData("language.genders", "féminin", TextDiagnosticKind.InvalidGenders)]
    [InlineData("language.plural_categories", "", TextDiagnosticKind.InvalidPluralCategories)]
    [InlineData("language.plural_categories", "one", TextDiagnosticKind.InvalidPluralCategories)]
    [InlineData("language.plural_categories", "one other lots", TextDiagnosticKind.InvalidPluralCategories)]
    [InlineData("language.plural_categories", "one two", TextDiagnosticKind.InvalidPluralCategories)]
    public void InvalidModMetadata_DropsTheLanguageWithAFileLineAndKey(string key, string value, TextDiagnosticKind kind)
    {
        var result = Validate(Language("xx", Mod, (key, value)), Language("en", Base));

        Assert.DoesNotContain(result.Languages, language => language.Code == "xx");
        Assert.False(result.BlocksStartup);
        var diagnostic = Assert.Single(result.Diagnostics, d => d.Kind == kind);
        Assert.Equal(key, diagnostic.Key);
        Assert.Equal("xx/language.po", diagnostic.File);
        Assert.True(diagnostic.Line > 0);
    }

    [Fact]
    public void MissingName_IsReportedEvenWithoutTheEntry()
    {
        var entries = Language("xx", Mod).Where(entry => entry.Key != "language.name").ToList();

        var result = _validator.Validate(new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["xx"] = entries,
            ["en"] = Language("en", Base),
        });

        Assert.DoesNotContain(result.Languages, language => language.Code == "xx");
        Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.MissingName && d.Key == "language.name");
    }

    [Fact]
    public void InvalidBaseLanguage_BlocksStartup()
    {
        var result = Validate(Language("en", Base, ("language.name", "")));

        Assert.True(result.BlocksStartup);
    }

    [Theory]
    [InlineData("en", "other")]
    [InlineData("es", "other")]
    [InlineData("es", "many other")]
    [InlineData("en", "few one other")]
    public void EnglishAndSpanish_MustDeclareOneAndOther(string code, string categories)
    {
        var result = Validate(Language(code, Base, ("language.plural_categories", categories)));

        Assert.DoesNotContain(result.Languages, language => language.Code == code);
        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.InvalidPluralCategories);
    }

    [Fact]
    public void SpanishDeclaringManyAlongsideOneAndOther_IsValid()
    {
        var result = Validate(Language("es", Base, ("language.plural_categories", "one many other")));

        Assert.Empty(result.Diagnostics);
    }

    private LanguageMetadataResult Validate(params IReadOnlyList<TextEntry>[] languages)
    {
        var byCode = new Dictionary<string, IReadOnlyList<TextEntry>>();
        foreach (var language in languages)
        {
            byCode[language[0].File.Split('/')[0]] = language;
        }

        return _validator.Validate(byCode);
    }

    // Builds the language.po of one language; each override replaces a default or adds an entry.
    private static List<TextEntry> Language(string code, string origin, params (string Key, string Text)[] overrides)
    {
        var values = new List<(string Key, string Text)>
        {
            ("language.name", code + " name"),
            ("language.genders", code == "en" ? "none" : "masculine feminine"),
            ("language.plural_categories", "one other"),
            ("language.decimal_separator", "."),
            ("language.group_separator", ","),
        };
        foreach (var (key, text) in overrides)
        {
            values.RemoveAll(value => value.Key == key);
            values.Add((key, text));
        }

        return values.Select((value, index) => new TextEntry(value.Key, value.Text, origin, code + "/language.po", index + 1)).ToList();
    }
}
