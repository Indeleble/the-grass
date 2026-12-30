using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story caminos 042c, CA-H042c-4: a road too short to come down from a footbridge says so.</summary>
public class PlanMarkShortAccessTextTests
{
    [Theory]
    [InlineData("en", "The road is too short to come down from the footbridge: make it longer")]
    [InlineData("es", "El camino es corto para bajar de la pasarela al suelo: alárgalo")]
    public void TheShortAccess_HasItsText(string language, string expected)
    {
        var entry = LocaleData.Base().Translated[language]
            .SingleOrDefault(entry => entry.Key == $"tools.reason.{RoadPlanReasons.AccessTooShort}");

        Assert.Equal(expected, entry?.Text);
    }
}
