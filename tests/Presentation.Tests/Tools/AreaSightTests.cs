using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b3: what the terrain tool shows while it fills an area.</summary>
public class AreaSightTests
{
    private const int SpacingMm = 500;
    private const int ExcavateSubTool = 2;
    private const int FillSubTool = 3;

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly FillOptions _fill;
    private readonly TrenchSight _sight;
    private double _groundM = 120.75;

    public AreaSightTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Terrain);
        var options = _selector.Options(ToolKind.Terrain);
        var trench = new TrenchOptions(_plan, TrenchOptionsTests.Limits);
        _fill = new FillOptions(
            _plan, new FillLimits(HeightStepM: 0.25, MinAreaM2: 4, MinWidthM: 2), _ => _groundM, () => options.SubTool);
        Assert.True(_selector.SelectSubTool(FillSubTool));
        LanguageMetadata[] languages = [new("es", "es", null, ',', '.', ["none"], ["one", "other"])];
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>> { ["es"] = [] }, languages);
        catalogue.SelectLanguage("es");
        _sight = new TrenchSight(
            _selector, new GridShape(64, 64, 32), new TerrainTool(_plan, trench, options) { Fill = _fill }, catalogue,
            new QuantityFormatter(catalogue, languages, new HashSet<string> { "m" }));
    }

    // CA-H089b3-1
    [Fact]
    public void AnArea_IsDrawnWithItsShape()
    {
        TraceTriangle(3);

        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.Single(drawing.Marks);
        Assert.Equal(3, Assert.Single(drawing.Pieces.Pieces).Contour.Length);
    }

    // CA-H089b3-1: what is not evaluated has no mark that says it is being calculated.
    [Fact]
    public void AnAreaOfTwoVertices_HasNoMark()
    {
        TraceTriangle(2);

        Assert.Empty(_sight.TakeDrawing()!.Marks);
    }

    // CA-H089b3-3
    [Fact]
    public void WhileTheGhostShows_TheAreaInProgressHasItsTextsButNoPieces_UntilTheCursorGoes()
    {
        TraceTriangle(3);
        _sight.ShowResult(Answer(PlanPartClass.Buildable));
        _sight.TakeDrawing();

        var ghost = _sight.TakeGhost(At(5, 15));
        var hidden = _sight.TakeDrawing();
        Assert.Null(_sight.TakeGhost(At(5, 15)));
        Assert.Null(_sight.TakeDrawing());
        var gone = _sight.TakeGhost(null);
        var back = _sight.TakeDrawing();

        var piece = Assert.Single(ghost!.Pieces);
        Assert.Equal(4, piece.Contour.Length);
        Assert.Equal(PlanMarkClass.Buildable, piece.Class);
        Assert.NotNull(hidden);
        Assert.Empty(hidden.Pieces.Pieces);
        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(hidden.Marks).Class);
        Assert.Empty(gone!.Pieces);
        Assert.Single(back!.Pieces.Pieces);
    }

    // CA-H089b3-3: only the area in progress is hidden.
    [Fact]
    public void WhileTheGhostShows_TheFinishedAreasStayDrawn()
    {
        TraceTriangle(3);
        _plan.FinishStroke();
        _plan.PlacePoint(40, 40);
        _plan.PlacePoint(50, 40);
        _plan.PlacePoint(50, 50);
        _sight.TakeDrawing();

        _sight.TakeGhost(At(40, 50));

        Assert.Single(_sight.TakeDrawing()!.Pieces.Pieces);
    }

    // CA-H089b3-3: the class of the last answer of the area in progress, also while the next one is calculated.
    [Fact]
    public void TheGhost_HasTheClassOfTheLastAnswerOfTheAreaInProgress()
    {
        TraceTriangle(3);
        _sight.ShowResult(Answer(PlanPartClass.NotBuildable));
        _sight.TakeDrawing();
        _plan.PlacePoint(5, 15);
        _sight.ShowResult(null);
        _sight.TakeDrawing();

        var ghost = _sight.TakeGhost(At(3, 10));

        Assert.NotEmpty(ghost!.Pieces);
        Assert.All(ghost.Pieces, piece => Assert.Equal(PlanMarkClass.NotBuildable, piece.Class));
    }

    // CA-H089b3-3: a new area has no answer yet.
    [Fact]
    public void TheGhostOfTheNextArea_IsOfNoKnownClass()
    {
        TraceTriangle(3);
        _sight.ShowResult(Answer(PlanPartClass.NotBuildable));
        _sight.TakeDrawing();
        _plan.FinishStroke();
        _sight.ShowResult(null);
        _sight.TakeDrawing();
        _plan.PlacePoint(40, 40);
        _plan.PlacePoint(50, 40);
        _sight.TakeDrawing();

        var ghost = _sight.TakeGhost(At(50, 50));

        Assert.Equal(PlanMarkClass.Unknown, Assert.Single(ghost!.Pieces).Class);
    }

    // CA-H089b3-3: the answer that comes with the cursor still changes the ghost.
    [Fact]
    public void AnAnswer_ChangesTheClassOfTheGhostThatShows()
    {
        TraceTriangle(3);
        _sight.TakeDrawing();
        _sight.TakeGhost(At(5, 15));

        _sight.ShowResult(Answer(PlanPartClass.Buildable));
        _sight.TakeDrawing();

        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(_sight.TakeGhost(At(5, 15))!.Pieces).Class);
    }

    // CA-H089b3-4
    [Fact]
    public void WithOneVertex_TheGhostIsALineOfTheLeastWidthUpToTheCursor()
    {
        _plan.PlacePoint(10, 10);

        var ghost = _sight.TakeGhost(At(20, 10));

        Assert.Equal(
            _fill.MinWidthMm,
            ghost!.Vertices.Max(vertex => vertex.Z) - ghost.Vertices.Min(vertex => vertex.Z));
        Assert.Empty(_sight.TakeGhost(At(10, 10))!.Pieces);
    }

    // CA-H089b3-4: off the ground there is no cursor, and two vertices cover nothing yet.
    [Fact]
    public void WithoutCursor_AnAreaOfTwoVerticesStaysAsABandOfTheLeastWidth()
    {
        TraceTriangle(2);

        var resting = _sight.TakeGhost(null);

        Assert.NotNull(resting);
        Assert.Equal(10_000, resting.Vertices.Max(vertex => vertex.X) - resting.Vertices.Min(vertex => vertex.X));
        Assert.Equal(
            _fill.MinWidthMm,
            resting.Vertices.Max(vertex => vertex.Z) - resting.Vertices.Min(vertex => vertex.Z));
        Assert.Null(_sight.TakeGhost(null));
        _plan.Undo();
        Assert.Empty(_sight.TakeGhost(null)!.Pieces);
    }

    // CA-H089b3-4: an area that is kept is drawn by its pieces, not by the ghost.
    [Fact]
    public void WithoutCursor_AnAreaThatIsKeptHasNoGhost()
    {
        TraceTriangle(3);

        Assert.Null(_sight.TakeGhost(null));
    }

    // CA-H089b3-5
    [Fact]
    public void WithAnEmptyPlan_TheTextIsTheLevelOfTheGroundUnderTheCursor()
    {
        Assert.Equal("120,75\u00a0m", _sight.LevelText(At(10, 10)));

        _groundM = 98.5;

        Assert.Equal("98,50\u00a0m", _sight.LevelText(At(11, 10)));
    }

    // CA-H089b3-5
    [Fact]
    public void FromTheFirstVertex_TheTextIsTheLevelInForce_WrittenOnceWhileItDoesNotChange()
    {
        _plan.PlacePoint(10, 10);
        _groundM = 90;

        var first = _sight.LevelText(At(20, 10));
        var again = _sight.LevelText(At(30, 10));
        _fill.Raise();

        Assert.Equal("120,75\u00a0m", first);
        Assert.Same(first, again);
        Assert.Equal("121,00\u00a0m", _sight.LevelText(At(30, 10)));
    }

    // CA-H089b3-5
    [Fact]
    public void WithAPendingTrench_FillShowsNeitherGhostNorText()
    {
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));
        _plan.PlacePoint(10, 10);
        _plan.PlacePoint(20, 10);
        Assert.True(_selector.SelectSubTool(FillSubTool));

        Assert.Null(_sight.LevelText(At(20, 20)));
        Assert.Null(_sight.TakeGhost(At(20, 20)));
    }

    // CA-H089b3-5: the level is only of the fill.
    [Fact]
    public void Excavating_ThereIsNoLevelText()
    {
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));

        Assert.Null(_sight.LevelText(At(20, 20)));
    }

    // CA-H089b-2: what the node writes next to the cursor.
    [Fact]
    public void NextToTheCursor_FillWritesTheLevel_AndExcavateTheSizeOfTheTrench()
    {
        var filling = _sight.CursorText(At(10, 10));
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));
        var excavating = _sight.CursorText(At(10, 10));

        Assert.Equal("120,75\u00a0m", filling);
        Assert.Equal(_sight.SizeText, excavating);
    }

    // Review of 089b3 (r977): with a pending fill, Excavate writes neither width nor depth.
    [Fact]
    public void NextToTheCursor_ExcavateWithAPendingFill_WritesNothing()
    {
        TraceTriangle(3);
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));

        Assert.Null(_sight.CursorText(At(20, 20)));
    }

    // CA-H089b-1
    [Fact]
    public void NextToTheCursor_ASubToolThatDrawsNothing_WritesNothing()
    {
        // Level is not made yet, so it cannot be chosen through SelectSubTool.
        _selector.Options(ToolKind.Terrain).SubTool = SubTool.Level;

        Assert.Null(_sight.CursorText(At(20, 20)));
    }

    // CA-H089b3-6
    [Fact]
    public void WithAnotherSubTool_APendingAreaSaysItIsBeingCalculated()
    {
        TraceTriangle(3);
        Assert.True(_selector.SelectSubTool(ExcavateSubTool));

        var mark = Assert.Single(_sight.TakeDrawing()!.Marks);

        Assert.Equal([new TextKey("tools.status.calculating")], mark.Texts);
    }

    private static Vector3 At(float x, float z) => new(x, 0f, z);

    private PreviewResult Answer(PlanPartClass partClass)
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(partClass);
        return PreviewResult.Success("trench", _plan.Version, 1, evaluation);
    }

    private void TraceTriangle(int vertices)
    {
        (int X, int Z)[] triangle = [(5, 5), (15, 5), (15, 15)];
        foreach (var (x, z) in triangle.Take(vertices))
        {
            Assert.Null(_plan.PlacePoint(x, z));
        }
    }
}
