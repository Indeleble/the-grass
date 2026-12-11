using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Text;

/// <summary>A malformed English pattern is a diagnostic, never an exception (story textos-traducibles 025).</summary>
public class MalformedEnglishPatternTests
{
    private const string Base = "base";
    private const string Mod = "mod:extra";
    private const string Key = "ui.hud.status";
    private const string OtherKey = "ui.hud.other";

    private static readonly LanguageMetadata English = new("en", "English", null, '.', ',', ["none"], ["one", "other"]);
    private static readonly LanguageMetadata Spanish = new("es", "Spanish", null, '.', ',', ["masculine", "feminine"], ["one", "other"]);

    public static TheoryData<string> MalformedPatterns => new()
    {
        "{n",
        "n}",
        "{n, plural, one {a} other {b}",
        "{n, plural, one {a",
        "{",
        "{}",
        "{n,",
        "{n, plural, }",
        "{n, select, other}",
        "{n, plural, one a other b}",
    };

    [Theory]
    [MemberData(nameof(MalformedPatterns))]
    public void CaT025_1_KeyOnlyAModHas_IsDroppedWithADiagnosticAndTheRestStay(string pattern)
    {
        var broken = new TextEntry(Key, pattern, Mod, "en.po", 7);
        var good = new TextEntry(OtherKey, "ok", Mod, "en.po", 8);

        var result = Validate([broken, good], []);

        Assert.All(result.Diagnostics, diagnostic =>
        {
            Assert.Equal(TextDiagnosticKind.InvalidPattern, diagnostic.Kind);
            Assert.Equal((Mod, "en.po", 7, Key), (diagnostic.Origin, diagnostic.File, diagnostic.Line, diagnostic.Key));
        });
        Assert.NotEmpty(result.Diagnostics);
        Assert.False(result.BlocksStartup);
        Assert.Equal([("en", Key)], result.Discarded);
        Assert.Equal([good], result.Accepted["en"]);
    }

    [Theory]
    [MemberData(nameof(MalformedPatterns))]
    public void CaT025_2_ModRewriteOfABaseKey_IsDroppedAndTheBaseEntryStays(string pattern)
    {
        var original = new TextEntry(Key, "{count}", Base, "en.po", 1);
        var rewrite = new TextEntry(Key, pattern, Mod, "en.po", 2);

        var result = Validate([original, rewrite], []);

        Assert.NotEmpty(result.Diagnostics);
        Assert.All(result.Diagnostics, diagnostic => Assert.Equal(Mod, diagnostic.Origin));
        Assert.False(result.BlocksStartup);
        Assert.Equal([original], result.Accepted["en"]);
    }

    [Theory]
    [MemberData(nameof(MalformedPatterns))]
    public void CaT025_3_BaseGamePattern_BlocksTheStartWithADiagnostic(string pattern)
    {
        var result = Validate([new TextEntry(Key, pattern, Base, "en.po", 3)], []);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Kind == TextDiagnosticKind.InvalidPattern);
        Assert.True(result.BlocksStartup);
    }

    [Theory]
    [MemberData(nameof(MalformedPatterns))]
    public void CaT025_4_TranslationOfAnUnreadableEnglish_IsNotBlamedForItsParameters(string pattern)
    {
        var translation = new TextEntry(Key, "{count}", Base, "es.po", 4);

        var result = Validate([new TextEntry(Key, pattern, Base, "en.po", 3)], [translation]);

        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Kind == TextDiagnosticKind.UnknownParameter);
        Assert.Equal([translation], result.Accepted["es"]);
    }

    [Fact]
    public void CaT025_4_ModKeyWithAnUnreadableLastRewrite_IsComparedWithTheOneThatStays()
    {
        var kept = new TextEntry(Key, "{count}", Mod, "en.po", 1);
        var broken = new TextEntry(Key, "{count", "mod:later", "en.po", 2);
        var translation = new TextEntry(Key, "{count}", Mod, "es.po", 3);

        var result = Validate([kept, broken], [translation]);

        Assert.Equal([translation], result.Accepted["es"]);
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Key == Key && diagnostic.File == "es.po");
    }

    private static EntryValidationResult Validate(TextEntry[] english, TextEntry[] spanish)
    {
        var languages = new Dictionary<string, IReadOnlyList<TextEntry>> { ["en"] = english, ["es"] = spanish };
        return new EntryValidator(Base, new Dictionary<string, IReadOnlyDictionary<string, ParameterKind>>())
            .Validate(languages, new[] { English, Spanish }.ToList());
    }
}
