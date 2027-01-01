using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story calidad-de-codigo 008: when a tool asks about its plan and when the answer no longer holds.</summary>
public class PlanQueryTests
{
    private const int Read = 5;

    private static readonly ImmutableArray<int> Region = [4, Read];

    // Only its capture and its publications are used: what a publication changes in what a plan reads.
    private readonly TerrainHarness _ground = new();
    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private int _asked;

    [Fact]
    public void ThePlanThatIsTheSame_IsNotAskedAgain()
    {
        var query = Served(Query());
        Draw();

        query.Frame();
        query.Frame();

        Assert.Equal(1, _asked);
        Assert.Equal(_plan.Version, query.Current?.Version);
    }

    [Fact]
    public void ANewPlan_IsAsked()
    {
        var query = Served(Query());
        Draw();
        query.Frame();

        _plan.PlacePoint(60, 41);
        query.Frame();

        Assert.Equal(2, _asked);
        Assert.Equal(_plan.Version, query.Current?.Version);
    }

    [Fact]
    public void APublication_AsksAgain_OnlyIfItChangedWhatThePlanReads()
    {
        var query = Served(Query());
        Draw();
        query.Frame();

        query.PublicationApplied(Region);
        query.Frame();
        Assert.Equal(1, _asked);

        _ground.Publish();
        query.PublicationApplied(Region);
        query.Frame();
        Assert.Equal(2, _asked);
    }

    // The change is looked for once per publication taken, not every frame.
    [Fact]
    public void AChangeWithNoPublicationTaken_IsNotLookedFor()
    {
        var query = Served(Query());
        Draw();
        query.Frame();

        _ground.Publish();
        query.Frame();

        Assert.Equal(1, _asked);
    }

    [Fact]
    public void WithoutTheDeclaredRegionServed_ItWaits()
    {
        var query = Query();
        Assert.Equal(Region.AsEnumerable(), query.Declared(Region).AsEnumerable());
        Draw();

        query.Frame();
        query.PublicationApplied([4]);
        query.Frame();
        Assert.Equal(0, _asked);

        query.PublicationApplied(Region);
        query.Frame();
        Assert.Equal(1, _asked);
    }

    [Fact]
    public void ARegionGivenToTheFrame_IsTheOneAwaited()
    {
        var query = Query();
        query.PublicationApplied(Region);
        Draw();

        query.FrameAwaiting([Read, 6]);
        Assert.Equal(0, _asked);

        query.FrameAwaiting(Region);
        Assert.Equal(1, _asked);
        Assert.True(query.Covers([4]));
        Assert.False(query.Covers([6]));
    }

    [Fact]
    public void TheAnswerOfAnOlderVersion_IsNotShown()
    {
        var executor = new HeldExecutor(held: true);
        var query = Served(Query(executor));
        Draw();
        query.Frame();
        _plan.PlacePoint(60, 41);

        executor.Finish();
        query.Collect();

        Assert.Null(query.Current);
        query.Frame();
        executor.Finish();
        query.Collect();
        Assert.Equal(_plan.Version, query.Current?.Version);
    }

    [Fact]
    public void APlanWithNothingToAskAbout_IsNotLookedAtAgainUntilItChanges()
    {
        var query = Served(Query(nothingToAsk: true));
        Draw();

        query.Frame();
        query.Frame();

        Assert.Equal(1, _asked);
        Assert.Null(query.Current);
    }

    [Fact]
    public void TheStrokesThatEnter_AreThoseFinishingWouldKeep_AndTheChunksThoseOfAllShown()
    {
        var shown = new List<int>();
        var strokes = new PlanStrokes(_plan, seen =>
        {
            shown.Add(seen.Count);
            return [seen.Count];
        });
        Draw();
        _plan.PlacePoint(40, 61);

        Assert.Single(strokes.Kept);
        Assert.Equal([2], strokes.Chunks.AsEnumerable());
        Assert.Equal([2], shown);

        _plan.PlacePoint(50, 61);

        Assert.Equal(2, strokes.Kept.Length);
        Assert.Equal([2, 2], shown);
    }

    private void Draw()
    {
        _plan.PlacePoint(40, 41);
        _plan.PlacePoint(50, 41);
        _plan.FinishStroke();
    }

    private static PlanQuery<string> Served(PlanQuery<string> query)
    {
        query.Declared(Region);
        query.PublicationApplied(Region);
        return query;
    }

    private PlanQuery<string> Query(IPreviewExecutor? executor = null, bool nothingToAsk = false)
    {
        var seen = new PreviewQuery<string>(new Buildable(), executor ?? new InlinePreviewExecutor());
        var question = new PlanQuestion<string>("tool", () => [Read], _ =>
        {
            _asked++;
            return nothingToAsk ? null : new("plan", new PreviewCapture(null!, 1));
        });

        return new PlanQuery<string>(_plan, _ground.Capture, seen, question);
    }

    private sealed class Buildable : IPlanEvaluator<string>
    {
        public void Evaluate(in string plan, IWorldReaders world, PlanEvaluation result) =>
            result.AddPart(PlanPartClass.Buildable);
    }
}
