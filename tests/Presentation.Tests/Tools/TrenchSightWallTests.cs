using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088d2: what the terrain tool shows of a free wall.</summary>
public class TrenchSightWallTests
{
    private const int SpacingMm = 2000;

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly TrenchSight _sight;
    private readonly WallOptions _wall;

    public TrenchSightWallTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Terrain);
        var options = _selector.Options(ToolKind.Terrain);
        var trench = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _wall = new WallOptions(_plan, WallOptionsTests.Limits, () => options.SubTool);
        options.SubTool = SubTool.Wall;
        var catalogue = new TextCatalogue(new Dictionary<string, IReadOnlyList<TextEntry>>(), Languages());
        catalogue.SelectLanguage("en");
        _sight = new TrenchSight(
            _selector, new GridShape(16, 16, 8), new TerrainTool(_plan, trench, options) { Wall = _wall }, catalogue,
            new QuantityFormatter(catalogue, Languages(), new HashSet<string> { "m" }));
    }

    // CA-H088d2-5
    [Fact]
    public void AWall_IsABandOneCellWideOverItsLine()
    {
        Trace();

        var drawing = _sight.TakeDrawing()!;

        Assert.Single(drawing.Marks);
        Assert.Equal(
            GridResolve.CellSizeMm / 2,
            drawing.Pieces.Vertices.Max(vertex => Math.Abs(vertex.Z - 5_000)));
    }

    // CA-H088d2-5
    [Fact]
    public void TheGhost_IsTheBandUpToTheCursor()
    {
        _plan.PlacePoint(5, 10);

        var ghost = _sight.TakeGhost(new Vector3(11f, 0f, 10f))!;

        Assert.NotEmpty(ghost.Pieces);
        Assert.Equal(GridResolve.CellSizeMm / 2, ghost.Vertices.Max(vertex => Math.Abs(vertex.Z - 10_000)));
    }

    // CA-H088d2-5
    [Fact]
    public void TheLabelOfTheCursor_IsTheHeightAlone_AndFollowsIt()
    {
        var ground = new Vector3(11f, 0f, 10f);
        Assert.Equal("0.25\u00a0m", _sight.CursorText(ground));

        _wall.Raise();

        Assert.Equal("0.50\u00a0m", _sight.CursorText(ground));
    }

    // CA-H088d2-3
    [Fact]
    public void WithAnotherSubTool_TheWallStays_AndItsGhostAndLabelGo()
    {
        Trace();
        _plan.PlacePoint(5, 12);
        var cursor = new Vector3(11f, 0f, 12f);
        _sight.TakeGhost(cursor);

        Assert.True(_selector.SelectSubTool(2));

        Assert.Empty(_sight.TakeGhost(cursor)!.Pieces);
        Assert.Null(_sight.CursorText(cursor));
        var drawing = _sight.TakeDrawing()!;
        Assert.Equal(
            GridResolve.CellSizeMm / 2,
            drawing.Pieces.Vertices.Max(vertex => Math.Abs(vertex.Z - 5_000)));
    }

    // Finding Z1: the flat band of a wall and its ghost are laid on the ground as those of a trench.
    [Fact]
    public void AfterTheGroundChanges_TheBandAndTheGhostOfAWall_AreGivenAgain()
    {
        Trace();
        _plan.PlacePoint(5, 12);
        var cursor = new Vector3(11f, 0f, 12f);
        _sight.TakeGhost(cursor);
        var drawn = _sight.TakeDrawing()!;

        _sight.GroundChanged();

        var ghost = _sight.TakeGhost(cursor);
        var again = _sight.TakeDrawing();

        Assert.NotNull(ghost);
        Assert.NotEmpty(ghost.Pieces);
        Assert.NotNull(again);
        Assert.NotSame(drawn.Pieces, again.Pieces);
    }

    private void Trace()
    {
        _plan.PlacePoint(5, 5);
        _plan.PlacePoint(11, 5);
        _plan.FinishStroke();
    }

    private static LanguageMetadata[] Languages() => [new("en", "en", null, '.', ',', ["none"], ["one", "other"])];
}
