using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Content;
using TheGrass.Content.Locale;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Content.Locale;

/// <summary>The real language files of the base game and its text parameters (story 011).</summary>
public sealed class BaseLanguageDataTests : IDisposable
{
    private const string Origin = ContentLoader.BaseOrigin;
    private const string Margin = "text_growth_margin_pct";
    private const string DataPath = TextBinding.DataPath;
    private const string SchemaPath = "game/text/text.schema.json";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-text-");

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void BaseLocale_ReadAndValidated_HasNoNoticesNorDiagnostics()
    {
        var locale = ReadBaseLocale();

        var result = Validate(locale);

        Assert.Empty(locale.Notices);
        Assert.Empty(result.Diagnostics);
        Assert.Equal(["en", "es"], result.Languages.Select(language => language.Code));
    }

    [Theory]
    [InlineData("en", "English", "none")]
    [InlineData("es", "Español", "masculine feminine")]
    public void BaseLanguage_Metadata_HasTheApprovedValues(string code, string name, string genders)
    {
        var language = MetadataOf(code);

        Assert.Equal(name, language.Name);
        Assert.Equal(genders.Split(' '), language.Genders);
        Assert.Equal(["one", "other"], language.PluralCategories);
        Assert.Equal('.', language.DecimalSeparator);
        Assert.Equal(',', language.GroupSeparator);
        Assert.Null(language.Fallback);
    }

    // CA-17 (data): both languages write a number the same way.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void BaseLanguage_ComposedNumber_UsesCommaForGroupsAndPointForDecimals(string code)
    {
        var language = MetadataOf(code);
        var culture = TextCulture.Create(code, language.DecimalSeparator, language.GroupSeparator);

        var composed = new MessageComposer().TryCompose(
            "{amount, number}", TextArguments.Of(("amount", 1234.5m)), culture, out var text, out var error);

        Assert.True(composed, error);
        Assert.Equal("1,234.5", text);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("40")]
    [InlineData("200")]
    public void TextSchema_MarginWithinRange_IsAccepted(string written)
    {
        var content = LoadMargin(written);

        Assert.NotEmpty(content.Tables);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("201")]
    [InlineData("40.5")]
    [InlineData("\"40\"")]
    public void TextSchema_MarginOutOfRangeOrNotAnInteger_IsRejectedByName(string written)
    {
        var failure = Assert.Throws<ContentLoadException>(() => LoadMargin(written));

        var error = Assert.Single(failure.Errors);
        Assert.Equal((DataPath, Margin), (error.File, error.Key));
    }

    [Fact]
    public void TextBinding_Names_AreTheEnglishOnes()
    {
        Assert.Equal("text", TextBinding.Name);
        Assert.Equal("game/text/text.jsonc", TextBinding.DataPath);
    }

    // The initial value of the specification, read from the real data/ of the base game.
    [Fact]
    public void BaseData_TextGrowthMargin_IsTheInitialOne()
    {
        var content = DataFolderTests.LoadBaseGame();

        Assert.Equal(40, ParametersOf(content).GrowthMarginPct);
    }

    // An integer may be written as '40.0' and the schema accepts it.
    [Theory]
    [InlineData("0", 0)]
    [InlineData("40.0", 40)]
    [InlineData("200", 200)]
    public void TextBinding_WrittenMargin_IsTyped(string written, int expected)
    {
        var content = LoadMargin(written);

        Assert.Equal(expected, ParametersOf(content).GrowthMarginPct);
    }

    // ADR-0007 point 11: presentation data takes part in the content hash.
    [Fact]
    public void TextBinding_ChangedMargin_GivesAnotherContentHash()
    {
        var before = LoadMargin("40").Hash;

        Assert.NotEqual(before, LoadMargin("41").Hash);
    }

    // The margin is data: a guard so that no code writes its initial value down.
    [Fact]
    public void PresentationText_Code_DoesNotContainTheInitialMargin()
    {
        var sources = Directory.GetFiles(
            Path.Combine(DataFolderTests.Find(), "..", "src", "Presentation", "Text"), "*.cs", SearchOption.AllDirectories);

        var offenders = sources.Where(file => File.ReadLines(file).Any(HoldsTheMargin)).Select(Path.GetFileName);

        Assert.NotEmpty(sources);
        Assert.Empty(offenders);
    }

    private static bool HoldsTheMargin(string line) =>
        !line.TrimStart().StartsWith("//", StringComparison.Ordinal) && Regex.IsMatch(line, @"(?<![\w.])40(?![\w.])");

    private static LocaleSet ReadBaseLocale() =>
        LocaleMerger.Merge([new LocaleLayer(Origin, Path.Combine(DataFolderTests.Find(), "locale"))]);

    private static LanguageMetadataResult Validate(LocaleSet locale) =>
        new LanguageMetadataValidator(Origin).Validate(locale.Languages.ToDictionary(
            language => language.Key,
            IReadOnlyList<TextEntry> (language) =>
                [.. language.Value.Select(entry => new TextEntry(entry.Key, entry.Text, entry.Origin, entry.File, entry.Line))],
            StringComparer.Ordinal));

    private static LanguageMetadata MetadataOf(string code) =>
        Assert.Single(Validate(ReadBaseLocale()).Languages, language => language.Code == code);

    private ContentSet LoadMargin(string written)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(DataPath))!);
        File.Copy(Path.Combine(DataFolderTests.Find(), SchemaPath), PathOf(SchemaPath), overwrite: true);
        File.WriteAllText(
            PathOf(DataPath),
            $$"""
            {
              "$schema": "text.schema.json",
              "schema_version": 1,
              "{{Margin}}": {{written}}
            }
            """);
        return new ContentLoader(_folder.FullName, [], [], parameters: [TextBinding.Parameters]).Load();
    }

    private static TextParameters ParametersOf(ContentSet content)
    {
        var table = Assert.IsAssignableFrom<IContentTable<TextParameters>>(content.Tables[TextBinding.Name]);
        return table.Get(table.IdOf(TextBinding.Name));
    }

    private string PathOf(string relative) => Path.Combine(_folder.FullName, relative);
}
