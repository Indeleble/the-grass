using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

public class RoadFieldSectionStraightTests
{
    // Story 023b-2: Game builds the sections of its sample without naming the geometry of the simulation.
    [Fact]
    public void Straight_GivesASectionOfTwoPointsWithItsValues()
    {
        var section = RoadFieldSection.Straight(7, 3000, RoadFieldKind.InWorks, (1000, 2000), (5000, 6000));

        Assert.Equal((7L, 3000, RoadFieldKind.InWorks), (section.Id, section.WidthMm, section.Kind));
        Assert.Equal([new Mm2(1000, 2000), new Mm2(5000, 6000)], section.Axis);
    }
}
