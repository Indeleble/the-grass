using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 091: a trench whose points are as close as the data allows is still evaluated.</summary>
public class TerrainPointSpacingTests
{
    // The minimum of min_terrain_point_spacing_m in data/game/tools/drawing.schema.json.
    private const int LeastSpacingMm = 100;

    [Fact]
    public void ATrench_WithPointsTheLeastSpacingApart_IsEvaluatedAndConfirmed()
    {
        var game = new TerrainHarness(pointSpacingMm: LeastSpacingMm);
        game.Publish();
        for (var point = 0; point < 40; point++)
        {
            Assert.Null(game.Plan.PlacePoint(40 + (point * 0.1), 41));
        }

        game.Plan.FinishStroke();
        game.Controller.Frame();

        var part = Assert.Single(game.Controller.View!.Evaluation!.Parts);
        Assert.Empty(part.Reasons);
        game.Controller.Confirm();
        game.Controller.Frame();
        Assert.Single(game.Inbox.Submitted);
    }

    // The shortest trench there can be: two points, both in one cell.
    [Fact]
    public void ATrench_OfTwoPointsTheLeastSpacingApart_IsEvaluated()
    {
        var game = new TerrainHarness(pointSpacingMm: LeastSpacingMm);
        game.Publish();
        game.Plan.PlacePoint(40.5, 41.5);
        game.Plan.PlacePoint(40.6, 41.5);
        game.Plan.FinishStroke();

        game.Controller.Frame();

        Assert.Single(game.Controller.View!.Evaluation!.Parts);
    }
}
