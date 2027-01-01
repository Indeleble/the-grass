using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>CA-H017a-3: the names and the mark of the selector come from the 'tools.*' keys, in both languages.</summary>
public class ToolSelectorTextsTests
{
    [Theory]
    [InlineData("en", "tools.selector.roads")]
    [InlineData("en", "tools.selector.terrain")]
    [InlineData("en", "tools.selector.pending_plan")]
    [InlineData("es", "tools.selector.roads")]
    [InlineData("es", "tools.selector.terrain")]
    [InlineData("es", "tools.selector.pending_plan")]
    public void EveryKeyOfTheSelector_HasANonEmptyTextInEachLanguage(string language, string key)
    {
        var entries = LocaleData.Base().Translated[language];

        var text = entries.SingleOrDefault(entry => entry.Key == key)?.Text;

        Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
    }

    // CA-H152-2
    [Theory]
    [InlineData("en", "Not available yet")]
    [InlineData("es", "Aún no disponible")]
    public void TheReasonOfASubToolNotMadeYet_IsSaidInEachLanguage(string language, string expected)
    {
        var key = ToolSelector.DisabledReasonOf(SubTool.Terrace);

        var entry = LocaleData.Base().Translated[language].SingleOrDefault(entry => entry.Key == key?.Value);

        Assert.Equal(expected, entry?.Text);
    }
}
