using System;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// The field of what has been dug, by tiles (terraforming, "the shape of what is dug").
public class DugFieldTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 4 * ChunkSide;
    private const int CellMm = 2_000;
    private const int SampleMm = 500;
    private const int MarginMm = 6_000;
    private const int Ground = 100_000;
    private const int Bottom = 90_000;
    private const int Deeper = 80_000;
    private const float ToleranceMm = 1f;

    private static readonly LayerId Relief = new(1);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, CellMm / 1000f);

    private readonly FakeGrid<int> _grid = new(Relief, Shape.ChunkCount);
    private readonly MirrorLayer<int> _relief = new(Relief, Shape.ChunkCount);
    private readonly PublisherRegistry _registry;
    private readonly ViewMirror _mirror;
    private readonly DugField _field;
    private long _step;

    public DugFieldTests()
    {
        _registry = Registry(_grid.Publish);
        _mirror = new ViewMirror(_relief);
        _field = new DugField(new DugFieldSettings(SampleMm, MarginMm, BankSlopeRatio: 1, ToeInsetMm: 300), Layout, _relief);
        _mirror.ChunkApplied += _field.OnChunkApplied;
        for (var row = 0; row < MapSide; row++)
        {
            for (var column = 0; column < MapSide; column++)
            {
                SetHeight(column, row, Ground);
            }
        }

        Publish();
    }

    [Fact]
    public void Update_OfAStraightTrench_GivesTheSignedDistanceToTheDrawnEdgeAndItsBottom()
    {
        var shape = Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000));
        Excavate(Entry(1, shape));

        Assert.Equal(-2_000, DistanceAt(30_000, 22_000), ToleranceMm);
        Assert.Equal(0, DistanceAt(30_000, 20_000), ToleranceMm);
        Assert.Equal(2_000, DistanceAt(30_000, 26_000), ToleranceMm);
        Assert.Equal(MarginMm, DistanceAt(30_000, 31_000), ToleranceMm);
        Assert.Equal(Bottom, BottomAt(30_000, 22_000));
        // Where nothing reaches, the bottom must not pull the interpolation down.
        Assert.Equal(Bottom, BottomAt(30_000, 31_000));
    }

    // Straight ahead of its end the band is further from the point than half its width.
    [Theory]
    [InlineData(10_000)]
    [InlineData(16_000)]
    public void Update_AheadOfTheEndOfAWideTrench_KeepsTheDistanceToItsEdge(int widthMm)
    {
        Excavate(Entry(1, Trench(Bottom, widthMm, (10_000, 30_000), (50_000, 30_000))));

        for (var ahead = 500; ahead < MarginMm; ahead += SampleMm)
        {
            Assert.Equal(ahead, DistanceAt(50_000 + ahead, 30_000), ToleranceMm);
        }
    }

    [Fact]
    public void Update_AtTheEndOfTheAxis_CutsTheShapeFlat()
    {
        Excavate(Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000))));

        Assert.Equal(0, DistanceAt(10_000, 22_000), ToleranceMm);
        Assert.Equal(1_500, DistanceAt(8_500, 22_000), ToleranceMm);
        Assert.Equal(-500, DistanceAt(10_500, 22_000), ToleranceMm);
    }

    [Fact]
    public void Update_OfAStraightTrenchInTwoPieces_HasNoBankAcrossTheJoint()
    {
        Excavate(Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (20_000, 22_000), (30_000, 22_000))));

        Assert.Equal(-2_000, DistanceAt(20_000, 22_000), ToleranceMm);
    }

    [Fact]
    public void Update_OfAnArc_FollowsTheArcAndNotItsChord()
    {
        // Half a circle of 10 m of radius about (30, 40), bulging north.
        var shape = Trench(Bottom, 4_000, (20_000, 40_000), (40_000, 40_000)) with
        {
            Pieces = [new Primitive(10_000)],
        };
        Excavate(Entry(1, shape));

        Assert.Equal(-2_000, DistanceAt(30_000, 30_000), 20f);
        Assert.True(DistanceAt(30_000, 40_000) > 0);
    }

    [Fact]
    public void Update_TwoNeighbouringTiles_RepeatTheSamplesOfTheirBorder()
    {
        Excavate(Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000))));

        var (west, east) = (_field.TileOf(0)!, _field.TileOf(1)!);
        var last = west.SamplesPerSide - 1;

        Assert.Equal(65, west.SamplesPerSide);
        for (var z = 0; z <= last; z++)
        {
            Assert.Equal(west.DistanceMm(last, z), east.DistanceMm(0, z));
        }
    }

    [Fact]
    public void Update_TwoNeighbouringTilesOfDifferentBottoms_DifferOnlyWhereNothingIsDrawn()
    {
        Excavate(
            Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (28_000, 22_000))),
            Entry(2, Trench(Ground - 2_000, 4_000, (50_000, 4_000), (60_000, 4_000))));

        var (west, east) = (_field.TileOf(0)!, _field.TileOf(1)!);
        var last = west.SamplesPerSide - 1;
        var differing = Enumerable.Range(0, west.SamplesPerSide)
            .Where(z => west.BottomUnits(last, z) != east.BottomUnits(0, z))
            .ToList();

        Assert.NotEmpty(differing);
        Assert.All(differing, z => Assert.Equal(MarginMm, west.DistanceMm(last, z)));
        Assert.All(differing, z => Assert.Equal(MarginMm, east.DistanceMm(0, z)));
    }

    [Fact]
    public void Update_WhereTwoShapesAtDifferentBottomsCover_TheLowestRules()
    {
        var across = Trench(Bottom, 8_000, (10_000, 22_000), (50_000, 22_000));
        var deep = Trench(Deeper, 4_000, (30_000, 10_000), (30_000, 40_000));
        // The deep one was dug: its cells are deeper, and those of the shallow one keep their level.
        Excavate(Entry(1, across), Entry(2, deep));

        Assert.Equal(Deeper, BottomAt(30_000, 22_000));
        Assert.Equal(-2_000, DistanceAt(30_000, 22_000), ToleranceMm);
        Assert.Equal(Bottom, BottomAt(20_000, 22_000));
    }

    [Fact]
    public void Update_WhereTheGroundIsNoLongerAtTheBottom_TheShapeDoesNotHold()
    {
        var shape = Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000));
        Excavate(Entry(1, shape));

        // Columns 20 to 24 (x from 40 to 50 m) are filled back.
        for (var column = 20; column < 25; column++)
        {
            SetHeight(column, 10, Ground);
            SetHeight(column, 11, Ground);
        }

        Publish();
        _field.Update();

        Assert.Equal(MarginMm, DistanceAt(45_000, 22_000), ToleranceMm);
        Assert.Equal(-2_000, DistanceAt(30_000, 22_000), ToleranceMm);
    }

    [Fact]
    public void Update_ANarrowerShapeDugAgainOverAWiderOne_RulesInItsCells()
    {
        var wide = Trench(Bottom, 12_000, (10_000, 22_000), (50_000, 22_000));
        var narrow = Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000));
        // Filled and dug again narrow: its cells are in the later entry.
        Excavate(Entry(1, wide), Entry(2, narrow));

        Assert.Equal(-2_000, DistanceAt(30_000, 22_000), ToleranceMm);
        // Outside the cells of the narrow one the wide one holds.
        Assert.Equal(-1_000, DistanceAt(30_000, 27_000), ToleranceMm);
    }

    [Fact]
    public void Update_AtACrossingFoundAlreadyDug_BothShapesHold()
    {
        var across = Trench(Bottom, 8_000, (10_000, 22_000), (50_000, 22_000));
        var down = Trench(Bottom, 4_000, (30_000, 10_000), (30_000, 40_000));
        // The crossing cells were at the bottom already, so they are not in those of the second.
        var first = Entry(1, across);
        var second = Entry(2, down) with { Cells = [.. CellsOf(down).Except(first.Cells)] };
        Excavate(first, second);

        Assert.Equal(-4_000, DistanceAt(30_000, 22_000), ToleranceMm);
    }

    [Fact]
    public void Update_AFinishedOrderStays_AndACancelledOneLeavingThePublicationGoesAway()
    {
        var kept = Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (20_000, 22_000)));
        var cancelled = Entry(2, Trench(Bottom, 4_000, (100_000, 100_000), (110_000, 100_000)));
        Excavate(kept, cancelled);
        var before = _field.TileOf(0);

        _field.Take([kept]);
        var changed = _field.Update();

        Assert.Null(_field.TileOf(15));
        Assert.Contains(15, changed);
        Assert.Same(before, _field.TileOf(0));
        Assert.DoesNotContain(0, changed);
    }

    [Fact]
    public void Update_WhenTheGroundArrivesAfterTheShapes_DrawsThemThen()
    {
        var shape = Trench(Bottom, 4_000, (10_000, 22_000), (20_000, 22_000));
        _field.Take([Entry(1, shape)]);
        _field.Update();
        Assert.Null(_field.TileOf(0));

        Dig(shape);
        Publish();

        Assert.Equal([0], _field.Update());
        Assert.NotNull(_field.TileOf(0));
    }

    [Fact]
    public void Update_WithoutChanges_NeitherRemakesNorAllocates()
    {
        ImmutableArray<PublishedExcavation> published =
            [Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000)))];
        Dig(published[0].Shapes[0]);
        Publish();
        _field.Take(published);
        _field.Update();
        _field.Take(published);
        _field.Update();

        var before = GC.GetAllocatedBytesForCurrentThread();
        _field.Take(published);
        var changed = _field.Update();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Empty(changed);
        Assert.Equal(0, allocated);
    }

    // Each cut that ends brings a new list: what it costs must not grow with all that has ever been dug.
    [Fact]
    public void Take_WithManyOrdersDug_AllocatesFarLessThanTheirCells()
    {
        const int BytesPerCellMax = 20;
        var orders = Enumerable.Range(0, 14)
            .Select(i => Entry(i + 1, Trench(Bottom, 8_000, (10_000, 8_000 + (i * 8_000)), (110_000, 8_000 + (i * 8_000)))))
            .ToArray();
        Excavate(orders);
        _field.Take([.. orders]);
        ImmutableArray<PublishedExcavation> published = [.. orders];

        var before = GC.GetAllocatedBytesForCurrentThread();
        _field.Take(published);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, BytesPerCellMax * orders.Sum(order => (long)order.Cells.Length));
    }

    [Fact]
    public void Update_WhenTheGroundChangesWithoutAffectingAShape_RemakesNothing()
    {
        Excavate(Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (20_000, 22_000))));

        SetHeight(2, 2, Ground + 1);
        SetHeight(60, 60, Ground + 1);
        Publish();

        Assert.Empty(_field.Update());
    }

    [Fact]
    public void Update_AfterANewShape_RemakesOnlyTheTilesItReaches()
    {
        var first = Entry(1, Trench(Bottom, 4_000, (10_000, 22_000), (20_000, 22_000)));
        Excavate(first);
        var before = _field.TileOf(0);

        var second = Entry(2, Trench(Bottom, 4_000, (106_000, 110_000), (116_000, 110_000)));
        Dig(second.Shapes[0]);
        Publish();
        _field.Take([first, second]);

        Assert.Equal([15], _field.Update());
        Assert.Same(before, _field.TileOf(0));
    }

    [Fact]
    public void Take_WithAShapeFarAway_DoesNotBringBackAShapeDugOver()
    {
        var wide = Entry(1, Trench(Bottom, 12_000, (10_000, 22_000), (50_000, 22_000)));
        var narrow = Entry(2, Trench(Bottom, 4_000, (10_000, 22_000), (50_000, 22_000)));
        Excavate(wide, narrow);
        var far = Entry(3, Trench(Bottom, 4_000, (106_000, 110_000), (116_000, 110_000)));
        Dig(far.Shapes[0]);
        Publish();
        _field.Update();

        // The ground does not change between these two calls: only what is taken says what holds.
        _field.Take([wide, narrow, far]);
        var changed = _field.Update();

        Assert.Equal(-2_000, DistanceAt(30_000, 22_000), ToleranceMm);
        Assert.Equal([15], changed);
    }

    [Theory]
    [InlineData(10_000)]
    [InlineData(70_000)]
    public void Update_AtARightAngleBend_CutsTheOuterCornerAsTheBandDoes(int lastZ)
    {
        // East along z = 40 m, then north or south from (30, 40): the outer corner is on the other side.
        var north = lastZ < 40_000;
        Excavate(Entry(1, Trench(Bottom, 8_000, (10_000, 40_000), (30_000, 40_000), (30_000, lastZ))));
        int Outer(int z) => north ? z : 80_000 - z;

        Assert.Equal(0, DistanceAt(32_000, Outer(42_000)), ToleranceMm);
        Assert.Equal(1_414, DistanceAt(33_000, Outer(43_000)), ToleranceMm);
        Assert.Equal(0, DistanceAt(30_000, Outer(44_000)), ToleranceMm);
        Assert.Equal(0, DistanceAt(34_000, Outer(40_000)), ToleranceMm);
    }

    private static ExcavationShape Trench(int bottom, int widthMm, params (int X, int Z)[] axis) =>
        new([.. axis.Select(point => new Mm2(point.X, point.Z))], widthMm, new Elevation(bottom));

    private static CellIndex[] CellsOf(in ExcavationShape shape) =>
        StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape);

    private static PublishedExcavation Entry(long order, ExcavationShape shape) =>
        new(order, [shape], shape.Pieces.IsDefaultOrEmpty ? [.. CellsOf(shape)] : []);

    // Puts the ground of the band of each shape at its bottom, the lowest ruling, and hands the list to the field.
    private void Excavate(params PublishedExcavation[] entries)
    {
        foreach (var shape in entries.SelectMany(entry => entry.Shapes).OrderByDescending(shape => shape.Bottom.Units))
        {
            Dig(shape);
        }

        Publish();
        _field.Take([.. entries]);
        _field.Update();
    }

    private void Dig(in ExcavationShape shape)
    {
        var axis = shape.Axis.ToArray();
        if (!shape.Pieces.IsDefaultOrEmpty)
        {
            var vertices = new Mm2[ArcSampling.ChordCount(axis[0], axis[1], shape.Pieces[0].SagittaMm) + 1];
            ArcSampling.WriteVertices(axis[0], axis[1], shape.Pieces[0].SagittaMm, vertices);
            axis = vertices;
        }

        foreach (var cell in StrokeBand.Cells(axis, shape.WidthMm, Shape))
        {
            SetHeight(cell.Value % MapSide, cell.Value / MapSide, shape.Bottom.Units);
        }
    }

    private float DistanceAt(int x, int z)
    {
        var (tile, sampleX, sampleZ) = SampleAt(x, z);
        return tile.DistanceMm(sampleX, sampleZ);
    }

    private int BottomAt(int x, int z)
    {
        var (tile, sampleX, sampleZ) = SampleAt(x, z);
        return tile.BottomUnits(sampleX, sampleZ);
    }

    private (DugFieldTile Tile, int X, int Z) SampleAt(int x, int z)
    {
        const int ChunkMm = ChunkSide * CellMm;
        var tile = _field.TileOf(((z / ChunkMm) * (MapSide / ChunkSide)) + (x / ChunkMm));
        Assert.NotNull(tile);
        return (tile, x % ChunkMm / SampleMm, z % ChunkMm / SampleMm);
    }

    private void SetHeight(int column, int row, int units) =>
        _grid.Edit(_step + 1, Layout.ChunkOf(column, row), Layout.IndexInChunk(column, row), units);

    private void Publish()
    {
        _registry.Publish(ContextOf(++_step));
        var publication = Take(_registry.View);
        _mirror.Apply(publication);
        _registry.View.Release(publication);
    }
}
