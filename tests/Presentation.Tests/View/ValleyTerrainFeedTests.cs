using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using TheGrass.Presentation.Tests.Tools;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The valley of story 019a: a whole game published, the replica of its relief and substrate, the terrain drawn once.
public class ValleyTerrainFeedTests
{
    private const int Chunks = 6;
    private const int StandingStep = 4;

    private static readonly LayerId Relief = TerrainViewLayers.Relief;
    private static readonly LayerId Substrate = TerrainViewLayers.Substrate;
    private static readonly UploadFocus Focus = new(default, default, default);

    private readonly FakeGrid<int> _relief = new(Relief, Chunks);
    private readonly FakeGrid<byte> _substrate = new(Substrate, Chunks);
    private readonly List<string> _log = [];
    private readonly MirrorLayer<int> _reliefReplica = new(Relief, Chunks);
    private readonly PublisherRegistry _registry;
    private readonly CountingView _view;
    private readonly ViewMirror _mirror;
    private readonly ValleyTerrainFeed _feed;

    public ValleyTerrainFeedTests()
    {
        _registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            _relief.Publish(in context, writer);
            _substrate.Publish(in context, writer);
            writer.Add(new ChunkWaterCeilingRow(2, 5));
        });
        _registry.StandAt(ContextOf(StandingStep));
        _view = new CountingView(_registry.View);
        _mirror = new ViewMirror(_reliefReplica, new MirrorLayer<byte>(Substrate, Chunks));
        _feed = new ValleyTerrainFeed(_view, _mirror, new LoggingDraw(_log));
        _relief.Edit(3, chunk: 4, cell: 9, value: 77);
        _substrate.Edit(3, chunk: 1, cell: 0, value: 3);
    }

    [Fact]
    public void TheLayersTheValleyReplicates_AreThoseTheSimulationPublishes()
    {
        ValleyTerrainFeed.NewMirror(new TerrainHeightLayout(32, 32, 16, 2f), out var relief);

        Assert.Equal(TerrainViewLayers.Relief, relief.Id);
        Assert.Equal(0, _mirror.ChunkVersion(TerrainViewLayers.Substrate, 0));
        Assert.Equal(0, ValleyTerrainFeed.NewMirror(new TerrainHeightLayout(32, 32, 16, 2f), out _).ChunkVersion(TerrainViewLayers.Substrate, 3));
    }

    // Story 028b-2: the valley paints from the very substrate replica the mirror fills.
    [Fact]
    public void NewMirror_GivesOutTheSubstrateReplicaItFills()
    {
        var mirror = ValleyTerrainFeed.NewMirror(new TerrainHeightLayout(32, 32, 16, 2f), out var relief, out var substrate);

        Assert.Equal(TerrainViewLayers.Relief, relief.Id);
        Assert.Equal(TerrainViewLayers.Substrate, substrate.Id);
        Assert.Equal(4, substrate.ChunkCount);
        Assert.Equal(0, mirror.ChunkVersion(TerrainViewLayers.Substrate, 3));
    }

    // CA-H019a-2
    [Fact]
    public void Frame_WithTheWholePublication_LeavesTheReplicaWholeAndBuildsOnce()
    {
        PublishWhole();

        _feed.Frame(in Focus);
        _feed.Frame(in Focus);

        Assert.Equal(77, _reliefReplica.Chunk(4)[9]);
        Assert.Equal(3, _mirror.ChunkVersion(Relief, 4));
        Assert.Equal(["snapshot", "frame", "frame"], _log);
        Assert.True(_feed.Built);
    }

    // CA-H019a-2
    [Fact]
    public void Frame_GivesBackEveryPublicationItTook_AlsoThoseWithRowsTheValleyDoesNotUse()
    {
        PublishWhole();
        _registry.Publish(ContextOf(StandingStep + 1));
        _registry.Publish(ContextOf(StandingStep + 2));

        _feed.Frame(in Focus);

        Assert.True(_view.Taken > 0);
        Assert.Equal(_view.Taken, _view.Released);
    }

    // CA-H019a-2
    [Fact]
    public void Frame_AsksForNoColumnLayersNorToolRegion()
    {
        PublishWhole();

        _feed.Frame(in Focus);

        Assert.Empty(_view.LastInterest!.ToolRegionChunks);
        Assert.Empty(_view.LastInterest.ActiveLayers);
    }

    // CA-H019a-4
    [Fact]
    public void Frame_TheSnapshotGoesUpBeforeTheFirstFrameOfUploads()
    {
        PublishWhole();

        _feed.Frame(in Focus);

        Assert.Equal("snapshot", _log[0]);
    }

    [Fact]
    public void Frame_WithNothingPublished_DrawsNothing()
    {
        _feed.Frame(in Focus);

        Assert.Empty(_log);
        Assert.False(_feed.Built);
    }

    // CA-H019a-3
    [Fact]
    public void Frame_AStepThatChangesAReliefChunk_ReachesTheReplicaAndTheChunkEvent()
    {
        PublishWhole();
        _feed.Frame(in Focus);
        var applied = new List<(LayerId Layer, int Chunk)>();
        _mirror.ChunkApplied += (layer, chunk) => applied.Add((layer, chunk));

        _relief.Edit(StandingStep + 1, chunk: 2, cell: 5, value: 123);
        _registry.Publish(ContextOf(StandingStep + 1));
        _feed.Frame(in Focus);

        Assert.Equal(123, _reliefReplica.Chunk(2)[5]);
        Assert.Contains((Relief, 2), applied);
    }

    // CA-H038-1: the camera's water mirror is fed with every publication the valley takes.
    [Fact]
    public void Frame_APublicationWithWater_ReachesTheWaterMirrorOfTheCamera()
    {
        var water = new WaterCeilingMirror(new TerrainHeightLayout(48, 32, 16, 1f));
        var feed = new ValleyTerrainFeed(_view, _mirror, new LoggingDraw(_log), new ValleyConsumers { Water = water });
        PublishWhole();

        feed.Frame(in Focus);

        var chunkTwoCentre = new WorldPoint(40f, 8f);
        Assert.Equal(0.0005f, water.CeilingAt(chunkTwoCentre));
    }

    // CA-H088d4-5: no tool takes part, and the walls are read before the publication goes back.
    [Fact]
    public void Frame_APublicationWithWalls_HandsItToTheBuiltWallsBeforeReleasingIt()
    {
        var harness = BuiltWallsTests.HarnessWith(positions: [0, 1]);
        var walls = new BuiltWalls(new TerrainHeightLayout(64, 64, 16, 2f));
        var runsAtRelease = new List<int>();
        var view = new CountingView(harness.View) { Releasing = () => runsAtRelease.Add(walls.Runs.Count) };
        var mirror = new ViewMirror(new MirrorLayer<int>(Relief, 16));
        var feed = new ValleyTerrainFeed(view, mirror, new LoggingDraw(_log), new ValleyConsumers { Walls = walls });
        harness.PublishStep();

        feed.Frame(in Focus);

        Assert.Equal([1], runsAtRelease);
    }

    private void PublishWhole()
    {
        // The feed has stated its interest on creation: the whole replica and no layer of the tool.
        Assert.True(_registry.PublishBetweenSteps());
    }

    private sealed class LoggingDraw(List<string> log) : ITerrainDraw
    {
        public void UploadSnapshot() => log.Add("snapshot");

        public int UploadFrame(in UploadFocus focus)
        {
            log.Add("frame");
            return 0;
        }

        public void Redraw(int chunk) => log.Add($"redraw {chunk}");
    }

    private sealed class CountingView(ISimulationView inner) : ISimulationView
    {
        public int Taken { get; private set; }

        public int Released { get; private set; }

        public ViewInterest? LastInterest { get; private set; }

        public GameStatePublication GameState => inner.GameState;

        public bool TryTakeNext([NotNullWhen(true)] out StepPublication? publication)
        {
            var found = inner.TryTakeNext(out publication);
            Taken += found ? 1 : 0;
            return found;
        }

        public Action? Releasing { get; init; }

        public void Release(StepPublication publication)
        {
            Releasing?.Invoke();
            Released++;
            inner.Release(publication);
        }

        public void SetInterest(ViewInterest interest)
        {
            LastInterest = interest;
            inner.SetInterest(interest);
        }
    }
}
