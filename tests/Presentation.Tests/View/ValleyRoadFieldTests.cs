using System;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Story render-del-terreno-y-camara 023c: the roads of the game, from the published network to the drawn terrain.
public class ValleyRoadFieldTests
{
    private const int ChunksX = 6;
    private const int ChunkSideMm = 32_000;
    private const int Middle = 16_000;
    private const int TilesPerFrameMax = 2;
    private const int FramesToEmptyTheQueue = 4;
    private const int StandingStep = 4;

    private static readonly RoadFieldSettings Settings = new(ChunkSideMm, 500, 2_000);
    private static readonly TerrainHeightLayout Layout = new(ChunksX * 16, 16, 16, 2f);
    private static readonly UploadFocus Focus = new(default, default, default);

    private readonly RoadNetwork _network = new(ChunksX, 1, ChunkSideMm);
    private readonly PublisherRegistry _registry = new();
    private readonly RecordingRoadTarget _target = new();
    private readonly ValleyRoadField _field;
    private readonly ValleyTerrainFeed _feed;
    private long _step = StandingStep;

    public ValleyRoadFieldTests()
    {
        var relief = new FakeGrid<int>(TerrainViewLayers.Relief, ChunksX);
        _registry.Register(new FakePublisher((in PublishContext context, PublicationWriter writer) => relief.Publish(in context, writer)));
        _registry.Register(new RoadNetworkPublisher(_network));
        _registry.StandAt(ContextOf(StandingStep));
        _field = new ValleyRoadField(Settings, Layout, TilesPerFrameMax, _target);
        var mirror = ValleyTerrainFeed.NewMirror(Layout, out _);
        _feed = new ValleyTerrainFeed(_registry.View, mirror, new NoDraw(), new ValleyConsumers { Roads = _field });
    }

    // CA-H023c-1: the publisher shares one object while the network does not change, and it is read once.
    [Fact]
    public void Take_TwoPublicationsWithTheSameNetwork_IsReadOnce()
    {
        AddBuilt(0, 0);
        var network = PublishedNetwork();
        Assert.Same(network, PublishedNetwork());

        Assert.Equal(1, new[] { _field.Take(network), _field.Take(network) }.Count(read => read));
    }

    // CA-H023c-1: a road confirmed while playing reaches the terrain, and only its chunks go up.
    [Fact]
    public void Frame_NetworkWithOneMoreSection_WritesTheTilesOfItsChunks()
    {
        AddBuilt(0, 0);
        BuildTheTerrain();
        Assert.Equal([0], _target.Written);
        _target.Clear();

        AddBuilt(3, 4);
        PublishAndDraw();

        Assert.Equal([3, 4], _target.Written.Order());
        Assert.Equal(RoadFieldKind.Built, _target.Tiles[3].KindAt(Middle / Settings.CellMm, Middle / Settings.CellMm));
        Assert.Empty(_target.Removed);
    }

    // CA-H023c-2
    [Fact]
    public void Frame_WithNoNewPublication_AllocatesNothing()
    {
        AddBuilt(0, 1);
        BuildTheTerrain();
        Assert.NotEmpty(_target.Written);
        _target.Clear();

        var before = GC.GetAllocatedBytesForCurrentThread();
        _feed.Frame(in Focus);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(0, _target.Calls);
    }

    // CA-H023c-2: reading a network copies its axes, so a repeated one that allocates nothing has not been read.
    [Fact]
    public void Take_TheSameNetworkAgain_AllocatesNothing()
    {
        AddBuilt(0, 1);
        var network = PublishedNetwork();
        Assert.True(_field.Take(network));

        var before = GC.GetAllocatedBytesForCurrentThread();
        var read = _field.Take(network);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.False(read);
        Assert.Equal(0, allocated);
    }

    // CA-H023c-2
    [Fact]
    public void Frame_ManyChunksMarked_UploadsTheCapAndCommitsOncePerFrame()
    {
        BuildTheTerrain();
        AddBuilt(0, 4);
        _registry.Publish(ContextOf(++_step));

        _feed.Frame(in Focus);

        Assert.Equal(TilesPerFrameMax, _target.Written.Count);
        Assert.Equal(1, _target.Commits);
    }

    // CA-H023c-2: a network that comes before the terrain waits for it.
    [Fact]
    public void Frame_NetworkBeforeTheTerrainIsBuilt_GoesUpOnlyOnceItIs()
    {
        AddBuilt(2, 2);
        _registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: false));
        PublishAndDraw();
        Assert.False(_feed.Built);
        Assert.Equal(0, _target.Calls);

        _registry.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        BuildTheTerrain();

        Assert.Equal([2], _target.Written);
    }

    // CA-H023c-3
    [Theory]
    [InlineData(RoadSectionState.UnderConstruction, RoadSectionState.Cancelled)]
    [InlineData(RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Dismantling, RoadSectionState.Dismantled)]
    public void Frame_SectionThatEnds_TakesItsTilesAway(params RoadSectionState[] states)
    {
        ArgumentNullException.ThrowIfNull(states);
        var section = Add(1, 2);
        foreach (var state in states[..^1])
        {
            _network.Transition(section, state);
        }

        BuildTheTerrain();
        Assert.Equal([1, 2], _target.Written.Order());
        _target.Clear();

        _network.Transition(section, states[^1]);
        PublishAndDraw();

        Assert.Equal([1, 2], _target.Removed.Order());
        Assert.Empty(_target.Written);
    }

    // CA-H023c-3: a chunk that keeps another road is drawn again, not emptied.
    [Fact]
    public void Frame_SectionRemovedNextToAnother_OnlyEmptiesTheChunksLeftWithoutARoad()
    {
        AddBuilt(1, 1);
        var gone = AddBuilt(1, 2);
        BuildTheTerrain();
        _target.Clear();

        _network.RemoveSection(gone);
        PublishAndDraw();

        Assert.Equal([1], _target.Written);
        Assert.Equal([2], _target.Removed);
    }

    // Story caminos 038: a footbridge is a mesh of its own, it is not painted on the ground under it as well.
    [Fact]
    public void Take_AFootbridge_PaintsNoTileUnderIt()
    {
        var target = new RecordingRoadTarget();
        var field = new ValleyRoadField(Settings, Layout, TilesPerFrameMax, target, footbridgeTypeId: 1);
        AddBuilt(0, 0);
        AddBuilt(3, 3, typeId: 1);

        field.Take(PublishedNetwork());
        field.UploadFrame();

        Assert.Equal([0], target.Written);
    }

    private void BuildTheTerrain()
    {
        Assert.True(_registry.PublishBetweenSteps());
        Draw();
        Assert.True(_feed.Built);
    }

    private void PublishAndDraw()
    {
        _registry.Publish(ContextOf(++_step));
        Draw();
    }

    private void Draw()
    {
        for (var frame = 0; frame < FramesToEmptyTheQueue; frame++)
        {
            _feed.Frame(in Focus);
        }
    }

    private PublishedRoadNetwork PublishedNetwork()
    {
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        var network = publication.Shared<PublishedRoadNetwork>()[^1];
        _registry.View.Release(publication);
        return network;
    }

    private RoadSectionId AddBuilt(int fromChunk, int toChunk, int typeId = 0)
    {
        var section = Add(fromChunk, toChunk, typeId);
        _network.Transition(section, RoadSectionState.UnderConstruction);
        _network.Transition(section, RoadSectionState.Built);
        return section;
    }

    // A road along the middle of the map that stays well inside its first and last chunks.
    private RoadSectionId Add(int fromChunk, int toChunk, int typeId = 0)
    {
        var (start, end) = (
            new Mm2((fromChunk * ChunkSideMm) + 8_000, Middle), new Mm2((toChunk * ChunkSideMm) + 24_000, Middle));
        return _network.AddSection(new RoadSectionDraft(
            _network.AddRoad(), _network.AddNode(start, 0), _network.AddNode(end, 0), typeId, 3_000,
            RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(start), new StrokePoint(end)], [default])));
    }

    private sealed class NoDraw : ITerrainDraw
    {
        public void UploadSnapshot()
        {
        }

        public int UploadFrame(in UploadFocus focus) => 0;

        public void Redraw(int chunk)
        {
        }
    }
}
