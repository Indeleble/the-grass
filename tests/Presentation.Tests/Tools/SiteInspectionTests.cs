using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

// Consulting a site: which cell is selected, when the sheet opens and closes, and how its sections add up (rule 16).
public class SiteInspectionTests
{
    private const int Cells = 32;
    private const float CellSide = 2f;

    private static readonly TerrainHeightLayout Layout = new(Cells, Cells, 16, CellSide);

    private static readonly string[] ProfileIds =
    [
        "no_tool", "roads_draw", "roads_edit", "roads_path", "roads_footbridge", "terrain_level",
        "terrain_excavate", "terrain_fill", "terrain_sloped_plane", "terrain_terrace", "terrain_wall",
        "ditches_ditch",
    ];

    private readonly ToolSelector _tools = new(new EmptyPlan(), new EmptyPlan(), [.. ProfileIds.Select(id => new InputProfile(id, [id]))]);
    private readonly RecordingSection _first = new("site.first");
    private readonly RecordingSection _second = new("site.second");
    private readonly SiteInspection _inspection;

    public SiteInspectionTests() => _inspection = new SiteInspection(_tools, Layout, [_first, _second]);

    [Fact]
    public void WithoutATool_ConsultingAPointOfTheGround_SelectsItsCellAndOpens()
    {
        var open = _inspection.Consult(new WorldPoint(7f, 11f));

        Assert.True(open);
        Assert.Equal(new SiteCell(3, 5), _inspection.Selected);
    }

    [Fact]
    public void WithAToolActive_ConsultingDoesNothing()
    {
        _tools.Select(ToolKind.Roads);

        var open = _inspection.Consult(new WorldPoint(7f, 11f));

        Assert.False(open);
        Assert.Null(_inspection.Selected);
    }

    [Fact]
    public void WithoutAPointUnderTheCursor_NothingOpens()
    {
        Assert.False(_inspection.Consult(null));
        Assert.Null(_inspection.Selected);
    }

    [Theory]
    [InlineData(-0.1f, 5f)]
    [InlineData(5f, -0.1f)]
    [InlineData(Cells * CellSide, 5f)]
    [InlineData(5f, Cells * CellSide)]
    public void APointOutsideTheMap_OpensNothing(float x, float z)
    {
        Assert.False(_inspection.Consult(new WorldPoint(x, z)));
        Assert.Null(_inspection.Selected);
    }

    [Fact]
    public void ClickingTheSky_ClosesTheSheetAndReleasesTheCell()
    {
        _inspection.Consult(new WorldPoint(7f, 11f));

        var open = _inspection.Consult(null);

        Assert.False(open);
        Assert.Null(_inspection.Selected);
        Assert.Empty(_inspection.Lines());
    }

    [Fact]
    public void Closing_ReleasesTheCell()
    {
        _inspection.Consult(new WorldPoint(7f, 11f));

        _inspection.Close();

        Assert.Null(_inspection.Selected);
    }

    [Fact]
    public void TheSheet_IsTheLinesOfEverySection_InTheirFixedOrder()
    {
        _inspection.Consult(new WorldPoint(7f, 11f));

        var keys = _inspection.Lines().Select(line => line.Key.Value);

        Assert.Equal(["site.first", "site.second"], keys);
        Assert.Equal([new SiteCell(3, 5)], _first.Asked);
    }

    [Fact]
    public void OpeningATool_ClosesTheSheet_AndLeavingTheToolDoesNotReopenIt()
    {
        _inspection.Consult(new WorldPoint(7f, 11f));

        _tools.Select(ToolKind.Terrain);
        Assert.Null(_inspection.Selected);
        Assert.Empty(_inspection.Lines());

        _tools.Exit();
        Assert.Null(_inspection.Selected);
    }

    private sealed class RecordingSection(string key) : ISiteSection
    {
        public List<SiteCell> Asked { get; } = [];

        public IReadOnlyList<SiteLine> LinesFor(SiteCell cell)
        {
            Asked.Add(cell);
            return [new SiteLine(new TextKey(key), default)];
        }
    }

    private sealed class EmptyPlan : IToolPlanSlot
    {
        public bool HasContent => false;

        public bool TryStepBack() => false;

        public void ReleaseSelectionAndGesture()
        {
        }

        public void FinishStroke()
        {
        }
    }
}
