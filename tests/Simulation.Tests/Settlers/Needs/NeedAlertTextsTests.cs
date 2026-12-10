using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using TheGrass.Content.Locale;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>The texts of the needs and of their alerts, as the real data/ has them (story necesidades-013).</summary>
public sealed partial class NeedAlertTextsTests
{
    private static readonly string[] OwnPrefixes =
        ["alerts.settler_shortage.", "alerts.out_of_stock.", "needs.", "reasons.needs."];

    // What a text may be told: how many settlers and which need.
    private static readonly string[] KnownFacts = ["count", "need"];

    // CA-37 and CA-75: the text of the icon over each settler, and the cause when there is no water.
    [Theory]
    [InlineData("needs.water.shortage", "Thirst", "Sed")]
    [InlineData("needs.food.shortage", "Hunger", "Hambre")]
    [InlineData("needs.rest.shortage", "Exhaustion", "Agotamiento")]
    [InlineData("needs.warmth.shortage", "Cold", "Frío")]
    [InlineData("reasons.needs.no_water", "There is no visible water within reach.", "No hay agua visible al alcance.")]
    public void Ca37_TheTextOfAShortage_ComesFromAKey(string key, string english, string spanish)
    {
        Assert.Equal(english, TextOf("en", key));
        Assert.Equal(spanish, TextOf("es", key));
    }

    [Theory]
    [InlineData("alerts.settler_shortage.title")]
    [InlineData("alerts.settler_shortage.body")]
    [InlineData("alerts.out_of_stock.title")]
    [InlineData("alerts.out_of_stock.body")]
    public void Alerts_HaveATitleAndABodyInBothLanguages(string key)
    {
        Assert.NotEmpty(TextOf("en", key));
        Assert.NotEmpty(TextOf("es", key));
    }

    // CA-37: the body is the text that says how many settlers.
    [Theory]
    [InlineData("alerts.settler_shortage.body")]
    [InlineData("alerts.out_of_stock.body")]
    public void Ca37_TheBodyOfAnAlert_CountsTheSettlersAndNamesTheNeed(string key)
    {
        foreach (var language in new[] { "en", "es" })
        {
            var text = TextOf(language, key);

            Assert.Contains("{count, plural,", text, StringComparison.Ordinal);
            Assert.Contains("{need}", text, StringComparison.Ordinal);
        }
    }

    // CA-39: no template predicts, and none takes anything but a number of settlers and a need.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Ca39_NoTextOfTheNeedsPredicts(string language)
    {
        var texts = OwnTexts(language);

        Assert.NotEmpty(texts);
        Assert.DoesNotContain(texts, entry => Prediction().IsMatch(entry.Text));
        Assert.All(
            texts.SelectMany(entry => Parameter().Matches(entry.Text).Select(match => match.Groups["name"].Value)),
            name => Assert.Contains(name, KnownFacts));
    }

    [Theory]
    [InlineData("The food will run out")]
    [InlineData("3 days left")]
    [InlineData("Firewood for 12 days")]
    [InlineData("Thirsty in 5 hours")]
    [InlineData("La comida se acabará")]
    [InlineData("Quedan 3 días")]
    [InlineData("Leña para 12 días")]
    [InlineData("En {count} horas")]
    public void Ca39_APrediction_IsRecognised(string text) => Assert.Matches(Prediction(), text);

    private static string TextOf(string language, string key) =>
        Assert.Single(OwnTexts(language), entry => entry.Key == key).Text;

    private static List<PoEntry> OwnTexts(string language)
    {
        var folder = Path.Combine(DataFolderTests.Find(), "locale", language);
        var reader = new PoReader("base", language);
        return
        [
            .. Directory.GetFiles(folder, "*.po").Order(StringComparer.Ordinal)
                .SelectMany(file => reader.Read(file, File.ReadAllText(file)).Translated)
                .Where(entry => OwnPrefixes.Any(prefix => entry.Key.StartsWith(prefix, StringComparison.Ordinal))),
        ];
    }

    [GeneratedRegex(
        @"\bwill\b|run(s|ning)? out|\bleft\b|remain|\b(in|for) [^.]*\b(days?|hours?)\b"
        + @"|acabar|agotar[áa]|quedan?\b|\b(para|en|dentro de) [^.]*\b(d[íi]as?|horas?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Prediction();

    // A parameter opens a brace and is followed by its closing brace or its kind; a branch of a plural is not one.
    [GeneratedRegex(@"\{\s*(?<name>[a-z0-9_]+)\s*[,}]")]
    private static partial Regex Parameter();
}
