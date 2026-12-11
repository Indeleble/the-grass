using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using TheGrass.Game.Text;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

public class GlyphCoverageCheckerTests
{
    private const int Space = 0x20;
    private const int NoBreakSpace = 0xA0;

    [Fact]
    public void Ca22_ACharacterWithoutGlyph_IsListedWithItsEntry()
    {
        var entry = Entry("Año бы");

        var missing = GlyphCoverageChecker.Missing([Entry("Año"), entry], codePoint => codePoint < 0x400);

        Assert.Equal([new MissingGlyph(0x431, entry), new MissingGlyph(0x44B, entry)], missing);
    }

    [Fact]
    public void Ca22_TheDescription_GivesCharacterCodePointKeyAndLanguage()
    {
        var description = new MissingGlyph(0x4E2D, Entry("中")).Describe("es");

        Assert.Equal("U+4E2D '中' in entry 'ui.test.text' (es)", description);
    }

    [Fact]
    public void ARepeatedCharacter_IsListedOncePerEntry()
    {
        var missing = GlyphCoverageChecker.Missing([Entry("ññ"), Entry("ñ")], _ => false);

        Assert.Equal(2, missing.Count);
    }

    // A character outside the basic plane is one character, not two halves.
    [Fact]
    public void ASurrogatePair_IsOneCodePoint()
    {
        var missing = GlyphCoverageChecker.Missing([Entry("\U0001F33E")], _ => false);

        Assert.Equal(0x1F33E, Assert.Single(missing).CodePoint);
    }

    [Fact]
    public void ControlCharacters_NeedNoGlyph() =>
        Assert.Empty(GlyphCoverageChecker.Missing([Entry("\n\t\r")], _ => false));

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void ANoBreakSpaceWithoutGlyph_IsDrawnAsASpace(bool spaceHasGlyph, int missing) =>
        Assert.Equal(
            missing,
            GlyphCoverageChecker.Missing([Entry(char.ConvertFromUtf32(NoBreakSpace))], codePoint => codePoint == Space && spaceHasGlyph).Count);

    [Fact]
    public void TheCharactersOfBothLanguagesAndTheMarks_AreAskedOneByOne()
    {
        const string Boundaries = "ñÑ¿¡«»“”·áüç⟦⟧";

        var missing = GlyphCoverageChecker.Missing([Entry(Boundaries)], _ => false);

        Assert.Equal(Boundaries.Select(character => (int)character), missing.Select(glyph => glyph.CodePoint));
    }

    // The typeface itself needs the engine (story 019 records that run); this keeps the real lists inside the
    // Latin blocks it covers: Basic Latin, Latin-1 Supplement and Latin Extended-A.
    [Theory]
    [InlineData("female_names")]
    [InlineData("male_names")]
    [InlineData("neutral_names")]
    public void Ca22_TheRealNameLists_StayInTheLatinBlocksOfTheTypeface(string list)
    {
        var path = Path.Combine(RepositoryRoot(), "data", "settlers", "lifecycle", "names.jsonc");
        using var document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        var names = document.RootElement.GetProperty(list).EnumerateArray().Select(name => Entry(name.GetString()!)).ToList();

        Assert.NotEmpty(names);
        Assert.Empty(GlyphCoverageChecker.Missing(names, codePoint => codePoint is (>= 0x20 and <= 0x7E) or (>= 0xA0 and <= 0x17F)));
    }

    private static string RepositoryRoot([CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "..", ".."));

    private static TextEntry Entry(string text) => new("ui.test.text", text, "base", "texts.po", 1);
}
