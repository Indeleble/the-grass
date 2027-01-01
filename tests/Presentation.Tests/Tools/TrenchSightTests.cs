using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 088c: what the terrain tool shows of a trench while it excavates.</summary>
public class TrenchSightTests
{
    private const int SpacingMm = 2000;

    private static readonly TextKey UndugKey = TerrainRejectionTexts.Of(TerraformingPlanEvaluator.SegmentNotExcavated);

    private readonly ToolPlan _plan = new(SpacingMm);
    private readonly ToolSelector _selector;
    private readonly TrenchSight _sight;
    private readonly TrenchOptions _trench;

    public TrenchSightTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Terrain);
        Assert.True(_selector.SelectSubTool(2));
        _trench = new TrenchOptions(_plan, new TrenchLimits(1, 5, 0.5, 2, 0.25, 1, 3));
        var catalogue = Catalogue();
        _sight = new TrenchSight(
            _selector, new GridShape(16, 16, 8), new TerrainTool(_plan, _trench, _selector.Options(ToolKind.Terrain)), catalogue,
            new QuantityFormatter(catalogue, Languages(), new HashSet<string> { "m" }));
    }

    [Fact]
    public void AStroke_IsDrawnOnce_UntilSomethingChanges()
    {
        Trace();

        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.Single(drawing.Marks);
        Assert.NotEmpty(drawing.Pieces.Pieces);
        Assert.Null(_sight.TakeDrawing());
    }

    [Fact]
    public void AStretchThatIsNotDug_IsWarnedWithItsSurfaceAtTheMiddleOfItsStroke()
    {
        Trace();
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(
            PlanPartClass.Buildable, new PlanReason(TerraformingPlanEvaluator.SegmentNotExcavated, 116));
        _sight.ShowResult(PreviewResult.Success("trench", _plan.Version, 1, evaluation));

        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        var warning = Assert.Single(drawing.Warnings);
        Assert.Equal("Undug (116 m2)", warning.Text);
        Assert.Equal(new Vector2(8f, 5f), warning.Metres);
        Assert.DoesNotContain(UndugKey, drawing.Marks.SelectMany(mark => mark.Texts));
    }

    // CA-H096-2: the plan of the open tool is seen as a plan with every sub-tool (rule 7).
    [Fact]
    public void WithAnotherSubTool_ThePlanStays_WithItsClassAndWarnings()
    {
        TraceUndug();
        _sight.TakeDrawing();

        Assert.True(_selector.SelectSubTool(3));
        _sight.ShowResult(UndugAnswer());
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.False(drawing.IsPending);
        Assert.Equal(PlanMarkClass.Buildable, Assert.Single(drawing.Marks).Class);
        Assert.NotEmpty(drawing.Pieces.Pieces);
        Assert.Single(drawing.Warnings);
    }

    // CA-H096-2: the ghost of a trench goes with another sub-tool.
    [Fact]
    public void WithAnotherSubTool_TheGhostGoes()
    {
        _plan.PlacePoint(5, 5);
        var cursor = new Vector3(11f, 0f, 5f);
        _sight.TakeGhost(cursor);

        Assert.True(_selector.SelectSubTool(3));

        Assert.Empty(_sight.TakeGhost(cursor)!.Pieces);
    }

    // CA-H089b3-6: the pending plan is evaluated with any sub-tool (089b2), so it is said as in its own.
    [Fact]
    public void WithAnotherSubTool_AChangedPlanHasNoClassAndSaysItIsCalculating()
    {
        Trace();
        _plan.PlacePoint(5, 10);
        _plan.PlacePoint(11, 10);
        _plan.FinishStroke();
        _sight.ShowResult(PreviewResult.Success("trench", _plan.Version, 1, new PlanEvaluation()));
        _selector.SelectSubTool(3);

        _plan.Undo();
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.All(drawing.Marks, mark => Assert.Equal(PlanMarkClass.Unknown, mark.Class));
        Assert.All(drawing.Marks, mark => Assert.Equal([new TextKey("tools.status.calculating")], mark.Texts));
    }

    // CA-H096-1, and CA-H096-2: whatever the last sub-tool of the terrain was.
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void FromTheRoads_TheTrenchIsPending_WithItsClassOneTextAndNoWarnings(int lastSubTool)
    {
        _plan.PlacePoint(5, 10);
        _plan.PlacePoint(11, 10);
        _plan.FinishStroke();
        Trace();
        var evaluation = new PlanEvaluation();
        var undug = new PlanReason(TerraformingPlanEvaluator.SegmentNotExcavated, 116);
        evaluation.AddPart(PlanPartClass.Buildable, undug);
        evaluation.AddPart(PlanPartClass.NotBuildable, undug);
        _sight.ShowResult(PreviewResult.Success("trench", _plan.Version, 1, evaluation));
        _selector.SelectSubTool(lastSubTool);
        _sight.TakeDrawing();

        _selector.Select(ToolKind.Roads);
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.True(drawing.IsPending);
        Assert.Equal([PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], drawing.Marks.Select(mark => mark.Class));
        Assert.Equal([new TextKey("tools.mark.pending_plan")], drawing.Marks.SelectMany(mark => mark.Texts));
        Assert.NotEmpty(drawing.Marks[0].Texts);
        Assert.NotEmpty(drawing.Pieces.Pieces);
        Assert.Empty(drawing.Warnings);
    }

    // CA-H096-1
    [Fact]
    public void FromTheRoads_ThereIsNoGhost()
    {
        _plan.PlacePoint(5, 5);
        var cursor = new Vector3(11f, 0f, 5f);
        _sight.TakeGhost(cursor);

        _selector.Select(ToolKind.Roads);
        var gone = _sight.TakeGhost(cursor);

        Assert.NotNull(gone);
        Assert.Empty(gone.Pieces);
    }

    // CA-H096-3
    [Fact]
    public void GoingToTheRoadsAndBack_GivesANewDrawingEachTime()
    {
        Trace();
        _sight.TakeDrawing();

        _selector.Select(ToolKind.Roads);
        var faint = _sight.TakeDrawing();
        var unchanged = _sight.TakeDrawing();
        _selector.Select(ToolKind.Terrain);
        var back = _sight.TakeDrawing();

        Assert.NotNull(faint);
        Assert.True(faint.IsPending);
        Assert.Null(unchanged);
        Assert.NotNull(back);
        Assert.False(back.IsPending);
        Assert.Null(_sight.TakeDrawing());
    }

    // CA-H096-4
    [Fact]
    public void FromTheRoads_WithNothingTraced_ThereIsNoMark()
    {
        _selector.Select(ToolKind.Roads);

        Assert.Empty(_sight.TakeDrawing()!.Marks);
    }

    // Rule 7 of the layout tools: with no tool open, no unconfirmed plan is seen.
    [Fact]
    public void WithNoToolOpen_NeitherThePlanNorItsWarningIsDrawn()
    {
        TraceUndug();
        _sight.TakeDrawing();

        _selector.Exit();
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.Empty(drawing.Marks);
        Assert.Empty(drawing.Pieces.Pieces);
        Assert.Empty(drawing.Warnings);
    }

    [Fact]
    public void BackInTheTerrainTool_ThePlanAndItsWarningAreDrawnAgain()
    {
        TraceUndug();
        _sight.TakeDrawing();
        _selector.Exit();
        _sight.TakeDrawing();

        _selector.Select(ToolKind.Terrain);
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.Single(drawing.Marks);
        Assert.Single(drawing.Warnings);
    }

    [Fact]
    public void TheLabelOfTheCursor_SaysTheWidthAndTheDepth() =>
        Assert.Equal("2.0\u00a0m · 1.00\u00a0m", _sight.SizeText);

    [Fact]
    public void TheGhost_FollowsTheCursorFromTheLastPoint_AndGoesWithIt()
    {
        _plan.PlacePoint(5, 5);
        var cursor = new Vector3(11f, 0f, 5f);

        var shown = _sight.TakeGhost(cursor);

        Assert.NotNull(shown);
        Assert.NotEmpty(shown.Pieces);
        Assert.Null(_sight.TakeGhost(cursor));
        var gone = _sight.TakeGhost(null);
        Assert.NotNull(gone);
        Assert.Empty(gone.Pieces);
    }

    // CA-H100b-8: each stroke is drawn as wide as it was placed, whatever the option says now.
    [Fact]
    public void EachStroke_IsDrawnWithItsOwnWidth_AlsoAfterTheOptionChanges()
    {
        _plan.PlacePoint(5, 10);
        _plan.PlacePoint(11, 10);
        Widen(4);
        _plan.PlacePoint(17, 10);
        var drawn = _sight.TakeDrawing()!.Pieces;

        Assert.Equal(1000, HalfWidthOf(drawn.Vertices.Where(vertex => vertex.X < 11_000)));
        Assert.Equal(2000, HalfWidthOf(drawn.Vertices.Where(vertex => vertex.X > 11_000)));

        Widen(1);

        Assert.Equal(drawn.Vertices.AsEnumerable(), _sight.TakeDrawing()!.Pieces.Vertices.AsEnumerable());
    }

    // CA-H100b-8: the ghost is what is about to be drawn, also when the stroke in progress has another width.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void TheGhost_HasTheWidthOfTheOption(int pointsPlaced)
    {
        _plan.PlacePoint(5, 10);
        if (pointsPlaced == 2)
        {
            _plan.PlacePoint(11, 10);
        }

        Widen(4);

        var ghost = _sight.TakeGhost(new Vector3(23f, 0f, 10f));

        Assert.Equal(2000, HalfWidthOf(ghost!.Vertices));
    }

    // CA-H100b-9
    [Fact]
    public void AStrokeCutByTheOption_HasAMarkOfItsOwnClassForEachPart()
    {
        _plan.PlacePoint(5, 10);
        _plan.PlacePoint(11, 10);
        Widen(1);
        _plan.PlacePoint(17, 10);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Buildable);
        evaluation.AddPart(PlanPartClass.NotBuildable);
        _sight.ShowResult(PreviewResult.Success("trench", _plan.Version, 1, evaluation));

        var marks = _sight.TakeDrawing()!.Marks;

        Assert.Equal([PlanMarkClass.Buildable, PlanMarkClass.NotBuildable], marks.Select(mark => mark.Class));
    }

    // Finding Z1: the drawing lays on the ground only the pieces it has not seen, so it needs other ones.
    [Theory]
    [InlineData(ToolKind.Terrain)]
    [InlineData(ToolKind.Roads)]
    public void AfterTheGroundChanges_ThePlanIsGivenOnceWithNewPieces(ToolKind open)
    {
        Trace();
        _selector.Select(open);
        var drawn = _sight.TakeDrawing()!;

        _sight.GroundChanged();
        var again = _sight.TakeDrawing();

        Assert.NotNull(again);
        Assert.NotSame(drawn.Pieces, again.Pieces);
        Assert.NotEmpty(again.Pieces.Pieces);
        Assert.Null(_sight.TakeDrawing());
    }

    // Finding Z1
    [Fact]
    public void AfterTheGroundChanges_TheGhostIsGivenOnceForTheSameCursor()
    {
        _plan.PlacePoint(5, 5);
        var cursor = new Vector3(11f, 0f, 5f);
        _sight.TakeGhost(cursor);

        _sight.GroundChanged();
        var again = _sight.TakeGhost(cursor);

        Assert.NotNull(again);
        Assert.NotEmpty(again.Pieces);
        Assert.Null(_sight.TakeGhost(cursor));
    }

    // Finding Z1: a mark raised with no ghost shown gives nothing.
    [Fact]
    public void AfterTheGroundChanges_WithNoGhost_NoneIsGiven()
    {
        _sight.GroundChanged();

        Assert.Null(_sight.TakeGhost(new Vector3(11f, 0f, 5f)));
    }

    private void Widen(int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            _trench.Widen();
        }
    }

    // Of a trench along z = 10 m.
    private static int HalfWidthOf(IEnumerable<PlanPointMm> vertices) =>
        vertices.Max(vertex => Math.Abs(vertex.Z - 10_000));

    private void TraceUndug()
    {
        Trace();
        _sight.ShowResult(UndugAnswer());
    }

    private PreviewResult UndugAnswer()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(
            PlanPartClass.Buildable, new PlanReason(TerraformingPlanEvaluator.SegmentNotExcavated, 116));
        return PreviewResult.Success("trench", _plan.Version, 1, evaluation);
    }

    private void Trace()
    {
        _plan.PlacePoint(5, 5);
        _plan.PlacePoint(11, 5);
        _plan.FinishStroke();
    }

    private static LanguageMetadata[] Languages() => [new("en", "en", null, '.', ',', ["none"], ["one", "other"])];

    private static TextCatalogue Catalogue()
    {
        var catalogue = new TextCatalogue(
            new Dictionary<string, IReadOnlyList<TextEntry>>
            {
                ["en"] = [new TextEntry(UndugKey.Value, "Undug ({surface, number} m2)", "base", "x.po", 1)],
            },
            Languages());
        catalogue.SelectLanguage("en");
        return catalogue;
    }
}
