using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>CA-76, CA-18 and CA-59c (the text part): why a part of a terrain plan cannot be dug or is dug in part.</summary>
public class TerrainRejectionTextsTests
{
    // Every reason of the order, so a new one without a text fails; malformed_order has the general one on purpose.
    private static IEnumerable<string> IdsOfTheOrder() =>
        typeof(WorkOrderRejections).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Select(property => (ReasonCode)property.GetValue(null)!)
            .Where(reason => reason != WorkOrderRejections.MalformedOrder)
            .Select(reason => WorkOrderRejections.IdOf(reason)!);

    private static IEnumerable<string> AllIds() =>
        IdsOfTheOrder().Concat(
            [
                TerraformingPlanEvaluator.PlanChangesNothing,
                TerraformingPlanEvaluator.SegmentNotExcavated,
            ]);

    [Fact]
    public void EveryReasonOfTheOrder_HasAnId() => Assert.All(IdsOfTheOrder(), id => Assert.NotNull(id));

    [Fact]
    public void AMalformedOrder_HasTheGeneralText() =>
        Assert.Equal(
            "tools.reason.unknown",
            TerrainRejectionTexts.Of(WorkOrderRejections.IdOf(WorkOrderRejections.MalformedOrder)!).Value);

    [Fact]
    public void AnOverlappingOrder_HasItsOwnKey() =>
        Assert.Equal("tools.terrain_reason.overlaps_work_order", TerrainRejectionTexts.Of("overlaps_work_order").Value);

    [Fact]
    public void EveryId_HasADifferentKeyThatIsNotTheGeneralOne()
    {
        var keys = AllIds().Select(id => TerrainRejectionTexts.Of(id).Value).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.DoesNotContain("tools.reason.unknown", keys);
    }

    [Fact]
    public void AnUnknownId_HasTheGeneralText() =>
        Assert.Equal("tools.reason.unknown", TerrainRejectionTexts.Of("a_mod_reason").Value);

    [Fact]
    public void EveryKey_IsInEachLanguage()
    {
        var data = LocaleData.Base();

        foreach (var language in new[] { "en", "es" })
        {
            foreach (var id in AllIds())
            {
                var key = TerrainRejectionTexts.Of(id).Value;
                var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;
                Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
            }
        }
    }

    // The surface left as it is is the parameter of the text, in square metres; never cells (D37).
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void TheTextOfAnUndugSegment_CarriesItsSurfaceInSquareMetres(string language)
    {
        var key = TerrainRejectionTexts.Of(TerraformingPlanEvaluator.SegmentNotExcavated).Value;
        var text = LocaleData.Base().Translated[language].Single(entry => entry.Key == key).Text;

        Assert.Contains("{surface, number}", text);
        Assert.Contains("m²", text);
        Assert.DoesNotContain("cell", text, System.StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("casilla", text, System.StringComparison.OrdinalIgnoreCase);
    }
}
