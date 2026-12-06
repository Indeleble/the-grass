using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class EntryValidatorTests
{
    private const string Base = "base";
    private const string Mod = "mod:extra";
    private const string Key = "ui.hud.status";

    private static readonly LanguageMetadata English = Meta("en", ["none"], ["one", "other"]);
    private static readonly LanguageMetadata Spanish = Meta("es", ["masculine", "feminine"], ["one", "other"]);

    private readonly Dictionary<string, IReadOnlyDictionary<string, ParameterKind>> _signatures = [];

    [Fact]
    public void Holes_SubsetOfEnglishParameters_IsValid()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{count} {resource}", Base, "en")],
            [Entry(Key, "{count}", Base, "es")]);

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Holes_ParameterMissingInEnglish_IsAnErrorThatDropsAModEntry()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{count}", Base, "en")],
            [Entry(Key, "{count} {other_name}", Mod, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(TextDiagnosticKind.UnknownParameter, diagnostic.Kind);
        Assert.Equal(Mod, diagnostic.Origin);
        Assert.Equal(Key, diagnostic.Key);
        Assert.Equal("es.po", diagnostic.File);
        Assert.False(result.BlocksStartup);
        Assert.Contains(("es", Key), result.Discarded);
    }

    [Fact]
    public void Holes_ParameterInADeepBranch_IsFound()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{n}", Base, "en")],
            [Entry(Key, "{n, plural, one {{g, select, other {{extra}}}} other {x}}", Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.UnknownParameter && d.Detail.Contains("'g'"));
        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.UnknownParameter && d.Detail.Contains("'extra'"));
        Assert.True(result.BlocksStartup);
    }

    [Fact]
    public void Ca10_ModPluralWithoutOther_IsDroppedAndTheBaseEntryStays()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{n, plural, one {a} other {b}}", Base, "en")],
            [Entry(Key, "{n, plural, one {a}}", Mod, "es"), Entry("ui.hud.other", "ok", Base, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(TextDiagnosticKind.InvalidPattern, diagnostic.Kind);
        Assert.Equal(Mod, diagnostic.Origin);
        Assert.False(result.BlocksStartup);
        Assert.Equal([("es", Key)], result.Discarded);
    }

    [Fact]
    public void Plurals_BranchNotDeclaredByTheLanguage_IsAnError()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{n, plural, one {a} other {b}}", Base, "en")],
            [Entry(Key, "{n, plural, one {a} many {m} other {b}}", Base, "es")]);

        Assert.Equal(TextDiagnosticKind.UndeclaredPluralCategory, Assert.Single(result.Diagnostics).Kind);
    }

    [Fact]
    public void Plurals_ManyIsOptionalWhenDeclared_AndExactNumbersAreAlwaysAllowed()
    {
        var spanishWithMany = Meta("es", ["masculine", "feminine"], ["one", "many", "other"]);

        var result = Validate(
            spanishWithMany,
            [Entry(Key, "{n, plural, one {a} other {b}}", Base, "en")],
            [Entry(Key, "{n, plural, =0 {none} one {a} other {b}}", Base, "es")]);

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Plurals_DuplicateBranchKey_IsAnError()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{n, plural, one {a} other {b}}", Base, "en")],
            [Entry(Key, "{n, plural, one {a} one {c} other {b}}", Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.DuplicateBranch && d.Detail.Contains("'one'"));
    }

    [Fact]
    public void Genders_ValueNotDeclared_IsAnError()
    {
        var result = Validate(
            Spanish,
            [Entry("resources.firewood.name", "Firewood", Base, "en")],
            [Entry("resources.firewood.name", "Leña", Base, "es"), Entry("resources.firewood.name.gender", "neuter", Base, "es")]);

        Assert.Equal(TextDiagnosticKind.InvalidGenderValue, Assert.Single(result.Diagnostics).Kind);
    }

    [Fact]
    public void Genders_EnglishCannotCarryAGender()
    {
        var result = Validate(
            Spanish,
            [Entry("resources.firewood.name", "Firewood", Base, "en"), Entry("resources.firewood.name.gender", "feminine", Base, "en")],
            [Entry("resources.firewood.name", "Leña", Base, "es"), Entry("resources.firewood.name.gender", "feminine", Base, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(TextDiagnosticKind.GenderNotAllowed, diagnostic.Kind);
        Assert.Equal("en.po", diagnostic.File);
    }

    [Fact]
    public void Genders_ContentNameWithoutGender_IsAnErrorOnlyInALanguageWithGenders()
    {
        var result = Validate(
            Spanish,
            [Entry("resources.firewood.name", "Firewood", Base, "en")],
            [Entry("resources.firewood.name", "Leña", Mod, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingGender, diagnostic.Kind);
        Assert.Contains(("es", "resources.firewood.name"), result.Discarded);
    }

    [Fact]
    public void Genders_NamesOutsideContentTablesNeedNoGender()
    {
        var result = Validate(
            Spanish,
            [Entry("ui.hud.name", "Name", Base, "en"), Entry("mods.demo.name", "Demo", Base, "en")],
            [Entry("ui.hud.name", "Nombre", Base, "es"), Entry("mods.demo.name", "Demo", Base, "es")]);

        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Genders_SelectBranchesMustBeDeclaredValuesOrOther()
    {
        _signatures[Key] = Kinds(("resource", ParameterKind.Content));
        var valid = "{resource_gender, select, feminine {{resource} f} masculine {{resource} m} other {{resource} o}}";
        var invalid = "{resource_gender, select, neuter {{resource} n} other {{resource} o}}";
        var english = Entry(Key, "{resource}", Base, "en");

        Assert.Empty(Validate(Spanish, [english], [Entry(Key, valid, Base, "es")]).Diagnostics);
        var result = Validate(Spanish, [english], [Entry(Key, invalid, Base, "es")]);
        Assert.Equal(TextDiagnosticKind.InvalidGenderBranch, Assert.Single(result.Diagnostics).Kind);
    }

    [Fact]
    public void Sex_BranchesMustBeFemaleMaleOrOther()
    {
        _signatures[Key] = Kinds(("settler", ParameterKind.Settler));
        var english = Entry(Key, "{settler}", Base, "en");
        var valid = "{settler_sex, select, female {{settler} f} male {{settler} m} other {{settler} o}}";
        var invalid = "{settler_sex, select, female {{settler} f} neutral {{settler} n} other {{settler} o}}";

        Assert.Empty(Validate(Spanish, [english], [Entry(Key, valid, Base, "es")]).Diagnostics);
        var result = Validate(Spanish, [english], [Entry(Key, invalid, Base, "es")]);
        Assert.Equal(TextDiagnosticKind.InvalidSexBranch, Assert.Single(result.Diagnostics).Kind);
    }

    [Fact]
    public void Sex_SelectWithoutOther_IsAnInvalidPattern()
    {
        _signatures[Key] = Kinds(("settler", ParameterKind.Settler));

        var result = Validate(
            Spanish,
            [Entry(Key, "{settler}", Base, "en")],
            [Entry(Key, "{settler_sex, select, female {a} male {b}}", Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.InvalidPattern);
    }

    [Theory]
    [InlineData("{foo_sex, select, other {x}}")]
    [InlineData("{foo_gender, select, other {x}}")]
    public void ReservedSuffix_ParameterWithoutItsStem_IsAnError(string pattern)
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{count}", Base, "en")],
            [Entry(Key, pattern, Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.ReservedSuffix);
    }

    [Fact]
    public void ReservedSuffix_GenderOfAPlainParameter_IsAHole()
    {
        var result = Validate(
            Spanish,
            [Entry(Key, "{resource}", Base, "en")],
            [Entry(Key, "{resource_gender, select, other {{resource}}}", Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.UnknownParameter && d.Detail.Contains("'resource_gender'"));
    }

    [Fact]
    public void Ca13_SexOfASettlerGroup_IsAHole()
    {
        _signatures[Key] = Kinds(("settlers", ParameterKind.SettlerGroup));

        var result = Validate(
            Spanish,
            [Entry(Key, "{settlers}", Base, "en")],
            [Entry(Key, "{settlers_sex, select, female {a} other {b}}", Base, "es")]);

        Assert.Contains(result.Diagnostics, d => d.Kind == TextDiagnosticKind.UnknownParameter && d.Detail.Contains("'settlers_sex'"));
    }

    [Fact]
    public void EnglishName_MissingForABaseContentEntry_BlocksStartup()
    {
        var result = Validate(
            Spanish,
            [],
            [Entry("resources.firewood.name", "Leña", Base, "es"), Entry("resources.firewood.name.gender", "feminine", Base, "es")]);

        Assert.Equal(TextDiagnosticKind.MissingEnglishName, Assert.Single(result.Diagnostics).Kind);
        Assert.True(result.BlocksStartup);
    }

    [Fact]
    public void EnglishName_MissingForAModEntry_IsAWarningThatKeepsTheEntry()
    {
        var result = Validate(
            Spanish,
            [],
            [Entry("resources.firewood.name", "Leña", Mod, "es"), Entry("resources.firewood.name.gender", "feminine", Mod, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(TextDiagnosticKind.MissingEnglishName, diagnostic.Kind);
        Assert.Equal(TextSeverity.Warning, diagnostic.Severity);
        Assert.False(result.BlocksStartup);
        Assert.Empty(result.Discarded);
    }

    [Fact]
    public void UnbalancedPattern_IsReportedWithFileLineAndKey()
    {
        var result = Validate(Spanish, [Entry(Key, "{n}", Base, "en")], [Entry(Key, "{n", Base, "es")]);

        var diagnostic = Assert.Single(result.Diagnostics, d => d.Kind == TextDiagnosticKind.InvalidPattern);
        Assert.Equal((Key, "es.po", TextSeverity.Error), (diagnostic.Key, diagnostic.File, diagnostic.Severity));
        Assert.True(diagnostic.Line > 0);
    }

    [Fact]
    public void LanguageMetadataEntries_AreNotValidatedAsPatterns()
    {
        var result = Validate(
            Spanish,
            [Entry("language.name", "English", Base, "en")],
            [Entry("language.name", "Español {", Base, "es")]);

        Assert.Empty(result.Diagnostics);
    }

    private EntryValidationResult Validate(LanguageMetadata other, TextEntry[] english, TextEntry[] translated)
    {
        var languages = new Dictionary<string, IReadOnlyList<TextEntry>>
        {
            ["en"] = english,
            [other.Code] = translated,
        };
        return new EntryValidator(Base, _signatures).Validate(languages, [English, other]);
    }

    private static Dictionary<string, ParameterKind> Kinds(params (string Name, ParameterKind Kind)[] kinds) =>
        kinds.ToDictionary(kind => kind.Name, kind => kind.Kind);

    private static int _line;

    private static TextEntry Entry(string key, string text, string origin, string language) =>
        new(key, text, origin, language + ".po", ++_line);

    private static LanguageMetadata Meta(string code, string[] genders, string[] categories) =>
        new(code, code + " name", null, '.', ',', genders, categories);
}
