using System;
using System.Linq;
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

    private static TextEntry Entry(string text) => new("ui.test.text", text, "base", "texts.po", 1);
}
