using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 095: with the terrain tool open the plan of the roads that is not confirmed is pending (drawing tools, rule 7).
/// </summary>
public sealed class PlanMarkModelPendingTests
{
    private const int NodeSpacingMm = 100;
    private static readonly TextKey PendingKey = new("tools.mark.pending_plan");

    private readonly ToolPlan _plan = new(NodeSpacingMm);
    private readonly ToolSelector _selector;
    private readonly PlanMarkModel _model;

    public PlanMarkModelPendingTests()
    {
        _selector = new ToolSelector(_plan, new ToolPlan(NodeSpacingMm), RoadToolInputTests.Profiles());
        _model = new PlanMarkModel(_plan, new PieceRules(), InlinePreviewWorker.Instance, _selector);
        _selector.Select(ToolKind.Roads);
    }

    // CA-H095-1
    [Fact]
    public void WithTheTerrainTool_OnlyTheFirstMarkHasAText_AndItSaysPending()
    {
        DrawTwoStrokes();
        var (marks, pieces) = (_model.Marks, _model.Pieces);

        _selector.Select(ToolKind.Terrain);

        Assert.Equal([PendingKey], _model.Marks[0].Texts);
        Assert.Empty(_model.Marks[1].Texts);
        Assert.True(_model.IsPending);
        Assert.Equal(marks.Select(mark => mark.Class), _model.Marks.Select(mark => mark.Class));
        Assert.Equal(marks.Select(mark => mark.Metres), _model.Marks.Select(mark => mark.Metres));
        Assert.Same(pieces, _model.Pieces);
    }

    // CA-H095-1: an answer that arrives while pending brings no text either.
    [Fact]
    public void AnAnswerThatArrivesWhilePending_LeavesOnlyTheTextOfPending()
    {
        DrawTwoStrokes();
        _selector.Select(ToolKind.Terrain);
        _ = _model.Marks;

        _model.Show(null);

        Assert.Equal([PendingKey], _model.Marks[0].Texts);
        Assert.Empty(_model.Marks[1].Texts);
    }

    // CA-H095-2
    [Fact]
    public void BackToTheRoads_TheMarksAreThoseOfBefore_AndThePlanHasNotChanged()
    {
        DrawTwoStrokes();
        var (marks, version) = (_model.Marks, _plan.Version);
        Assert.False(_model.IsPending);

        _selector.Select(ToolKind.Terrain);
        var pending = _model.Marks;
        Assert.NotSame(marks, pending);
        Assert.Same(pending, _model.Marks);

        _selector.Select(ToolKind.Roads);
        Assert.False(_model.IsPending);
        Assert.Same(marks, _model.Marks);
        Assert.Equal(version, _plan.Version);
    }

    // CA-H095-2: the ghost is of the tool that is open.
    [Fact]
    public void WhilePending_ThereIsNoGhost()
    {
        DrawTwoStrokes();
        _model.Follow(new MagnetResult(new Mm2(130_000, 130_000), default, MagnetTarget.None) { PointIndex = -1 }, null);
        Assert.NotNull(_model.Ghost);

        _selector.Select(ToolKind.Terrain);

        Assert.Null(_model.Ghost);
    }

    // CA-H095-3
    [Fact]
    public void WithoutContent_ThereIsNoMarkAndNothingPending()
    {
        _selector.Select(ToolKind.Terrain);

        Assert.Empty(_model.Marks);
        Assert.False(_model.IsPending);
    }

    // CA-H095-3
    [Fact]
    public void WithNoTool_NothingIsPending()
    {
        DrawTwoStrokes();

        _selector.Exit();

        Assert.False(_model.IsPending);
        Assert.Empty(_model.Marks);
    }

    // CA-H095-4
    [Theory]
    [InlineData("en", "pending")]
    [InlineData("es", "pendiente")]
    public void TheMarkOfPending_HasItsTextInEachLanguage(string language, string expected)
    {
        var entries = LocaleData.Base().Translated[language];

        var text = entries.SingleOrDefault(entry => entry.Key == "tools.mark.pending_plan")?.Text;

        Assert.Equal(expected, text);
    }

    private void DrawTwoStrokes()
    {
        _plan.PlacePoint(80, 100);
        _plan.PlacePoint(120, 100);
        _plan.FinishStroke();
        _plan.PlacePoint(80, 130);
        _plan.PlacePoint(120, 130);
    }
}
