using System.Linq;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// The ground section of the sheet of a site: the height of the cell from the replica, nothing about water (CA-H019-4).
public class GroundSectionTests
{
    private const double MapSizeM = 64;

    // Cells are 2 m wide, so the centre of column 3 is at x = 7 m.
    private readonly CameraFixtures.EditableRelief _relief = new(MapSizeM, (x, _) => x * 0.5);
    private readonly GroundSection _section;

    public GroundSectionTests() =>
        _section = new GroundSection(_relief.Sampler, CameraFixtures.Layout(MapSizeM), new TextKey("site.ground.height"));

    [Fact]
    public void TheLine_IsTheHeightOfTheGroundOfTheCell()
    {
        var line = Assert.Single(_section.LinesFor(new SiteCell(3, 5)));

        Assert.Equal("site.ground.height", line.Key.Value);
        Assert.Equal(3.5m, line.Arguments.Values["height"]);
    }

    [Fact]
    public void AfterAPublication_TheLineFollowsTheNewHeight()
    {
        _relief.Set((_, _) => 12.25);

        var line = Assert.Single(_section.LinesFor(new SiteCell(3, 5)));

        Assert.Equal(12.25m, line.Arguments.Values["height"]);
    }

    [Fact]
    public void WithoutNewPublications_TheLineKeepsTheLastHeight()
    {
        var before = _section.LinesFor(new SiteCell(3, 5)).Single().Arguments.Values["height"];

        var after = _section.LinesFor(new SiteCell(3, 5)).Single().Arguments.Values["height"];

        Assert.Equal(before, after);
    }

    [Fact]
    public void TheSection_GivesNoWaterDepthAndOnlyTheHeight()
    {
        var line = Assert.Single(_section.LinesFor(new SiteCell(3, 5)));

        Assert.Equal(["height"], line.Arguments.Values.Keys);
    }
}
