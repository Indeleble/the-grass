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
        // CA-H148-1: why Edit could not do something.
        "tools.edit.two_branch_node", "tools.edit.whole_road", "tools.edit.not_erasable",
        "tools.edit.pending_strokes", "tools.edit.marks_pending", "tools.edit.nothing_there",
        // Story 142: what is marked to be erased, its dialog, discarding it and the marks lost on their own.
        "tools.erase.sections", "tools.erase.length", "tools.erase.junctions",
        "tools.erase.title", "tools.erase.confirm", "tools.erase.cancel",
        "tools.discard_marks.title", "tools.discard_marks.question", "tools.discard_marks.keep",
        "tools.status.lost_marks",
        // Story 157-3: the dialog of demolishing walls, and discarding their marks.
        "tools.demolish.walls", "tools.demolish.title", "tools.demolish.confirm", "tools.demolish.cancel",
        "tools.discard_walls.question",
        // Story 088e2: cancelling the last terrain order, and the costs of a terrain plan.
        "tools.action.cancel_order", "tools.disabled.cancel_order",
        "tools.summary.cost.terraforming_work", "tools.summary.cost.terraforming_cut",
        "tools.summary.cost.terraforming_fill", "tools.summary.cost.terraforming_stone",
        "tools.summary.cost.terraforming_wall",
        "substrates.gravel.name", "substrates.sand.name", "substrates.silt.name", "substrates.clay.name",
        "resources.stone.name", "resources.wood.name",
        // Story 048b: the modes in plan of the panel and what the cursor says of the armed gesture.
        "tools.mode.straight", "tools.mode.curve_tangent", "tools.mode.curve_three_points",
        "tools.gesture.curve_control_point", "tools.gesture.no_point",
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

    // CA-H148-2 and CA-H141-2: a whole road is deleted section by section, and another click picks the section.
    [Theory]
    [InlineData("en", "section", "click")]
    [InlineData("es", "tramo", "clic")]
    public void TheReasonOfAWholeRoad_SaysSectionBySectionAndToClick(string language, string section, string click)
    {
        var data = LocaleData.Base();

        var text = data.Translated[language].SingleOrDefault(entry => entry.Key == "tools.edit.whole_road")?.Text ?? "";

        Assert.Contains(section, text, System.StringComparison.OrdinalIgnoreCase);
        Assert.Contains(click, text, System.StringComparison.OrdinalIgnoreCase);
    }

    // CA-H142-5: with marks there is no drawn plan to lose.
    [Theory]
    [InlineData("en", "plan")]
    [InlineData("es", "plano")]
    public void DiscardingMarks_DoesNotTalkOfThePlan(string language, string plan)
    {
        var texts = LocaleData.Base().Translated[language]
            .Where(entry => entry.Key.StartsWith("tools.discard_marks.", System.StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(texts);
        Assert.All(texts, entry => Assert.DoesNotContain(plan, entry.Text, System.StringComparison.OrdinalIgnoreCase));
    }

    // Story 157-3: the delete key of Edit also marks walls.
    [Theory]
    [InlineData("en", "wall")]
    [InlineData("es", "muro")]
    public void TheReasonOfNothingThere_AlsoSpeaksOfWalls(string language, string wall)
    {
        var data = LocaleData.Base();

        var text = data.Translated[language].SingleOrDefault(entry => entry.Key == "tools.edit.nothing_there")?.Text ?? "";

        Assert.Contains(wall, text, System.StringComparison.OrdinalIgnoreCase);
    }

    // Story 088e2: one reason for the grey button, the same whatever the cause.
    [Theory]
    [InlineData("es", "No hay ningún encargo de terreno que se pueda cancelar ahora")]
    [InlineData("en", "There is no terrain order that can be cancelled now")]
    public void TheReasonOfTheGreyCancelButton_IsTheAgreedOne(string language, string expected)
    {
        var data = LocaleData.Base();

        var text = data.Translated[language].SingleOrDefault(entry => entry.Key == "tools.disabled.cancel_order")?.Text;

        Assert.Equal(expected, text);
    }

    // Text rule 6 (CA-19): the space between a number and its unit does not break.
    [Theory]
    [InlineData("tools.terrain_reason.segment_not_excavated", "m²")]
    [InlineData("tools.erase.length", "m")]
    [InlineData("tools.summary.cost.road_work", "h")]
    [InlineData("tools.summary.cost.road_wood", "m³")]
    [InlineData("tools.summary.cost.terraforming_work", "h")]
    [InlineData("tools.summary.cost.terraforming_cut", "m³")]
    [InlineData("tools.summary.cost.terraforming_fill", "m³")]
    [InlineData("tools.summary.cost.terraforming_stone", "m³")]
    [InlineData("tools.summary.cost.terraforming_wall", "m³")]
    public void TheUnitAfterANumber_IsJoinedWithANoBreakSpace(string key, string unit)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text ?? "";

            Assert.Contains("}\u00A0" + unit, text, System.StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("tools.confirm.problems")]
    [InlineData("tools.confirm.warnings")]
    [InlineData("tools.erase.sections")]
    [InlineData("tools.erase.junctions")]
    [InlineData("tools.status.lost_marks")]
    [InlineData("tools.demolish.walls")]
    public void TheTextsWithACount_UseThePluralForm(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text ?? "";

            Assert.Contains("plural", text, System.StringComparison.Ordinal);
        }
    }
}
