using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Tests.Tools;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Story suavizado 007: what has been dug as the valley draws it, from the publication to the uploads.
public class ValleyDugTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int Ground = 100_000;
    private const int Bottom = 90_000;
    private const int BesideTheTrench = 9;
    private const byte Soil = 0;
    private const byte Dug = 1;

    private static readonly PaintColour SoilColour = new(100, 80, 40);
    private static readonly PaintColour DugColour = new(30, 20, 10);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, 2f);
    private static readonly ValleyDugSettings Settings =
        new(new DugFieldSettings(500, 6_000, BankSlopeRatio: 1, ToeInsetMm: 300), 8, Shape.ChunkCount, Shape.ChunkCount);

    private readonly FakeGrid<int> _heights = new(new LayerId(1), Shape.ChunkCount);
    private readonly FakeGrid<byte> _substrates = new(new LayerId(2), Shape.ChunkCount);
    private readonly FakeGrid<byte> _green = new(new LayerId(8), Shape.ChunkCount);
    private readonly FakeGrid<byte> _dry = new(new LayerId(9), Shape.ChunkCount);
    private readonly MirrorLayer<int> _relief;
    private readonly MirrorLayer<byte> _substrate;
    private readonly GreeneryReplica _greenery;
    private readonly PublisherRegistry _registry;
    private readonly ViewMirror _mirror;
    private readonly Tiles _tiles = new();
    private readonly ValleyDug _dug;
    private long _step;

    public ValleyDugTests()
    {
        _registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            _heights.Publish(in context, writer);
            _substrates.Publish(in context, writer);
            _green.Publish(in context, writer);
            _dry.Publish(in context, writer);
        });
        _mirror = ValleyTerrainFeed.NewMirror(Layout, out _relief, out _substrate, out _greenery);
        _dug = NewDug(Settings);
        _mirror.ChunkApplied += _dug.OnChunkApplied;
        for (var row = 0; row < MapSide; row++)
        {
            for (var column = 0; column < MapSide; column++)
            {
                Set(column, row, Ground, Soil, 200, 50);
            }
        }

        Publish();
    }

    [Fact]
    public void Frame_AfterDigging_WritesTheTilesAndAsksToDrawTheirChunksAgain()
    {
        Excavate();

        var redraw = _dug.Frame();

        Assert.NotEmpty(_tiles.Written);
        Assert.Contains(0, _tiles.Resident);
        Assert.Equal(_tiles.Resident.Order(), redraw.Order());
        Assert.Equal(1, _tiles.Commits);
    }

    [Fact]
    public void HeightsOf_UnderAShape_GivesTheGroundAsIfThereWereNoTrench()
    {
        Excavate();
        _dug.Frame();

        var heights = _dug.HeightsOf(0, _relief.Chunk(0));

        Assert.Equal(Ground, heights[At(15, 10)]);
        // The replica keeps what the simulation says.
        Assert.Equal(Bottom, _relief.Chunk(0)[At(15, 10)]);
    }

    [Fact]
    public void Recolour_UnderAShape_GivesTheColourOfTheSidesAndLeavesTheRest()
    {
        Excavate();
        _dug.Frame();
        var colours = new PaintColour[ChunkDeltaSet.ValuesPerChunk];
        Array.Fill(colours, DugColour);

        _dug.Recolour(0, colours);

        Assert.Equal(SoilColour, colours[At(15, 10)]);
        Assert.Equal(DugColour, colours[At(0, 0)]);
    }

    [Fact]
    public void Regrass_UnderAShape_GivesTheGrassOfTheSides()
    {
        Excavate();
        _dug.Frame();
        var green = _greenery.Green.Chunk(0);
        var dry = _greenery.Dry.Chunk(0);

        _dug.Regrass(0, ref green, ref dry);

        Assert.Equal(200, green[At(15, 10)]);
        Assert.Equal(50, dry[At(15, 10)]);
        Assert.Equal(0, _greenery.Green.Chunk(0)[At(15, 10)]);
    }

    [Fact]
    public void Drawn_WithNothingDug_IsTheReplicaItself()
    {
        Assert.Empty(_dug.Frame());

        var heights = _dug.HeightsOf(0, _relief.Chunk(0));
        var green = _greenery.Green.Chunk(0);
        var dry = _greenery.Dry.Chunk(0);
        _dug.Regrass(0, ref green, ref dry);

        Assert.True(heights == _relief.Chunk(0));
        Assert.True(green == _greenery.Green.Chunk(0));
        Assert.True(dry == _greenery.Dry.Chunk(0));
        Assert.Empty(_tiles.Written);
    }

    // Without its tile the shader cannot carve the trench: the ground goes up as it is, never filled over.
    [Fact]
    public void HeightsOf_WhenItsTileDoesNotFit_GivesTheRealGround()
    {
        _tiles.Capacity = 0;
        Excavate();

        _dug.Frame();

        Assert.Equal(Bottom, _dug.HeightsOf(0, _relief.Chunk(0))[At(15, 10)]);
    }

    // The tiles go up a few per frame, and the ground of a chunk is filled over only once its own is there.
    [Fact]
    public void Frame_WithOneTilePerFrame_AsksForEachChunkAsItsTileArrives()
    {
        var dug = NewDug(Settings with { TilesPerFrameMax = 1 });
        _mirror.ChunkApplied += dug.OnChunkApplied;
        Excavate(dug);

        var first = dug.Frame().ToArray();
        var second = dug.Frame().ToArray();

        Assert.Single(first);
        Assert.Single(second);
        Assert.NotEqual(first[0], second[0]);
    }

    [Fact]
    public void Frame_AfterFillingBack_DrawsTheRealGroundAgain()
    {
        Excavate();
        _dug.Frame();
        foreach (var cell in Cells())
        {
            Set(cell.Value % MapSide, cell.Value / MapSide, Ground, Soil, 0, 0);
        }

        Publish();

        var redraw = _dug.Frame();

        Assert.Contains(0, redraw);
        Assert.True(_dug.HeightsOf(0, _relief.Chunk(0)) == _relief.Chunk(0));
        Assert.Empty(_tiles.Resident);
    }

    [Fact]
    public void Frame_WithoutChanges_AsksForNothingAndReservesNothing()
    {
        Excavate();
        _dug.Frame();
        _dug.Frame();
        var before = GC.GetAllocatedBytesForCurrentThread();

        var redraw = _dug.Frame();
        _dug.HeightsOf(0, _relief.Chunk(0));

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(redraw);
    }

    // The grass of the whole map is published at the end of each day: a game with no trench does nothing for it.
    [Fact]
    public void Frame_WithNothingDugAndTheGrassChangedEverywhere_ReservesNothing()
    {
        _dug.Frame();
        ChangeTheGrassEverywhere(150);
        _dug.Frame();
        ChangeTheGrassEverywhere(100);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var redraw = _dug.Frame();

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(redraw);
    }

    [Fact]
    public void Frame_WithTheGrassChangedEverywhere_FillsAgainOnlyWhereSomethingIsDug()
    {
        Excavate();
        _dug.Frame();
        ChangeTheGrassEverywhere(150);

        var redraw = _dug.Frame();

        Assert.Equal(Cells().Select(cell => Layout.ChunkOf(cell.Value % MapSide, cell.Value / MapSide)).Distinct().Order(), redraw);
    }

    // The uploads of terrain and grass read what is drawn, not the replica.
    [Fact]
    public void UploadFrame_OfTheTerrainAndTheGrass_SendsWhatIsDrawn()
    {
        Excavate();
        _dug.Frame();
        var target = new Uploaded();
        var limits = new UploadLimits(4, 16, 0, 0);
        var layout = new UploadLayout(4, 4, 4, 32f);
        var palette = Palette();
        var pump = new TerrainUploadPump(_relief, limits, layout, new TerrainColourFeed(_substrate, palette, target))
        {
            Drawn = _dug,
        };
        var grass = new GreeneryFeed(_greenery, limits, layout, target) { Drawn = _dug };
        pump.OnChunkApplied(_relief.Id, 0);
        grass.OnChunkApplied(_greenery.Green.Id, 0);
        var focus = new UploadFocus(default, default, default);

        pump.UploadFrame(in focus, target);
        grass.UploadFrame(in focus);

        Assert.Equal(Ground, target.Heights![At(15, 10)]);
        Assert.Equal(SoilColour, target.Colours![At(15, 10)]);
        Assert.Equal(200, target.Green![At(15, 10)]);
        Assert.Equal(50, target.Dry![At(15, 10)]);
    }

    // The feed hands the dug of each publication to the valley and draws again what it asks for.
    [Fact]
    public void Feed_APublicationWithSomethingDug_WritesItsTilesAndRedrawsTheGroundAndItsGrass()
    {
        var harness = new TerrainHarness();
        var shape = new ExcavationShape([new Mm2(4_000, 8_000), new Mm2(20_000, 8_000)], 4_000, new Elevation(TerrainHarness.Ground));
        ImmutableArray<CellIndex> cells =
            [.. StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, TerrainHarness.Shape)];
        var order = harness.Works.Create(
            cells.Select(cell => new SegmentDefinition(
                SegmentTask.Cut, new Duration(1_000), [new TargetCell(cell, shape.Bottom)])).ToArray(),
            shapes: [shape]);
        foreach (var segment in harness.Works.Segments.Of(order).ToArray())
        {
            Assert.True(harness.Works.TryMove(segment, SegmentState.InProgress));
            Assert.True(harness.Works.TryMove(segment, SegmentState.Finished));
        }

        var mirror = ValleyTerrainFeed.NewMirror(Layout, out var relief, out var substrate, out var greenery);
        var sources = new UndugSources(relief, substrate, Palette(), greenery);
        var dug = new ValleyDug(Settings, Layout, sources, _tiles);
        var draw = new Redraws();
        var target = new Uploaded();
        var limits = new UploadLimits(Layout.ChunkSideCells, Layout.ChunkSideCells, 0, 0);
        var grass = new GreeneryFeed(greenery, limits, new UploadLayout(4, 4, 4, 32f), target) { Drawn = dug };
        var feed = new ValleyTerrainFeed(
            harness.View, mirror, draw, new ValleyConsumers { Dug = dug, Greenery = grass });
        var focus = new UploadFocus(default, default, default);
        // With the full snapshot the valley asked for, so that the terrain counts as built.
        harness.PublishFull();

        feed.Frame(in focus);

        Assert.NotEmpty(_tiles.Written);
        Assert.Equal(_tiles.Resident.Order(), draw.Chunks.Order());
        Assert.Equal(_tiles.Resident.Order(), target.GrassChunks.Order());
    }

    private static CellIndex[] Cells() => [.. StrokeBand.Cells(Trench().Axis.AsMemory(), Trench().WidthMm, Shape)];

    private static ExcavationShape Trench() =>
        new([new Mm2(20_000, 22_000), new Mm2(44_000, 22_000)], 4_000, new Elevation(Bottom));

    private static SubstratePalette Palette() =>
        new(["soil", "dug"], new Dictionary<string, PaintColour> { ["soil"] = SoilColour, ["dug"] = DugColour });

    private static int At(int column, int row) => Layout.IndexInChunk(column, row);

    private ValleyDug NewDug(ValleyDugSettings settings) =>
        new(settings, Layout, new UndugSources(_relief, _substrate, Palette(), _greenery), _tiles);

    private void Excavate(ValleyDug? dug = null)
    {
        foreach (var cell in Cells())
        {
            Set(cell.Value % MapSide, cell.Value / MapSide, Bottom, Dug, 0, 0);
        }

        Publish();
        (dug ?? _dug).Take([new PublishedExcavation(1, [Trench()], [.. Cells().OrderBy(cell => cell.Value)])]);
    }

    private void ChangeTheGrassEverywhere(byte green)
    {
        for (var chunk = 0; chunk < Shape.ChunkCount; chunk++)
        {
            for (var column = 0; column < ChunkSide; column++)
            {
                _green.Edit(_step + 1, chunk, At(column, BesideTheTrench), green);
            }
        }

        Publish();
    }

    private void Set(int column, int row, int height, byte substrate, byte green, byte dry)
    {
        var (chunk, at) = (Layout.ChunkOf(column, row), At(column, row));
        _heights.Edit(_step + 1, chunk, at, height);
        _substrates.Edit(_step + 1, chunk, at, substrate);
        _green.Edit(_step + 1, chunk, at, green);
        _dry.Edit(_step + 1, chunk, at, dry);
    }

    private void Publish()
    {
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        _mirror.Apply(publication);
        _registry.View.Release(publication);
    }

    private sealed class Tiles : IDugFieldTarget
    {
        public int Capacity { get; set; } = int.MaxValue;

        public List<int> Written { get; } = [];

        public HashSet<int> Resident { get; } = [];

        public int Commits { get; private set; }

        public bool WriteDugTile(int chunkIndex, DugFieldTile tile)
        {
            if (!Resident.Contains(chunkIndex) && Resident.Count >= Capacity)
            {
                return false;
            }

            Written.Add(chunkIndex);
            Resident.Add(chunkIndex);
            return true;
        }

        public bool RemoveDugTile(int chunkIndex) => Resident.Remove(chunkIndex);

        public void CommitDugTiles() => Commits++;
    }

    private sealed class Redraws : ITerrainDraw
    {
        public List<int> Chunks { get; } = [];

        public void UploadSnapshot()
        {
        }

        public int UploadFrame(in UploadFocus focus) => 0;

        public void Redraw(int chunk) => Chunks.Add(chunk);
    }

    private sealed class Uploaded : ITerrainUploadTarget, ITerrainColourTarget, IGreeneryTarget
    {
        public int[]? Heights { get; private set; }

        public PaintColour[]? Colours { get; private set; }

        public byte[]? Green { get; private set; }

        public byte[]? Dry { get; private set; }

        public List<int> GrassChunks { get; } = [];

        public bool HasStaleColourMipmaps => false;

        public void UploadChunk(int chunkIndex, ReadOnlySpan<int> heights) => Heights = heights.ToArray();

        public void UploadColours(int chunkIndex, ReadOnlySpan<PaintColour> colours) => Colours = colours.ToArray();

        public void CommitUploads()
        {
        }

        public void RefreshColourMipmaps(int regionsMax)
        {
        }

        public void UploadGreenery(int chunkIndex, ReadOnlySpan<byte> green, ReadOnlySpan<byte> dry)
        {
            GrassChunks.Add(chunkIndex);
            (Green, Dry) = (green.ToArray(), dry.ToArray());
        }

        public void CommitGreenery()
        {
        }
    }
}
