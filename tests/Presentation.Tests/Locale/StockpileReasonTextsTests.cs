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
}
