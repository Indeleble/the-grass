using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The ditches as the valley takes them from the publications (obras-hidraulicas 017f).</summary>
public sealed class ValleyDitchesTests
{
    // 32 × 32 cells of 2 m in 2 × 2 chunks of 32 m.
    private const int MapCells = 32;
    private const int Chunks = 4;
    private const int CellMm = 2_000;

    // In tenths of a millimetre: a bed 0.3 m under flat ground at 10.3 m.
    private const int Bed = 100_000;
    private const int Ground = 103_000;

    private static readonly DugFieldSettings Settings = new(250, 1_000, 2, 150);
    private static readonly UploadFocus Focus = new(default, default, default);
    private static readonly TerrainHeightLayout Layout = new(MapCells, MapCells, 16, 2f);

    private readonly FakeGrid<int> _relief = new(TerrainViewLayers.Relief, Chunks);
    private readonly FakeGrid<byte> _substrate = new(TerrainViewLayers.Substrate, Chunks);
    private readonly MirrorLayer<int> _reliefReplica = new(TerrainViewLayers.Relief, Chunks);
    private readonly Tiles _tiles = new();
    private readonly DrawLog _draw = new();
    private readonly PublisherRegistry _registry;
    private PublishedDitches _published = new([]);
    private long _step = 1;

    public ValleyDitchesTests()
    {
        for (var chunk = 0; chunk < Chunks; chunk++)
        {
            Level(chunk, Ground);
        }

        _registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            _relief.Publish(in context, writer);
            _substrate.Publish(in context, writer);
            writer.Share(_published);
        });
        _registry.StandAt(ContextOf(_step));
    }

    [Fact]
    public void Frame_ADitchBuiltOnTheWay_SendsItsTileToTheTarget()
    {
        var (feed, _) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);

        _published = new([Straight(1, 500, 4_000, 14_000, 15_000)]);
        Step(feed);

        Assert.Equal([0], _tiles.Resident.Order());
    }

    [Fact]
    public void Frame_ManyTilesAtOnce_GoUpWithinTheCapOfAFrame()
    {
        var (feed, _) = Valley(tilesPerFrameMax: 1);
        LoadGame(feed);
        _published = new(
        [
            Straight(1, 500, 4_000, 14_000, 15_000),
            Straight(2, 500, 36_000, 46_000, 15_000),
            Straight(3, 500, 4_000, 14_000, 47_000),
        ]);

        Step(feed);
        var afterOne = _tiles.Writes;
        feed.Frame(in Focus);
        var afterTwo = _tiles.Writes;
        feed.Frame(in Focus);

        Assert.Equal([1, 2, 3], [afterOne, afterTwo, _tiles.Writes]);
        Assert.Equal([0, 1, 2], _tiles.Resident.Order());
    }

    [Fact]
    public void Frame_LoadingAGameWithDitches_ShowsThemAll()
    {
        _published = new([Straight(1, 500, 4_000, 14_000, 15_000), Straight(2, 500, 36_000, 46_000, 47_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);

        LoadGame(feed);

        Assert.Equal([0, 3], _tiles.Resident.Order());
        Assert.NotNull(ditches.RibbonOf(0));
        Assert.NotNull(ditches.RibbonOf(3));
    }

    [Fact]
    public void Frame_ADitchTakenAway_RemovesItsTile()
    {
        _published = new([Straight(1, 500, 4_000, 14_000, 15_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);

        _published = new([]);
        Step(feed);

        Assert.Equal([0], _tiles.Removed);
        Assert.Empty(_tiles.Resident);
        Assert.Null(ditches.RibbonOf(0));
    }

    [Fact]
    public void Frame_WithoutChanges_AllocatesNothing()
    {
        _published = new([Straight(1, 500, 4_000, 14_000, 15_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        var writes = _tiles.Writes;
        ditches.Apply(publication);
        ditches.Frame();

        var before = GC.GetAllocatedBytesForCurrentThread();
        ditches.Apply(publication);
        ditches.Frame();

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(writes, _tiles.Writes);
    }

    [Fact]
    public void Frame_GroundRaisedBesideADitch_WidensItsRibbon()
    {
        _published = new([Straight(1, 500, 4_000, 14_000, 15_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);
        var before = HalfWidestM(ditches, 0, 15f);

        Level(0, Ground + 9_000, _step + 1);
        Step(feed);

        Assert.InRange(before, 0.25f, 0.51f);
        Assert.InRange(HalfWidestM(ditches, 0, 15f), 0.70f, 0.96f);
    }

    // The edge of the ribbon reads the ground of the chunk next door.
    [Fact]
    public void Frame_GroundChangedInTheNextChunk_RemakesTheRibbonBesideIt()
    {
        _published = new([Straight(1, 500, 4_000, 14_000, 31_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);
        var before = HalfWidestM(ditches, 0, 31f);

        Level(2, Ground + 97_000, _step + 1);
        Step(feed);

        Assert.True(HalfWidestM(ditches, 0, 31f) > before + 0.5f);
    }

    [Fact]
    public void Frame_GroundLoweredAtTheEnd_OpensAMouthThere()
    {
        _published = new([Straight(1, 500, 5_000, 15_000, 15_000)]);
        var (feed, ditches) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);
        var before = ditches.RibbonOf(0)!.Vertices.Max(vertex => vertex.Point.X);

        _relief.Edit(_step + 1, chunk: 0, cell: (7 * 16) + 7, value: Bed - 10_000);
        Step(feed);

        Assert.Equal(15f, before, 0.001f);
        Assert.Equal(14f, ditches.RibbonOf(0)!.Vertices.Max(vertex => vertex.Point.X), 0.001f);
    }

    // What goes up of the ground is not the ditch's to change: the shader carves it.
    [Fact]
    public void Frame_WithADitch_AsksNoChunkOfGroundToBeDrawnAgain()
    {
        var (feed, _) = Valley(tilesPerFrameMax: 8);
        LoadGame(feed);

        _published = new([Straight(1, 500, 4_000, 14_000, 15_000)]);
        Step(feed);

        Assert.NotEmpty(_tiles.Resident);
        Assert.Empty(_draw.Redrawn);
    }

    private (ValleyTerrainFeed Feed, ValleyDitches Ditches) Valley(int tilesPerFrameMax)
    {
        var ditches = new ValleyDitches(
            Settings, new TerrainHeightSampler(_reliefReplica, Layout), _tiles, tilesPerFrameMax);
        var mirror = new ViewMirror(_reliefReplica, new MirrorLayer<byte>(TerrainViewLayers.Substrate, Chunks));

        return (new(_registry.View, mirror, _draw, new ValleyConsumers { Ditches = ditches }), ditches);
    }

    private void LoadGame(ValleyTerrainFeed feed)
    {
        Assert.True(_registry.PublishBetweenSteps());
        feed.Frame(in Focus);
    }

    private void Step(ValleyTerrainFeed feed)
    {
        _registry.Publish(ContextOf(++_step));
        feed.Frame(in Focus);
    }

    private void Level(int chunk, int height, long step = 1)
    {
        for (var cell = 0; cell < ChunkDeltaSet.ValuesPerChunk; cell++)
        {
            _relief.Edit(step, chunk, cell, height);
        }
    }

    private static float HalfWidestM(ValleyDitches ditches, int chunk, float axisZ) =>
        ditches.RibbonOf(chunk)!.Vertices.Max(vertex => Math.Abs(vertex.Point.Z - axisZ));

    // A straight ditch from west to east, with the cells of its chain.
    private static PublishedDitch Straight(long id, int widthMm, int fromX, int toX, int z)
    {
        var faces = (toX - fromX) / CellMm;
        var cells = Enumerable.Range(0, faces + 1)
            .Select(k => new CellIndex((z / CellMm * MapCells) + ((fromX + (k * CellMm)) / CellMm)))
            .ToArray();

        return new(
            id, 0, widthMm, [new(fromX, z), new(toX, z)],
            [.. Enumerable.Repeat(new PublishedDitchFace(CellMm, Bed), faces)], cells);
    }

    private sealed class Tiles : IDugFieldTarget
    {
        public HashSet<int> Resident { get; } = [];

        public List<int> Removed { get; } = [];

        public int Writes { get; private set; }

        public bool WriteDugTile(int chunkIndex, DugFieldTile tile)
        {
            Writes++;
            Resident.Add(chunkIndex);
            return true;
        }

        public bool RemoveDugTile(int chunkIndex)
        {
            Removed.Add(chunkIndex);
            return Resident.Remove(chunkIndex);
        }

        public void CommitDugTiles()
        {
        }
    }

    private sealed class DrawLog : ITerrainDraw
    {
        public List<int> Redrawn { get; } = [];

        public void UploadSnapshot()
        {
        }

        public int UploadFrame(in UploadFocus focus) => 0;

        public void Redraw(int chunk) => Redrawn.Add(chunk);
    }
}
