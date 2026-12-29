using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

// Stories suavizado-del-terreno 011 to 013: at a crossing of different bottoms both trenches are drawn whole, and the
// lowest ground of the two rules.
public class DugFieldCrossingTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int CellMm = 2_000;
    private const int ChunkMm = ChunkSide * CellMm;
    private const int SampleMm = 500;
    private const int MarginMm = 6_000;
    private const double BankSlope = 1;
    private const int ToeMm = 300;
    private const int Ground = 100_000;
    private const int Bottom = 90_000;
    private const int Deeper = 80_000;
    private const int FarDeeper = 60_000;
    // A step of the height of the tool under the shallow one: 0.25 m.
    private const int BarelyDeeper = 87_500;
    private const float ToleranceMm = 1f;
    // In the units of the relief: 2 mm.
    private const double HeightTolerance = 20;

    private static readonly LayerId Relief = new(1);
    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, CellMm / 1000f);

    // Along z = 22 m, 8 m wide: its edges are at z = 18 m and 26 m.
    private static readonly ExcavationShape Shallow = Trench(Bottom, 8_000, (10_000, 22_000), (50_000, 22_000));
    // Diagonal, so that the cells of its band stick out of its drawn edges: x - z = 8 m.
    private static readonly ExcavationShape Deep = Trench(Deeper, 4_000, (16_000, 8_000), (44_000, 36_000));
    private static readonly ExcavationShape Narrow = Trench(Bottom, 2_000, (10_000, 21_000), (50_000, 21_000));
    private static readonly ExcavationShape NarrowDeeper = Trench(Deeper, 2_000, (10_000, 21_000), (50_000, 21_000));

    private readonly int[] _ground = [.. Enumerable.Repeat(Ground, MapSide * MapSide)];
    private readonly int[] _published = new int[MapSide * MapSide];
    private readonly List<PublishedExcavation> _entries = [];
    private readonly FakeGrid<int> _grid = new(Relief, Shape.ChunkCount);
    private readonly MirrorLayer<int> _relief = new(Relief, Shape.ChunkCount);
    private readonly PublisherRegistry _registry;
    private readonly ViewMirror _mirror;
    private long _step;

    public DugFieldCrossingTests() => (_registry, _mirror) = (Registry(_grid.Publish), new ViewMirror(_relief));

    // Other directions of the deeper one, so that the cells of its band stick out in other ways.
    public static readonly TheoryData<int, int, int, int, int> DeepAxes = new()
    {
        { 16_000, 8_000, 44_000, 36_000, Deeper },
        { 44_000, 8_000, 16_000, 36_000, Deeper },
        { 26_000, 4_000, 34_300, 40_000, Deeper },
        { 12_000, 12_700, 48_000, 31_000, Deeper },
        { 30_000, 4_000, 30_000, 40_000, Deeper },
        { 30_000, 4_000, 30_000, 40_000, FarDeeper },
        // Very oblique, at 10 degrees: where it leaves the shallow one its bank barely hides it.
        { 10_000, 20_473, 50_000, 27_527, BarelyDeeper },
    };

    [Theory]
    [MemberData(nameof(DeepAxes))]
    public void Update_WithTheDeeperTrenchDugLast_GivesTheLowestGroundOfBoth(
        int fromX, int fromZ, int toX, int toZ, int bottom)
    {
        var deep = Trench(bottom, 4_000, (fromX, fromZ), (toX, toZ));
        Dig(Shallow);
        Dig(deep);

        AssertLowestOf(Field(), Shallow, deep);
    }

    [Theory]
    [MemberData(nameof(DeepAxes))]
    public void Update_WithTheDeeperTrenchDugFirst_GivesTheLowestGroundOfBoth(
        int fromX, int fromZ, int toX, int toZ, int bottom)
    {
        var deep = Trench(bottom, 4_000, (fromX, fromZ), (toX, toZ));
        Dig(deep);
        Dig(Shallow);

        AssertLowestOf(Field(), Shallow, deep);
    }

    [Fact]
    public void Update_WithBothInOneOrder_GivesTheLowestGroundOfBoth()
    {
        Dig(Shallow, Deep);

        AssertLowestOf(Field(), Shallow, Deep);
    }

    // What is drawn between two samples mixes them: where one trench gives way to the other it must not dig a groove.
    [Theory]
    [MemberData(nameof(DeepAxes))]
    public void Update_BetweenTheSamplesOfACrossing_NeverGoesBelowThem(
        int fromX, int fromZ, int toX, int toZ, int bottom)
    {
        Dig(Shallow);
        Dig(Trench(bottom, 4_000, (fromX, fromZ), (toX, toZ)));

        Assert.Empty(Grooves(Field()));
    }

    // While it is dug, and for good if it is cancelled there: at its front the deeper one stops from a sample to the next.
    [Theory]
    [MemberData(nameof(DeepAxes))]
    public void Update_WithTheDeeperOneDugHalfWayAcross_NeverGoesBelowTheSamples(
        int fromX, int fromZ, int toX, int toZ, int bottom)
    {
        Dig(Shallow);
        DigUpToTheCrossing(Trench(bottom, 4_000, (fromX, fromZ), (toX, toZ)));

        Assert.Empty(Grooves(Field()));
    }

    // At the points of a very oblique crossing no cell beside is at the bottom of the shallow one.
    [Theory]
    [InlineData(4_000, 4_000, BarelyDeeper)]
    [InlineData(8_000, 4_000, BarelyDeeper)]
    [InlineData(6_000, 8_000, BarelyDeeper)]
    [InlineData(4_000, 4_000, Deeper)]
    [InlineData(8_000, 4_000, Deeper)]
    public void Update_AtAnyAngle_GivesTheLowestGroundOfBoth(int widthMm, int deepWidthMm, int bottom)
    {
        var shallow = Trench(Bottom, widthMm, (10_000, 22_000), (50_000, 22_000));
        for (var degrees = 10; degrees <= 90; degrees += 10)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var (x, z) = ((int)(18_000 * cos), (int)(18_000 * sin));
            var deep = Trench(bottom, deepWidthMm, (30_000 - x, 22_000 - z), (30_000 + x, 22_000 + z));
            StartAgain();
            Dig(deep);
            Dig(shallow);

            AssertLowestOf(Field(), shallow, deep);
        }
    }

    // Both sides of the border between two chunks.
    [Theory]
    [InlineData(MapSide)]
    [InlineData(ChunkSide - 1)]
    [InlineData(ChunkSide)]
    [InlineData(ChunkSide + 1)]
    public void Update_WhereACrossingSpansTwoChunks_TheyRepeatTheirBorder(int deepColumns)
    {
        Dig(Shallow);
        Dig(cells => cells.Where(cell => cell.Value % MapSide < deepColumns), Deep);
        var field = Field();
        var (west, east) = (field.TileOf(0)!, field.TileOf(1)!);
        var last = west.SamplesPerSide - 1;

        for (var z = 0; z <= last; z++)
        {
            Assert.Equal(west.DistanceMm(last, z), east.DistanceMm(0, z));
            if (west.DistanceMm(last, z) < MarginMm)
            {
                Assert.Equal(west.BottomUnits(last, z), east.BottomUnits(0, z));
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Update_FilledAndDugAgainNarrower_DoesNotBringBackTheWiderOne(bool deeper)
    {
        Dig(Shallow);
        Fill(Shallow);
        Dig(deeper ? NarrowDeeper : Narrow);

        var field = Field();

        Assert.Equal(-1_000, Distance(field, 20_000, 21_000), ToleranceMm);
        Assert.True(Distance(field, 20_000, 25_000) > 0);
    }

    // The first left only its western half; the second runs the whole length, narrower and deeper.
    [Fact]
    public void Update_CancelledHalfWayAndFinishedNarrower_DoesNotWidenWhatItNeverDug()
    {
        Dig(cells => cells.Where(cell => cell.Value % MapSide < 12), Shallow);
        Dig(NarrowDeeper);

        var field = Field();

        Assert.True(Distance(field, 40_000, 25_000) > 0);
        Assert.Equal(-1_000, Distance(field, 40_000, 21_000), ToleranceMm);
    }

    [Fact]
    public void Update_WhereTheShallowOneWasFilledAcrossTheDeeperOne_DoesNotHoldThere()
    {
        Dig(Shallow);
        Fill(Shallow);
        Dig(Deep);

        var field = Field();

        // In a cell of the band of the deeper one, just outside its edge.
        Assert.True(Distance(field, 29_500, 18_500) > 0);
    }

    // An order is published with its shape as soon as it is confirmed, before the first cell is dug.
    [Fact]
    public void Update_WithTheShallowOneOnlyConfirmed_LeavesTheDeeperOneAsItWas()
    {
        Dig(Deep);
        var alone = Field();
        Dig(cells => [], Shallow);

        Assert.Empty(Differences(alone, Field(), fromX: 0));
    }

    [Fact]
    public void Update_WithTheShallowOneCancelledBeforeTheCrossing_LeavesTheDeeperOneAsItWas()
    {
        Dig(Deep);
        var alone = Field();
        Dig(cells => cells.Where(cell => cell.Value % MapSide < 8), Shallow);

        Assert.Empty(Differences(alone, Field(), fromX: 24_000));
    }

    // The cells of the crossing in one chunk follow those beside them in the next, which are dug later.
    [Theory]
    [InlineData(18_000)]
    [InlineData(20_000)]
    public void Update_WhenTheShallowOneArrivesInTheNextChunk_DrawsTheCrossingAsIfFoundDug(int deepFromX)
    {
        Dig(Trench(Deeper, 4_000, (deepFromX, 8_000), (deepFromX + 28_000, 36_000)));
        var before = _ground.ToArray();
        Dig(Shallow);
        var finished = _ground.ToArray();
        for (var cell = 0; cell < _ground.Length; cell++)
        {
            _ground[cell] = cell % MapSide < ChunkSide ? finished[cell] : before[cell];
        }

        var field = Field();
        finished.CopyTo(_ground, 0);
        PublishGround();
        field.Update();

        Assert.Empty(Differences(Field(), field, fromX: 0));
    }

    // Story suavizado-del-terreno 013: with the banks the simulation digs, which leave cells of one trench under its
    // bottom. The angles are those of gravel, silt and clay; widths and depths, those of the review that saw it.
    public static readonly TheoryData<double, int, int> Banks = new()
    {
        { 35, 2_000, Deeper },
        { 30, 2_000, Deeper },
        { 25, 2_000, Deeper },
        { 35, 4_000, FarDeeper },
        { 25, 4_000, FarDeeper },
    };

    [Theory]
    [MemberData(nameof(Banks))]
    public void Update_WithTheShallowOneDugAfterTheBankOfADeeperOne_DrawsBothWhole(
        double angleDeg, int widthMm, int bottom)
    {
        var (shallow, deep) = CrossingAt(widthMm, bottom);
        DigWithBanks(angleDeg, deep);
        DigWithBanks(angleDeg, shallow);

        AssertLowestOf(Field(), shallow, deep);
    }

    [Theory]
    [MemberData(nameof(Banks))]
    public void Update_WithTheBankOfADeeperOneDugAfterTheShallowOne_DrawsBothWhole(
        double angleDeg, int widthMm, int bottom)
    {
        var (shallow, deep) = CrossingAt(widthMm, bottom);
        DigWithBanks(angleDeg, shallow);
        DigWithBanks(angleDeg, deep);

        AssertLowestOf(Field(), shallow, deep);
    }

    [Fact]
    public void Update_WithTheShallowOneOnlyConfirmedAcrossABank_DoesNotDrawIt()
    {
        var (shallow, deep) = CrossingAt(2_000, Deeper);
        DigWithBanks(35, deep);
        var alone = Field();
        Dig(cells => [], shallow);

        Assert.Empty(Differences(alone, Field(), fromX: 0));
    }

    [Fact]
    public void Update_FilledBeforeTheBankOfADeeperOneCutsIt_DoesNotComeBack()
    {
        var (shallow, deep) = CrossingAt(2_000, Deeper);
        DigWithBanks(35, shallow);
        Fill(shallow);
        DigWithBanks(35, deep);

        var field = Field();

        // In a cell of its band that the bank cuts, outside the drawn edge of the deeper one.
        Assert.True(Distance(field, 32_500, 21_000) > 0);
    }

    // A road has no shapes: the ground it lowers under a trench that stops short is not that trench.
    [Fact]
    public void Update_WhereARoadCutsUnderAHalfDugTrench_DoesNotDrawItThere()
    {
        var (shallow, _) = CrossingAt(2_000, Deeper);
        Dig(cells => cells.Where(cell => cell.Value % MapSide < 12), shallow);
        var road = new CellIndex((10 * MapSide) + 13);
        _ground[road.Value] = Deeper;
        _entries.Add(new PublishedExcavation(_entries.Count + 1, [], [road]));

        var field = Field();

        Assert.True(Distance(field, 27_000, 21_000) > 0);
    }

    // The shallow one along z = 21 m and the deeper one across it, along x = 29 m.
    private static (ExcavationShape Shallow, ExcavationShape Deep) CrossingAt(int widthMm, int bottom) =>
        (Trench(Bottom, widthMm, (10_000, 21_000), (50_000, 21_000)),
            Trench(bottom, widthMm, (29_000, 4_000), (29_000, 40_000)));

    private static ExcavationShape Trench(int bottom, int widthMm, params (int X, int Z)[] axis) =>
        new([.. axis.Select(point => new Mm2(point.X, point.Z))], widthMm, new Elevation(bottom));

    private static CellIndex[] CellsOf(in ExcavationShape shape) =>
        StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape);

    // Every sample around the crossing: bank and toe included, the ground is that of the trench that leaves it lowest.
    private static void AssertLowestOf(DugField field, params ExcavationShape[] trenches)
    {
        var wrong = new List<string>();
        for (var z = 14_000; z <= 30_000; z += SampleMm)
        {
            for (var x = 20_000; x <= 40_000; x += SampleMm)
            {
                var near = trenches.Where(trench => EdgeDistance(trench, x, z) < MarginMm).ToList();
                if (near.Count == 0)
                {
                    continue;
                }

                var expected = near.Min(trench => HeightOf(EdgeDistance(trench, x, z), trench.Bottom.Units));
                var actual = HeightAt(field, x, z);
                if (Math.Abs(actual - expected) > HeightTolerance)
                {
                    wrong.Add($"({x}, {z}): {actual} instead of {expected}");
                }
            }
        }

        Assert.Empty(wrong);
    }

    // Where the middle of what is drawn between four samples lies under all of them.
    private static List<string> Grooves(DugField field)
    {
        var grooves = new List<string>();
        for (var z = 14_000; z < 30_000; z += SampleMm)
        {
            for (var x = 20_000; x < 40_000; x += SampleMm)
            {
                (int X, int Z)[] corners = [(x, z), (x + SampleMm, z), (x, z + SampleMm), (x + SampleMm, z + SampleMm)];
                var middle = HeightOf(
                    corners.Average(at => (double)Distance(field, at.X, at.Z)), corners.Average(at => BottomAt(field, at.X, at.Z)));
                var lowest = corners.Min(at => HeightAt(field, at.X, at.Z));
                if (middle < lowest - HeightTolerance)
                {
                    grooves.Add($"({x}, {z}): {middle} under {lowest}");
                }
            }
        }

        return grooves;
    }

    // To the edge of an endless trench along the axis: the crossing is far from the ends of both.
    private static double EdgeDistance(in ExcavationShape trench, int x, int z)
    {
        var (from, to) = (trench.Axis[0], trench.Axis[1]);
        double dirX = to.X - from.X, dirZ = to.Z - from.Z;
        var aside = Math.Abs(((x - from.X) * dirZ) - ((z - from.Z) * dirX)) / Math.Sqrt((dirX * dirX) + (dirZ * dirZ));
        return aside - (trench.WidthMm / 2.0);
    }

    private static double HeightAt(DugField field, int x, int z) => HeightOf(Distance(field, x, z), BottomAt(field, x, z));

    // As the terrain draws it, in the units of the relief.
    private static double HeightOf(double distance, double bottom) =>
        bottom + (Math.Max(0, distance + ToeMm) * BankSlope * Elevation.UnitsPerMetre / 1_000);

    // As the game does: only the cells above the bottom are dug, the deepest shape of the order ruling.
    private void Dig(params ExcavationShape[] shapes) => Dig(cells => cells, shapes);

    private void Dig(Func<IEnumerable<CellIndex>, IEnumerable<CellIndex>> reached, params ExcavationShape[] shapes)
    {
        var dug = new SortedSet<int>();
        foreach (var shape in shapes)
        {
            foreach (var cell in reached(CellsOf(shape)))
            {
                if (_ground[cell.Value] > shape.Bottom.Units)
                {
                    _ground[cell.Value] = shape.Bottom.Units;
                    dug.Add(cell.Value);
                }
            }
        }

        _entries.Add(new PublishedExcavation(
            _entries.Count + 1, [.. shapes], [.. dug.Select(cell => new CellIndex(cell))]));
    }

    // As the simulation does it: the band above the bottom and the banks TargetSurface adds to it.
    private void DigWithBanks(double angleDeg, in ExcavationShape shape)
    {
        var (bottom, ground) = (shape.Bottom, _ground);
        TargetCell[] area =
            [.. CellsOf(shape).Where(cell => ground[cell.Value] > bottom.Units).Select(cell => new TargetCell(cell, bottom))];
        var surface = TargetSurface.Of(TerrainOfTheGround(), [SoilAt(angleDeg)], maxBatterWidthM: 50, area);
        var dug = surface.Cells.Where(planned => planned.Target.Units < ground[planned.Cell.Value]).ToList();
        foreach (var planned in dug)
        {
            ground[planned.Cell.Value] = planned.Target.Units;
        }

        _entries.Add(new PublishedExcavation(_entries.Count + 1, [shape], [.. dug.Select(planned => planned.Cell)]));
    }

    private TerrainGrid TerrainOfTheGround() => new(new InitialTerrain
    {
        Shape = Shape,
        SubstrateIds = ["soil"],
        Surface = _ground.ToArray(),
        ReferenceSurface = _ground.ToArray(),
        TopLayerSubstrate = new byte[_ground.Length],
        BottomSubstrate = new byte[_ground.Length],
        BottomTop = _ground.ToArray(),
        Occupancy = new byte[_ground.Length],
    });

    private static Substrate SoilAt(double angleDeg) => new()
    {
        Type = SubstrateType.Soil,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = angleDeg,
    };

    // The cells before the middle of its axis, which lies in the crossing.
    private void DigUpToTheCrossing(in ExcavationShape shape)
    {
        var (from, to) = (shape.Axis[0], shape.Axis[1]);
        var (middleX, middleZ) = ((from.X + to.X) / 2, (from.Z + to.Z) / 2);
        Dig(
            cells => cells.Where(cell =>
            {
                long x = (cell.Value % MapSide * CellMm) + (CellMm / 2) - middleX;
                long z = (cell.Value / MapSide * CellMm) + (CellMm / 2) - middleZ;
                return (x * (to.X - from.X)) + (z * (to.Z - from.Z)) < 0;
            }),
            shape);
    }

    private void StartAgain()
    {
        _entries.Clear();
        Array.Fill(_ground, Ground);
    }

    private void Fill(in ExcavationShape shape)
    {
        ImmutableArray<CellIndex> cells = [.. CellsOf(shape)];
        foreach (var cell in cells)
        {
            _ground[cell.Value] = Ground;
        }

        _entries.Add(new PublishedExcavation(_entries.Count + 1, [], []) { Filled = cells });
    }

    private DugField Field()
    {
        PublishGround();
        var field = new DugField(new DugFieldSettings(SampleMm, MarginMm, BankSlope, ToeMm), Layout, _relief);
        _mirror.ChunkApplied += field.OnChunkApplied;
        field.Take([.. _entries]);
        field.Update();
        return field;
    }

    // Only the cells that have changed, so that the field hears of their chunks alone.
    private void PublishGround()
    {
        _step++;
        for (var cell = 0; cell < _ground.Length; cell++)
        {
            if (_ground[cell] != _published[cell])
            {
                var (column, row) = (cell % MapSide, cell / MapSide);
                _grid.Edit(_step, Layout.ChunkOf(column, row), Layout.IndexInChunk(column, row), _ground[cell]);
                _published[cell] = _ground[cell];
            }
        }

        _registry.Publish(ContextOf(_step));
        var publication = Take(_registry.View);
        _mirror.Apply(publication);
        _registry.View.Release(publication);
    }

    private static List<string> Differences(DugField expected, DugField actual, int fromX)
    {
        var differences = new List<string>();
        for (var z = 0; z < MapSide * CellMm; z += SampleMm)
        {
            for (var x = fromX; x < MapSide * CellMm; x += SampleMm)
            {
                var (was, now) = (DrawnAt(expected, x, z), DrawnAt(actual, x, z));
                if (was != now)
                {
                    differences.Add($"({x}, {z}): {was} is now {now}");
                }
            }
        }

        return differences;
    }

    // Null where nothing is drawn: there is no tile there, or at the whole margin its bottom is only a filling.
    private static (float Distance, int Bottom)? DrawnAt(DugField field, int x, int z) =>
        field.TileOf(ChunkAt(x, z)) is not null && Distance(field, x, z) is var distance && distance < MarginMm
            ? (distance, BottomAt(field, x, z))
            : null;

    private static float Distance(DugField field, int x, int z)
    {
        var (tile, sampleX, sampleZ) = SampleAt(field, x, z);
        return tile.DistanceMm(sampleX, sampleZ);
    }

    private static int BottomAt(DugField field, int x, int z)
    {
        var (tile, sampleX, sampleZ) = SampleAt(field, x, z);
        return tile.BottomUnits(sampleX, sampleZ);
    }

    private static int ChunkAt(int x, int z) => (z / ChunkMm * (MapSide / ChunkSide)) + (x / ChunkMm);

    private static (DugFieldTile Tile, int X, int Z) SampleAt(DugField field, int x, int z)
    {
        var tile = field.TileOf(ChunkAt(x, z));
        Assert.NotNull(tile);
        return (tile, x % ChunkMm / SampleMm, z % ChunkMm / SampleMm);
    }
}
