using System;
using System.Linq;
using TheGrass.Presentation.Tests.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Locale;

/// <summary>Why a stockpile cannot be placed, in words. No tool shows it yet.</summary>
public class StockpileReasonTextsTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void TheReasonOfADitch_HasAText(string language)
    {
        var text = LocaleData.Base().Translated[language]
            .SingleOrDefault(entry => entry.Key == "tools.stockpile_reason.ditch_in_footprint")?.Text;

        Assert.False(string.IsNullOrWhiteSpace(text));
    }

    // The reason is that of every obstacle on the ground, so its text has to name the stockpile too.
    [Theory]
    [InlineData("en", "stockpile")]
    [InlineData("es", "acopio")]
    public void TheReasonOfADitchOverSomething_NamesTheStockpile(string language, string stockpile)
    {
        var text = LocaleData.Base().Translated[language]
            .Single(entry => entry.Key == "tools.ditch_reason.ditch_face_occupied").Text;

        Assert.Contains(stockpile, text, StringComparison.Ordinal);
    }
}
