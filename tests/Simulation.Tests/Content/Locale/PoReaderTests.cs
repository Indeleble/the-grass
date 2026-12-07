using System.Linq;
using TheGrass.Content;
using TheGrass.Content.Locale;
using Xunit;

namespace TheGrass.Simulation.Tests.Content.Locale;

public class PoReaderTests
{
    private const string File = "data/locale/es/ui.po";
    private const string Origin = "base";

    private static readonly string[] Header =
    [
        "msgid \"\"",
        "msgstr \"\"",
        "\"Language: es\\n\"",
        "\"Content-Type: text/plain; charset=UTF-8\\n\"",
        "",
    ];

    private static string Po(params string[] lines) => string.Join("\n", lines);

    private static string WithHeader(params string[] lines) => Po([.. Header, .. lines]);

    private static PoReadResult Read(string text, string file = File, string language = "es") =>
        new PoReader(Origin, language).Read(file, text);

    private static ContentError Single(PoReadResult result)
    {
        Assert.Single(result.Errors);
        return result.Errors[0];
    }

    // --- Accepted form ---

    [Fact]
    public void Read_ValidFile_ReturnsOneEntryPerMsgidWithKeyTextOriginFileAndLine()
    {
        var result = Read(WithHeader(
            "# Note for the translator",
            "#. Extracted note",
            "msgid \"ui.menu.start\"",
            "msgstr \"Empezar\"",
            "",
            "msgid \"ui.menu.quit\"",
            "msgstr \"Salir\""));

        Assert.False(result.HasErrors);
        Assert.Equal(
            [new PoEntry("ui.menu.start", "Empezar", Origin, File, 8), new PoEntry("ui.menu.quit", "Salir", Origin, File, 11)],
            result.Translated);
        Assert.Empty(result.Untranslated);
    }

    [Fact]
    public void Read_MultiLineMsgstr_JoinsTheContinuationLines()
    {
        var result = Read(WithHeader(
            "msgid \"ui.help\"",
            "msgstr \"\"",
            "\"First line\\n\"",
            "\"second \\\"quoted\\\" line\""));

        Assert.False(result.HasErrors);
        Assert.Equal("First line\nsecond \"quoted\" line", result.Translated.Single().Text);
    }

    [Fact]
    public void Read_SingleSegmentKeyAndDigitsAndUnderscores_AreAccepted()
    {
        var result = Read(WithHeader(
            "msgid \"title\"", "msgstr \"A\"", "",
            "msgid \"ui.slot_2.name\"", "msgstr \"B\""));

        Assert.False(result.HasErrors);
        Assert.Equal(["title", "ui.slot_2.name"], result.Translated.Select(e => e.Key));
    }

    [Fact]
    public void Read_OnlyHeader_ReturnsNothingAndNoErrors()
    {
        var result = Read(Po(Header));

        Assert.False(result.HasErrors);
        Assert.Empty(result.Translated);
        Assert.Empty(result.Untranslated);
    }

    [Fact]
    public void Read_WindowsLineEndings_AreAccepted()
    {
        var result = Read(WithHeader("msgid \"a.b\"", "msgstr \"X\"").Replace("\n", "\r\n"));

        Assert.False(result.HasErrors);
        Assert.Equal("X", result.Translated.Single().Text);
    }

    // --- Untranslated ---

    [Fact]
    public void Read_EmptyMsgstr_IsUntranslated()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr \"\""));

        Assert.False(result.HasErrors);
        Assert.Empty(result.Translated);
        Assert.Equal("ui.a", result.Untranslated.Single().Key);
    }

    [Fact]
    public void Read_FuzzyFlag_IsUntranslatedEvenWithText()
    {
        var result = Read(WithHeader("#, fuzzy", "msgid \"ui.a\"", "msgstr \"Old text\""));

        Assert.False(result.HasErrors);
        Assert.Empty(result.Translated);
        Assert.Equal("Old text", result.Untranslated.Single().Text);
    }

    [Fact]
    public void Read_OtherFlagsDoNotMakeAnEntryUntranslated()
    {
        var result = Read(WithHeader("#, c-format", "msgid \"ui.a\"", "msgstr \"Text\""));

        Assert.False(result.HasErrors);
        Assert.Single(result.Translated);
    }

    // --- Rejections ---

    [Fact]
    public void Read_MsgidPlural_IsAnErrorWithLineAndKey()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgid_plural \"ui.as\"", "msgstr[0] \"x\""));

        Assert.Contains(result.Errors, e => e.Key == "ui.a" && e.Line == 7 && e.Reason.Contains("msgid_plural"));
        Assert.Empty(result.Translated);
    }

    [Theory]
    [InlineData("msgstr[0] \"x\"", 2)]
    [InlineData("msgstr \"x\"", 1)]
    [InlineData("", 2)]
    public void Read_MultiLineMsgidPlural_ErrorsCiteTheMsgidKey(string ending, int errorCount)
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgid_plural \"\"", "\"ui.as\"", ending));

        Assert.Equal(errorCount, result.Errors.Count);
        Assert.All(result.Errors, e => Assert.Equal("ui.a", e.Key));
    }

    [Fact]
    public void Read_MsgstrIndex_IsAnError()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr[0] \"x\""));

        Assert.Contains(result.Errors, e => e.Key == "ui.a" && e.Line == 7 && e.Reason.Contains("msgstr[n]"));
    }

    [Fact]
    public void Read_Msgctxt_IsAnErrorWithTheKeyOfItsEntry()
    {
        var result = Read(WithHeader("msgctxt \"menu\"", "msgid \"ui.a\"", "msgstr \"x\""));

        var error = Single(result);
        Assert.Equal("ui.a", error.Key);
        Assert.Equal(6, error.Line);
        Assert.Contains("msgctxt", error.Reason);
    }

    [Fact]
    public void Read_MoFile_IsAnErrorAndNothingIsRead()
    {
        var result = Read("binary", "data/locale/es/ui.mo");

        var error = Single(result);
        Assert.Equal("data/locale/es/ui.mo", error.File);
        Assert.Contains(".mo", error.Reason);
        Assert.Empty(result.Translated);
    }

    [Theory]
    [InlineData("")]
    [InlineData("msgid \"ui.a\"\nmsgstr \"x\"")]
    public void Read_NoHeader_IsAnError(string text)
    {
        var result = Read(text);

        Assert.Contains(result.Errors, e => e.Line == 1 && e.Reason.Contains("header"));
    }

    [Fact]
    public void Read_LanguageDifferentFromTheFolder_IsAnError()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr \"x\""), language: "en");

        var error = Single(result);
        Assert.Equal("Language", error.Key);
        Assert.Equal(1, error.Line);
        Assert.Contains("'es'", error.Reason);
        Assert.Contains("'en'", error.Reason);
    }

    [Fact]
    public void Read_CharsetNotUtf8_IsAnError()
    {
        var result = Read(Po(
            "msgid \"\"", "msgstr \"\"", "\"Language: es\\n\"", "\"Content-Type: text/plain; charset=ISO-8859-1\\n\""));

        var error = Single(result);
        Assert.Equal("Content-Type", error.Key);
        Assert.Contains("UTF-8", error.Reason);
    }

    [Theory]
    [InlineData("Ui.Title")]
    [InlineData("ui..title")]
    [InlineData("ui.")]
    [InlineData("ui title")]
    [InlineData("ui.títle")]
    [InlineData("")]
    public void Read_KeyOutsideTheShape_IsAnError(string key)
    {
        var result = Read(WithHeader($"msgid \"{key}\"", "msgstr \"x\""));

        Assert.Contains(result.Errors, e => e.Key == key && e.Line == 6);
        Assert.Empty(result.Translated);
    }

    [Fact]
    public void Read_RepeatedKeyInTheSameFile_IsAnErrorAtTheSecondLine()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr \"x\"", "", "msgid \"ui.a\"", "msgstr \"y\""));

        var error = Single(result);
        Assert.Equal("ui.a", error.Key);
        Assert.Equal(9, error.Line);
        Assert.Single(result.Translated);
    }

    [Fact]
    public void Read_RepeatedKeyInTwoFilesOfTheSameOrigin_IsAnError()
    {
        var reader = new PoReader(Origin, "es");
        var text = WithHeader("msgid \"ui.a\"", "msgstr \"x\"");

        reader.Read("data/locale/es/ui.po", text);
        var second = reader.Read("data/locale/es/resources.po", text);

        var error = Single(second);
        Assert.Equal("data/locale/es/resources.po", error.File);
        Assert.Equal("ui.a", error.Key);
    }

    [Fact]
    public void Read_SameKeyInTwoOrigins_IsNotAnError()
    {
        var text = WithHeader("msgid \"ui.a\"", "msgstr \"x\"");

        new PoReader("base", "es").Read(File, text);
        var modResult = new PoReader("mod", "es").Read(File, text);

        Assert.False(modResult.HasErrors);
    }

    [Theory]
    [InlineData("# This one is fuzzy")]
    [InlineData("#. FUZZY translation")]
    public void Read_NormalCommentWithFuzzy_IsAnError(string comment)
    {
        var result = Read(WithHeader(comment, "msgid \"ui.a\"", "msgstr \"x\""));

        var error = Single(result);
        Assert.Equal(6, error.Line);
        Assert.Equal("ui.a", error.Key);
        Assert.Contains("fuzzy", error.Reason);
    }

    // --- Comment lines written by msgmerge and Poedit ---

    [Theory]
    [InlineData("#~ msgid \"ui.old\"")]
    [InlineData("#~ msgstr \"Old\"")]
    [InlineData("#~| msgid \"ui.older\"")]
    [InlineData("#| msgid \"ui.previous fuzzy\"")]
    [InlineData("#| msgctxt \"previous\"")]
    public void Read_ObsoleteOrPreviousTextLine_IsIgnored(string line)
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr \"x\"", "", line, "", "msgid \"ui.b\"", "msgstr \"y\""));

        Assert.False(result.HasErrors);
        Assert.Equal(["ui.a", "ui.b"], result.Translated.Select(entry => entry.Key));
        Assert.Empty(result.Untranslated);
    }

    [Fact]
    public void Read_ObsoleteBlock_DoesNotCountAsAnEntryNorAsARepeatedKey()
    {
        var result = Read(WithHeader(
            "msgid \"ui.a\"",
            "msgstr \"x\"",
            "",
            "#~ msgid \"ui.a\"",
            "#~ msgstr \"Old\"",
            "",
            "#~ msgid \"ui.gone\"",
            "#~ msgstr \"\""));

        Assert.False(result.HasErrors);
        Assert.Equal("ui.a", result.Translated.Single().Key);
        Assert.Empty(result.Untranslated);
    }

    [Fact]
    public void Read_ObsoleteLineRightAfterAnEntry_KeepsTheEntry()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgstr \"x\"", "#~ msgid \"ui.gone\"", "#~ msgstr \"y\""));

        Assert.False(result.HasErrors);
        Assert.Equal(new PoEntry("ui.a", "x", Origin, File, 6), result.Translated.Single());
    }

    [Fact]
    public void Read_ReferenceComment_IsIgnored()
    {
        var result = Read(WithHeader("#: src/menu.cs:12", "msgid \"ui.a\"", "msgstr \"x\""));

        Assert.False(result.HasErrors);
        Assert.Equal("ui.a", result.Translated.Single().Key);
    }

    [Fact]
    public void Read_BlockOfOnlyComments_IsNotAnError()
    {
        var result = Read(WithHeader("# Section: menu", "#. Note", "#: ref", "", "msgid \"ui.a\"", "msgstr \"x\""));

        Assert.False(result.HasErrors);
        Assert.Equal("ui.a", result.Translated.Single().Key);
    }

    [Fact]
    public void Read_FuzzyEntryAfterAPreviousTextLine_IsStillUntranslated()
    {
        var result = Read(WithHeader(
            "#, fuzzy",
            "#| msgid \"ui.a.old\"",
            "msgid \"ui.a\"",
            "msgstr \"Text\""));

        Assert.False(result.HasErrors);
        Assert.Empty(result.Translated);
        Assert.Equal("ui.a", result.Untranslated.Single().Key);
    }

    [Theory]
    [InlineData("msgid \"ui.a\"\nmsgstr \"unclosed")]
    [InlineData("msgid ui.a\nmsgstr \"x\"")]
    [InlineData("msgstr \"x\"")]
    [InlineData("msgid \"ui.a\"")]
    [InlineData("msgid \"ui.a\"\nmsgstr \"bad \\q escape\"")]
    [InlineData("\"floating text\"")]
    public void Read_BrokenSyntax_IsAnError(string body)
    {
        var result = Read(WithHeader(body));

        Assert.True(result.HasErrors);
        Assert.All(result.Errors, e => Assert.Equal(File, e.File));
        Assert.Empty(result.Translated);
    }

    [Fact]
    public void Read_AnErrorDoesNotStopTheRest()
    {
        var result = Read(WithHeader(
            "msgid \"Bad.Key\"", "msgstr \"x\"", "",
            "msgid \"ui.a\"", "msgid_plural \"ui.as\"", "msgstr[0] \"y\"", "",
            "msgid \"ui.good\"", "msgstr \"Fine\""));

        Assert.Equal("ui.good", result.Translated.Single().Key);
        Assert.True(result.Errors.Count >= 2);
    }

    // --- CA-25: technical errors are fixed English text ---

    [Fact]
    public void Read_ErrorsAreFixedEnglishWithSingleQuotes_AndPrintAsFileLineKeyReason()
    {
        var result = Read(WithHeader("msgid \"ui.a\"", "msgid_plural \"x\""));

        var error = result.Errors[0];
        Assert.StartsWith($"{File}:7 [ui.a] ", error.ToString());
        Assert.Contains("'msgid_plural'", error.Reason);
        Assert.DoesNotContain('"', error.Reason);
    }

    [Fact]
    public void PoEntry_HasNoDefaultThatLooksValid_AnEntryIsNeverBuiltWithAnEmptyKey()
    {
        var result = Read(WithHeader("msgid \"\"", "msgstr \"x\""));

        Assert.All(result.Translated.Concat(result.Untranslated), e => Assert.NotEmpty(e.Key));
    }
}
