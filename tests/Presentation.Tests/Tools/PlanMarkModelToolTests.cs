using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story 094: with no tool open the plan of the roads that is not confirmed is not shown (drawing tools, rule 7).
/// </summary>
public sealed class PlanMarkModelToolTests
{
    private const int NodeSpacingMm = 100;

    private readonly ToolPlan _plan = new(NodeSpacingMm);
    private readonly ToolSelector _selector;
    private readonly PlanMarkModel _model;

    public PlanMarkModelToolTests()
    {
        _selector = new ToolSelector(_plan, new ToolPlan(NodeSpacingMm), RoadToolInputTests.Profiles());
        _model = new PlanMarkModel(_plan, new PieceRules(), InlinePreviewWorker.Instance, _selector);
        _plan.PlacePoint(80, 100);
        _plan.PlacePoint(120, 100);
        _plan.FinishStroke();
        _plan.PlacePoint(80, 130);
    }

    // CA-H094-1
    [Fact]
    public void WithNoTool_ThereAreNoMarksNoPiecesAndNoGhost()
    {
        FollowTheCursor();

        Assert.Empty(_model.Marks);
        Assert.Empty(_model.Pieces.Pieces);
        Assert.Null(_model.Ghost);
    }

    // CA-H094-2 and CA-H094-3
    [Fact]
    public void GoingFromToolToTool_ShowsTheSameAgain_WithoutChangingThePlan()
    {
        _selector.Select(ToolKind.Roads);
        FollowTheCursor();
        var (marks, pieces, ghost, version) = (_model.Marks, _model.Pieces, _model.Ghost, _plan.Version);
        Assert.NotEmpty(marks);
        Assert.NotEmpty(pieces.Pieces);
        Assert.NotNull(ghost);

        // With the terrain tool the marks are those of a pending plan (story 095), over the same pieces.
        _selector.Select(ToolKind.Terrain);
        Assert.Equal(marks.Count, _model.Marks.Count);
        Assert.Same(pieces, _model.Pieces);

        _selector.Exit();
        Assert.Empty(_model.Marks);
        Assert.Empty(_model.Pieces.Pieces);
        Assert.Null(_model.Ghost);

        _selector.Select(ToolKind.Roads);
        Assert.Same(marks, _model.Marks);
        Assert.Same(pieces, _model.Pieces);
        Assert.Same(ghost, _model.Ghost);
        Assert.Equal(version, _plan.Version);
    }

    // CA-H094-4
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhileNothingChanges_TheSameReferencesAreGiven(bool open)
    {
        if (open)
        {
            _selector.Select(ToolKind.Roads);
        }

        var (marks, pieces) = (_model.Marks, _model.Pieces);

        Assert.Same(marks, _model.Marks);
        Assert.Same(pieces, _model.Pieces);
    }

    private void FollowTheCursor() =>
        _model.Follow(new MagnetResult(new Mm2(120_000, 130_000), default, MagnetTarget.None) { PointIndex = -1 }, null);
}
