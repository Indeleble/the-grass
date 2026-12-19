using System.Linq;
using TheGrass.Presentation.Tests.Text;
using Xunit;

namespace TheGrass.Presentation.Tests.Locale;

/// <summary>CA-H017b-5: every text of the tool panel is a 'tools.*' key in both languages, with plurals where a number shows.</summary>
public class ToolPanelTextsTests
{
    public static TheoryData<string> Keys =>
    [
        "tools.sub.draw", "tools.sub.edit", "tools.sub.path", "tools.sub.footbridge",
        "tools.sub.level", "tools.sub.excavate", "tools.sub.fill", "tools.sub.sloped_plane",
        "tools.sub.terrace", "tools.sub.wall",
        "tools.action.confirm", "tools.action.discard", "tools.action.undo", "tools.action.redo",
        "tools.confirm.problems", "tools.confirm.warnings",
        "tools.disabled.undo", "tools.disabled.redo", "tools.disabled.discard",
        "tools.status.calculating", "tools.status.query_failed",
        "tools.summary.cost.road_work", "tools.summary.cost.road_wood", "tools.summary.cost.other",
        "tools.discard.title", "tools.discard.question", "tools.discard.confirm", "tools.discard.keep",
    ];

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;

            Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
        }
    }

    [Theory]
    [InlineData("tools.confirm.problems")]
    [InlineData("tools.confirm.warnings")]
    public void TheCountsOfTheConfirmButton_UseThePluralForm(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].Single(entry => entry.Key == key).Text;

            Assert.Contains("plural", text, System.StringComparison.Ordinal);
        }
    }
}
