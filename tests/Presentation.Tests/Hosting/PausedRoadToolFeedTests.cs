using System;
using System.Diagnostics;
using System.Threading;
using TheGrass.Content;
using TheGrass.Game;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.Hosting;

/// <summary>CA-H018pv-6 (publicación 018): a game just created and paused serves the region of the roads tool.</summary>
public sealed class PausedRoadToolFeedTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    [Trait("Category", "Slow")]
    [Fact]
    public void AGameJustCreatedAndPaused_GivesTheRoadsToolTheChunksOfItsRegionWithoutRunningAStep()
    {
        using var game = HostedGame.Create(RepositoryData.Find(), "1", new HostServices(new ManualTime()));
        var region = BaseGameContent.ToolRegion(game.Content);
        var shape = game.RoadWorld.Shape;
        var capture = new CaptureBuilder(shape, region.MarginChunks, region.ColumnFillDepths);
        var plan = new ToolPlan(game.Session.RoadPlanning.Rules.MinNodeSpacingMm);
        using var worker = new PreviewWorker();
        var world = game.RoadWorld with { NewExecutor = () => new ThreadPreviewExecutor(worker) };
        var controller = new RoadPlanController(plan, capture, new OrderTracker(game.Session.PlayerInbox), world);
        // Composed as ValleyTools composes it.
        var view = new BetweenStepsView(game.Session.View, game.Runner, game.Session.World, () => game.Clock.Readout.IsPaused);
        var feed = new RoadToolFeed(view, capture, controller);

        // As the valley does when it is built, and then the player draws in the middle of the map.
        feed.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        var middleM = shape.WidthCells / 2 * GridResolve.CellSizeMm / 1_000.0;
        plan.PlacePoint(middleM, middleM);
        plan.PlacePoint(middleM + 10, middleM);
        plan.FinishStroke();
        int[] planChunks = [ChunkAt(shape.WidthCells / 2, shape.WidthCells / 2, shape.ChunkSideCells, shape.ChunksX)];

        var built = FramesUntil(feed, () => capture.Build(planChunks).Error is null);

        Assert.True(built, capture.Build(planChunks).Error);
        Assert.Equal(0, game.Session.World.StepCount);
    }

    private static int ChunkAt(int cellX, int cellZ, int side, int chunksX) => (cellZ / side * chunksX) + (cellX / side);

    // Frame after frame, as the valley takes the publications, until the condition holds or patience runs out.
    private static bool FramesUntil(RoadToolFeed feed, Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < Patience)
        {
            while (feed.TryTakeNext(out var publication))
            {
                feed.Release(publication);
            }

            feed.Frame(toolOpen: true);
            if (condition())
            {
                return true;
            }

            Thread.Sleep(10);
        }

        return false;
    }
}
