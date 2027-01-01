using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

/// <summary>Story publicación 018: a paused game publishes again between steps what a new interest asks for.</summary>
public sealed class BetweenStepsViewTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly LayerId RegionLayer = new(11);

    private readonly List<string?> _publishingThreads = [];
    private readonly PublishedGame _game;
    private readonly CountingRunner _runner;
    private readonly BetweenStepsView _view;
    private ThreadedSimulationRunner? _threaded;
    private bool _isTimeStopped = true;

    public BetweenStepsViewTests()
    {
        _game = new PublishedGame(publishes: true, PublishTheRegion);
        _runner = new CountingRunner(new InlineSimulationRunner(_game.World));
        _view = new BetweenStepsView(_game.Registry!.View, _runner, _game.World, () => _isTimeStopped);
        _runner.Authorize(1);
        TakeAll();
    }

    public void Dispose() => _threaded?.Dispose();

    // CA-H018pv-1, CA-H018pv-7: the region and its chunks, with no step run and the same hash.
    [Fact]
    public void InAPause_ANewInterest_IsPublishedWithItsChunksWithoutRunningAStep()
    {
        var hash = _game.World.ComputeHash().Total;

        _view.SetInterest(RegionOf(3));
        var publication = Assert.Single(TakeAfterPublishing());

        Assert.Equal([3], publication.ToolRegionChunks);
        Assert.Equal([3], publication.Chunks);
        Assert.Equal(1, publication.Step);
        Assert.Equal(1, _game.World.StepCount);
        Assert.Equal(hash, _game.World.ComputeHash().Total);
        Assert.Equal(1, _runner.BetweenSteps);
    }

    // CA-H018pv-2: with time running, the next step is the only one that publishes the new interest.
    [Fact]
    public void WithTimeRunning_ANewInterest_IsPublishedOnlyByTheNextStep()
    {
        _isTimeStopped = false;

        _view.SetInterest(RegionOf(3));
        Assert.Empty(TakeAfterPublishing());
        _runner.Authorize(2);
        var publication = Assert.Single(TakeAll());

        Assert.Equal((2L, 0), (publication.Step, _runner.BetweenSteps));
        Assert.Equal([3], publication.ToolRegionChunks);
    }

    // CA-H018pv-2: a pause after that step finds the interest already published.
    [Fact]
    public void APauseAfterTheStepThatPublishedTheInterest_PublishesNothingAgain()
    {
        _isTimeStopped = false;
        _view.SetInterest(RegionOf(3));
        TakeAfterPublishing();
        _runner.Authorize(2);
        TakeAll();

        _isTimeStopped = true;

        Assert.Empty(TakeAfterPublishing());
    }

    // CA-H018pv-4
    [Fact]
    public void TwoInterestsInARow_GiveOnePublicationWithTheLast()
    {
        _view.SetInterest(RegionOf(3));
        _view.SetInterest(RegionOf(5));

        var publication = Assert.Single(TakeAfterPublishing());

        Assert.Equal([5], publication.ToolRegionChunks);
        Assert.Equal(1, _runner.BetweenSteps);
    }

    // CA-H018pv-4
    [Fact]
    public void WithoutAChangeOfInterest_NothingIsPublished()
    {
        var interest = RegionOf(3);
        _view.SetInterest(interest);
        TakeAfterPublishing();

        _view.SetInterest(interest);

        Assert.Empty(TakeAfterPublishing());
        Assert.Empty(TakeAfterPublishing());
        Assert.Equal(1, _runner.BetweenSteps);
    }

    // CA-H018pv-3: with the threaded runner the publication runs on the simulation thread, never on the view's.
    [Fact]
    public void WithTheThreadedRunner_TheViewThreadNeverPublishes()
    {
        var game = new PublishedGame(publishes: true, PublishTheRegion);
        game.Registry!.StandAt(default);
        _threaded = new ThreadedSimulationRunner(game.World);
        var view = new BetweenStepsView(game.Registry!.View, _threaded, game.World, () => true);
        _publishingThreads.Clear();

        view.SetInterest(RegionOf(3));
        var publications = TakeAfterPublishing(view);

        Assert.Equal([3], Assert.Single(publications).ToolRegionChunks);
        Assert.Equal(["simulation"], _publishingThreads.Distinct());
        Assert.Equal(0, game.World.StepCount);
    }

    // Review M1 of the preview: what a request threw is thrown once, and the view then goes on delivering.
    [Fact]
    public void ARequestThatThrows_IsThrownOnce_AndTheViewThenGoesOnDelivering()
    {
        _runner.FailsNext = true;
        _view.SetInterest(RegionOf(3));
        TakeAll();
        Assert.True(Finishes(_view.Publishing));

        Assert.Throws<InvalidOperationException>(() => _view.TryTakeNext(out _));
        var again = Record.Exception(() => TakeAll());

        Assert.Null(again);
        Assert.Equal(1, _runner.BetweenSteps);
    }

    // Review M1 of the preview: a failed request leaves the interest to the next step once time runs.
    [Fact]
    public void AfterARequestThatThrew_TheNextStepPublishesTheInterest()
    {
        _runner.FailsNext = true;
        _view.SetInterest(RegionOf(3));
        TakeAll();
        Assert.True(Finishes(_view.Publishing));
        Assert.Throws<InvalidOperationException>(() => _view.TryTakeNext(out _));

        _isTimeStopped = false;
        _runner.Authorize(2);
        List<Taken> taken = [];
        var failure = Record.Exception(() => taken = TakeAll());

        Assert.Null(failure);
        var publication = Assert.Single(taken);
        Assert.Equal(2, publication.Step);
        Assert.Equal([3], publication.ToolRegionChunks);
    }

    // Review m2 of the preview: its contract is of the simulation thread alone, so the view cannot call it.
    [Fact]
    public void TheWorldsPublicationBetweenSteps_IsNotPublic()
    {
        var method = typeof(SimulationWorld).GetMethod(
            nameof(SimulationWorld.PublishBetweenSteps),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        Assert.False(method!.IsPublic);
    }

    // Review m4: the request waits for the simulation thread, so it must not take a worker of the shared pool.
    [Fact]
    public void TheRequest_RunsOnItsOwnThread_NotOnThePool()
    {
        _view.SetInterest(RegionOf(3));
        _view.TryTakeNext(out _);
        var request = _view.Publishing;

        // Taken before a later take drops it as answered.
        Assert.True(request.CreationOptions.HasFlag(System.Threading.Tasks.TaskCreationOptions.LongRunning));
    }

    // Story calidad 059: the view that replaces one that left gets the full snapshot, also with time running.
    [Fact]
    public void WithTimeRunning_ANewViewThatAsksForTheFullSnapshot_GetsIt()
    {
        _view.SetInterest(Whole());
        SnapshotsAfterPublishing(_view);
        _game.Registry!.View.SetInterest(ViewInterest.None);
        _isTimeStopped = false;
        var next = new BetweenStepsView(_game.Registry!.View, _runner, _game.World, () => _isTimeStopped);

        next.SetInterest(Whole());

        Assert.Equal(1, SnapshotsAfterPublishing(next));
    }

    // The valley declares it again with each region of a tool: only the first time cannot wait for a step.
    [Fact]
    public void WithTimeRunning_TheFullSnapshotDeclaredAgain_IsLeftToTheNextStep()
    {
        _view.SetInterest(Whole());
        SnapshotsAfterPublishing(_view);
        _isTimeStopped = false;

        _view.SetInterest(Whole() with { ToolRegionChunks = [3] });

        Assert.Empty(TakeAfterPublishing());
        Assert.Equal(1, _runner.BetweenSteps);
    }

    private static ViewInterest Whole() => new([], NeedsFullSnapshot: true);

    // Takes until the request, if any, is answered, and counts the full snapshots that arrived.
    private static int SnapshotsAfterPublishing(BetweenStepsView view)
    {
        var snapshots = 0;
        for (var round = 0; round < 2; round++)
        {
            while (view.TryTakeNext(out var publication))
            {
                snapshots += publication.Shared<FullSnapshot>().Length;
                view.Release(publication);
            }

            Assert.True(view.Publishing.Wait(Patience));
        }

        return snapshots;
    }

    private static ViewInterest RegionOf(int chunk) => new([], NeedsFullSnapshot: false)
    {
        ToolRegionChunks = [chunk],
    };

    private static int[] ChunksOf(StepPublication publication, LayerId layer) =>
        publication.Chunks.Headers.ToArray().Where(header => header.Layer == layer)
            .Select(header => header.ChunkIndex).ToArray();

    // Waits as the other tests do; the request has its own thread, so it finishes whatever the pool is doing. Its failure is the view's.
    private static bool Finishes(System.Threading.Tasks.Task request)
    {
        try
        {
            return request.Wait(Patience);
        }
        catch (AggregateException)
        {
            return true;
        }
    }

    private List<Taken> TakeAfterPublishing() => TakeAfterPublishing(_view);

    // The first take sends the request, if any; the publication it asked for is taken once it is answered.
    private static List<Taken> TakeAfterPublishing(BetweenStepsView view)
    {
        var taken = TakeAll(view);
        Assert.True(view.Publishing.Wait(Patience));
        taken.AddRange(TakeAll(view));
        return taken;
    }

    private List<Taken> TakeAll() => TakeAll(_view);

    private static List<Taken> TakeAll(BetweenStepsView view)
    {
        var taken = new List<Taken>();
        while (view.TryTakeNext(out var publication))
        {
            taken.Add(new Taken(publication.Step, publication.ToolRegionChunks, ChunksOf(publication, RegionLayer)));
            view.Release(publication);
        }

        return taken;
    }

    private void PublishTheRegion(in PublishContext context, PublicationWriter writer)
    {
        _publishingThreads.Add(Thread.CurrentThread.Name);
        var chunk = new int[ChunkDeltaSet.ValuesPerChunk];
        foreach (var index in context.ToolRegionChunks.IsDefault ? ImmutableArray<int>.Empty : context.ToolRegionChunks)
        {
            writer.AddRegionChunk<int>(RegionLayer, index, context.StepContext.Step, chunk);
        }
    }

    // What a test reads of a publication, copied before it is released.
    private sealed record Taken(long Step, ImmutableArray<int> ToolRegionChunks, int[] Chunks);

    // The inline runner, counting what is asked of it between steps.
    private sealed class CountingRunner(InlineSimulationRunner inner) : ISimulationRunner
    {
        public int BetweenSteps { get; private set; }

        // The next request throws, as a publisher that fails would.
        public bool FailsNext { get; set; }

        public void Authorize(long upToStep) => inner.Authorize(upToStep);

        public void RevokeNotStarted() => inner.RevokeNotStarted();

        public bool TryTakeResult(out StepResult result) => inner.TryTakeResult(out result);

        public ulong HashState() => inner.HashState();

        public T RunBetweenSteps<T>(Func<T> action)
        {
            BetweenSteps++;
            if (FailsNext)
            {
                FailsNext = false;
                throw new InvalidOperationException("A publisher failed.");
            }

            return inner.RunBetweenSteps(action);
        }
    }
}
