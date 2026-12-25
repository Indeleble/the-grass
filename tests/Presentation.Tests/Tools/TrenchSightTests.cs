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

    public TrenchSightTests()
    {
        _selector = new ToolSelector(new ToolPlan(SpacingMm), _plan, RoadToolInputTests.Profiles());
        _selector.Select(ToolKind.Terrain);
        Assert.True(_selector.SelectSubTool(2));
        var trench = new TrenchOptions(_plan, new TrenchLimits(1, 5, 0.5, 2, 0.25, 1, 3));
        var catalogue = Catalogue();
        _sight = new TrenchSight(
            _selector, new GridShape(16, 16, 8), new TerrainTool(_plan, trench, _selector.Options(ToolKind.Terrain)), catalogue,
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

    [Fact]
    public void WithAnotherSubTool_NothingIsDrawn()
    {
        Trace();
        _sight.TakeDrawing();

        _selector.SelectSubTool(1);
        var drawing = _sight.TakeDrawing();

        Assert.NotNull(drawing);
        Assert.Empty(drawing.Marks);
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

    private void TraceUndug()
    {
        Trace();
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(
            PlanPartClass.Buildable, new PlanReason(TerraformingPlanEvaluator.SegmentNotExcavated, 116));
        _sight.ShowResult(PreviewResult.Success("trench", _plan.Version, 1, evaluation));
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
