using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The ground "as if there were no trench" under the drawn shapes (terraforming, "the shape of what is dug").
public class UndugGroundTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int Ground = 100_000;
    private const int Bottom = 90_000;
    private const int Radius = 8;
    private const byte Soil = 0;
    private const byte Dug = 1;

    private static readonly PaintColour SoilColour = new(100, 80, 40);
    private static readonly PaintColour DugColour = new(30, 20, 10);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, 2f);

    private readonly FakeGrid<int> _heights = new(new LayerId(1), Shape.ChunkCount);
    private readonly FakeGrid<byte> _substrates = new(new LayerId(2), Shape.ChunkCount);
    private readonly FakeGrid<byte> _green = new(new LayerId(8), Shape.ChunkCount);
    private readonly FakeGrid<byte> _dry = new(new LayerId(9), Shape.ChunkCount);
    private readonly MirrorLayer<int> _relief;
    private readonly PublisherRegistry _registry;
    private readonly ViewMirror _mirror;
    private readonly DugField _field;
    private readonly UndugGround _undug;
    private readonly UndugSources _sources;
    private long _step;

    public UndugGroundTests()
    {
        _registry = Registry((in PublishContext context, PublicationWriter writer) =>
        {
            _heights.Publish(in context, writer);
            _substrates.Publish(in context, writer);
            _green.Publish(in context, writer);
            _dry.Publish(in context, writer);
        });
        _mirror = ValleyTerrainFeed.NewMirror(Layout, out _relief, out var substrate, out var greenery);
        var palette = new SubstratePalette(
            ["soil", "dug"],
            new Dictionary<string, PaintColour> { ["soil"] = SoilColour, ["dug"] = DugColour });
        _field = new DugField(new DugFieldSettings(500, 6_000, BankSlopeRatio: 1, ToeInsetMm: 300), Layout, _relief);
        _sources = new UndugSources(_relief, substrate, palette, greenery);
        _undug = new UndugGround(_field, _sources, Layout, Radius, chunksPerUpdate: Shape.ChunkCount);
        _mirror.ChunkApplied += _field.OnChunkApplied;
        _mirror.ChunkApplied += _undug.OnChunkApplied;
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
    public void Update_UnderAShape_GivesTheHeightColourAndGrassOfTheSides()
    {
        Excavate(Entry(1, Trench()));

        var cell = Undug(15, 10);

        Assert.Equal(new UndugCell(Ground, SoilColour, 200, 50), cell);
        // Nothing of the replica changes: what is on screen stays.
        Assert.Equal(Bottom, _relief.Chunk(0)[Layout.IndexInChunk(15, 10)]);
    }

    [Fact]
    public void Update_BetweenTwoSidesOfDifferentHeight_FillsEachCellFromTheNearest()
    {
        for (var row = 12; row < 20; row++)
        {
            for (var column = 0; column < MapSide; column++)
            {
                Set(column, row, Ground + 10_000, Soil, 200, 50);
            }
        }

        Excavate(Entry(1, Trench()));

        var (north, south) = (Undug(15, 10).HeightUnits, Undug(15, 11).HeightUnits);

        Assert.InRange(north, Ground, Ground + 2_000);
        Assert.InRange(south, Ground + 8_000, Ground + 10_000);
    }

    [Fact]
    public void Update_OfATrenchWithoutShape_LeavesItAsItIs()
    {
        // One of an old game, not published, and one of a road, published without a shape.
        Set(5, 30, Bottom, Dug, 0, 0);
        var road = new PublishedExcavation(2, [], [Cell(6, 30)]);
        Set(6, 30, Bottom, Dug, 0, 0);

        Excavate(Entry(1, Trench()), road);

        Assert.False(_undug.TryGet(Cell(5, 30).Value, out _));
        Assert.False(_undug.TryGet(Cell(6, 30).Value, out _));
        Assert.False(_undug.TryGet(Cell(15, 9).Value, out _));
    }

    [Fact]
    public void Update_OfABatterCellNearTheShape_CoversItAndNotOneFarAway()
    {
        var shape = Trench();
        Set(15, 9, Bottom + 5_000, Dug, 0, 0);
        Set(40, 40, Bottom + 5_000, Dug, 0, 0);

        Excavate(Entry(1, shape, Cell(15, 9), Cell(40, 40)));

        Assert.Equal(Ground, Undug(15, 9).HeightUnits);
        Assert.False(_undug.TryGet(Cell(40, 40).Value, out _));
    }

    [Fact]
    public void Update_OfABatterCellBesideAShapeFilledBack_DoesNotCoverIt()
    {
        Set(15, 9, Bottom + 5_000, Dug, 0, 0);
        Excavate(Entry(1, Trench(), Cell(15, 9)));

        for (var column = 13; column < 18; column++)
        {
            Set(column, 10, Ground, Soil, 200, 50);
            Set(column, 11, Ground, Soil, 200, 50);
        }

        Publish();
        Step();

        Assert.False(_undug.TryGet(Cell(15, 9).Value, out _));
    }

    [Fact]
    public void Update_OfABatterCellDugAgainByALaterOrderWithoutShape_DoesNotCoverIt()
    {
        Set(15, 9, Bottom + 5_000, Dug, 0, 0);
        var road = new PublishedExcavation(2, [], [Cell(15, 9)]);

        Excavate(Entry(1, Trench(), Cell(15, 9)), road);

        Assert.False(_undug.TryGet(Cell(15, 9).Value, out _));
    }

    [Fact]
    public void Update_OfACellOfTheOrderRaisedAboveTheSides_LeavesItAsItIs()
    {
        Set(15, 9, Ground + 5_000, Soil, 200, 50);

        Excavate(Entry(1, Trench(), Cell(15, 9)));

        Assert.False(_undug.TryGet(Cell(15, 9).Value, out _));
    }

    [Fact]
    public void Update_WhenACellIsFilledBack_StopsCoveringIt()
    {
        Excavate(Entry(1, Trench()));

        Set(15, 10, Ground, Soil, 200, 50);
        Publish();

        Assert.Contains(0, Step());
        Assert.False(_undug.TryGet(Cell(15, 10).Value, out _));
        Assert.True(_undug.TryGet(Cell(15, 11).Value, out _));
    }

    [Fact]
    public void Update_WhenTheOrderLeavesThePublication_StopsCoveringItsCells()
    {
        Excavate(Entry(1, Trench()));

        _field.Take([]);

        Assert.Contains(0, Step());
        Assert.False(_undug.TryGet(Cell(15, 10).Value, out _));
    }

    [Fact]
    public void Update_WithoutChanges_NeitherRemakesNorAllocates()
    {
        Excavate(Entry(1, Trench()));
        Step();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var changed = Step();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Empty(changed);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Update_WhenASideChanges_FillsAgain()
    {
        Excavate(Entry(1, Trench()));

        for (var column = 0; column < MapSide; column++)
        {
            Set(column, 9, Ground + 4_000, Soil, 100, 50);
        }

        Publish();

        Assert.Contains(0, Step());
        Assert.True(Undug(15, 10).HeightUnits > Ground);
        Assert.True(Undug(15, 10).GrassGreen < 200);
    }

    [Fact]
    public void Update_WhenTheGroundChangesFarAway_RemakesNothing()
    {
        Excavate(Entry(1, Trench()));

        Set(60, 60, Ground + 1, Soil, 200, 50);
        Publish();

        Assert.Empty(Step());
    }

    [Fact]
    public void Update_WithMoreChunksThanItsCap_LeavesTheRestForTheNextCalls()
    {
        var capped = new UndugGround(_field, _sources, Layout, Radius, chunksPerUpdate: 1);
        _mirror.ChunkApplied += capped.OnChunkApplied;
        Excavate(Entry(1, Trench()));
        _field.Take([]);
        _field.Update();
        _field.Take([Entry(1, Trench())]);

        // The trench runs through chunks 0 and 1.
        var first = capped.Update(_field.Update());

        Assert.Equal([0], first);
        Assert.False(capped.TryGet(Cell(20, 10).Value, out _));
        Assert.Equal([1], capped.Update([]));
        Assert.True(capped.TryGet(Cell(20, 10).Value, out _));
    }

    [Fact]
    public void Update_WhenTheWholeMapChanges_SpendsItsCapOnlyOnChunksWithSomethingDug()
    {
        var capped = new UndugGround(_field, _sources, Layout, Radius, chunksPerUpdate: 1);
        _mirror.ChunkApplied += capped.OnChunkApplied;
        for (var row = 0; row < MapSide; row++)
        {
            for (var column = 0; column < MapSide; column++)
            {
                Set(column, row, Ground, Soil, 210, 50);
            }
        }

        Publish();
        // The trench runs through chunks 12 and 13, the last to arrive of those around it.
        var shape = new ExcavationShape(
            [new Mm2(20_000, 118_000), new Mm2(44_000, 118_000)], 4_000, new Elevation(Bottom));
        foreach (var cell in StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape))
        {
            Set(cell.Value % MapSide, cell.Value / MapSide, Bottom, Dug, 0, 0);
        }

        Publish();
        _field.Take([Entry(1, shape)]);

        Assert.Equal([12], capped.Update(_field.Update()));
        Assert.Equal([13], capped.Update([]));
    }

    // Along rows 10 and 11, from x 20 m to 44 m.
    private static ExcavationShape Trench() =>
        new([new Mm2(20_000, 22_000), new Mm2(44_000, 22_000)], 4_000, new Elevation(Bottom));

    private static CellIndex Cell(int column, int row) => new((row * MapSide) + column);

    private static PublishedExcavation Entry(long order, ExcavationShape shape, params CellIndex[] batters) =>
        new(
            order,
            [shape],
            [.. StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape).Concat(batters).OrderBy(cell => cell.Value)]);

    private void Excavate(params PublishedExcavation[] entries)
    {
        var shape = entries[0].Shapes[0];
        foreach (var cell in StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape))
        {
            Set(cell.Value % MapSide, cell.Value / MapSide, Bottom, Dug, 0, 0);
        }

        Publish();
        _field.Take([.. entries]);
        Step();
    }

    private IReadOnlyList<int> Step() => _undug.Update(_field.Update());

    private UndugCell Undug(int column, int row)
    {
        Assert.True(_undug.TryGet(Cell(column, row).Value, out var value));
        return value;
    }

    private void Set(int column, int row, int height, byte substrate, byte green, byte dry)
    {
        var (chunk, at) = (Layout.ChunkOf(column, row), Layout.IndexInChunk(column, row));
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
}
