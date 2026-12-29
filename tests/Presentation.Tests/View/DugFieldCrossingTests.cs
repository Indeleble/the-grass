using System;
using System.Collections.Generic;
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

// Story suavizado-del-terreno 011: at a crossing of different bottoms both trenches are drawn whole.
public class DugFieldCrossingTests
{
    private const int ChunkSide = 16;
    private const int MapSide = 2 * ChunkSide;
    private const int CellMm = 2_000;
    private const int SampleMm = 500;
    private const int MarginMm = 6_000;
    private const int Ground = 100_000;
    private const int Bottom = 90_000;
    private const int Deeper = 80_000;
    private const float ToleranceMm = 1f;

    private static readonly GridShape Shape = new(MapSide, MapSide, ChunkSide);
    private static readonly TerrainHeightLayout Layout = new(MapSide, MapSide, ChunkSide, CellMm / 1000f);

    // Along z = 22 m, 8 m wide: its edges are at z = 18 m and 26 m.
    private static readonly ExcavationShape Shallow = Trench(Bottom, 8_000, (10_000, 22_000), (50_000, 22_000));
    // Diagonal, so that the cells of its band stick out of its drawn edges: x - z = 8 m.
    private static readonly ExcavationShape Deep = Trench(Deeper, 4_000, (16_000, 8_000), (44_000, 36_000));
    private static readonly ExcavationShape Narrow = Trench(Bottom, 2_000, (10_000, 21_000), (50_000, 21_000));
    private static readonly ExcavationShape NarrowDeeper = Trench(Deeper, 2_000, (10_000, 21_000), (50_000, 21_000));

    private readonly int[] _ground = [.. Enumerable.Repeat(Ground, MapSide * MapSide)];
    private readonly List<PublishedExcavation> _entries = [];

    [Fact]
    public void Update_WithTheDeeperTrenchDugLast_KeepsTheShallowOneWholeAcross()
    {
        Dig(Shallow);
        Dig(Deep);

        AssertBothWhole(Field());
    }

    [Fact]
    public void Update_WithTheDeeperTrenchDugFirst_KeepsTheShallowOneWholeAcross()
    {
        Dig(Deep);
        Dig(Shallow);

        AssertBothWhole(Field());
    }

    [Fact]
    public void Update_WithBothInOneOrder_KeepsTheShallowOneWholeAcross()
    {
        Dig(Shallow, Deep);

        AssertBothWhole(Field());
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

    private static ExcavationShape Trench(int bottom, int widthMm, params (int X, int Z)[] axis) =>
        new([.. axis.Select(point => new Mm2(point.X, point.Z))], widthMm, new Elevation(bottom));

    private static CellIndex[] CellsOf(in ExcavationShape shape) =>
        StrokeBand.Cells(shape.Axis.AsMemory(), shape.WidthMm, Shape);

    // Every sample well inside the shallow trench around the crossing: the deeper one rules inside its edges, and
    // outside them the shallow one is as if it were alone.
    private static void AssertBothWhole(DugField field)
    {
        var wrong = new List<string>();
        for (var z = 18_500; z <= 25_500; z += SampleMm)
        {
            for (var x = 20_000; x <= 40_000; x += SampleMm)
            {
                var deep = (Math.Abs(x - z - 8_000) / Math.Sqrt(2)) - 2_000;
                var shallow = Math.Abs(z - 22_000) - 4_000;
                var (distance, bottom) = (Distance(field, x, z), BottomAt(field, x, z));
                var isRight = deep <= 0
                    ? bottom == Deeper && distance <= 0
                    : bottom == Bottom && Math.Abs(distance - shallow) <= ToleranceMm;
                if (!isRight)
                {
                    wrong.Add($"({x}, {z}): distance {distance}, bottom {bottom}");
                }
            }
        }

        Assert.Empty(wrong);
    }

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
        var id = new LayerId(1);
        var grid = new FakeGrid<int>(id, Shape.ChunkCount);
        var registry = Registry(grid.Publish);
        var relief = new MirrorLayer<int>(id, Shape.ChunkCount);
        var mirror = new ViewMirror(relief);
        for (var cell = 0; cell < _ground.Length; cell++)
        {
            var (column, row) = (cell % MapSide, cell / MapSide);
            grid.Edit(1, Layout.ChunkOf(column, row), Layout.IndexInChunk(column, row), _ground[cell]);
        }

        registry.Publish(ContextOf(1));
        var publication = Take(registry.View);
        mirror.Apply(publication);
        registry.View.Release(publication);

        var field = new DugField(new DugFieldSettings(SampleMm, MarginMm), Layout, relief);
        field.Take([.. _entries]);
        field.Update();
        return field;
    }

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

    private static (DugFieldTile Tile, int X, int Z) SampleAt(DugField field, int x, int z)
    {
        const int ChunkMm = ChunkSide * CellMm;
        var tile = field.TileOf((z / ChunkMm * 2) + (x / ChunkMm));
        Assert.NotNull(tile);
        return (tile, x % ChunkMm / SampleMm, z % ChunkMm / SampleMm);
    }
}
