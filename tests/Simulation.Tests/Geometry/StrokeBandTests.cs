using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

public sealed class StrokeBandTests
{
    private const int Side = 32;
    private const int Cell = GridResolve.CellSizeMm;
    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 32);

    [Fact]
    public void Polygons_AtABend_CloseTheOuterSideWithATriangle()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000)];

        var polygons = StrokeBand.Polygons(axis, 6000);

        // Two rectangles and the triangle: the vertex of the axis and the two outer corners.
        Assert.Equal(3, polygons.Length);
        Assert.Contains(polygons, polygon => polygon.Length == 3
            && polygon.Contains(new Mm2(20000, 10000))
            && polygon.Contains(new Mm2(20000, 7000))
            && polygon.Contains(new Mm2(23000, 10000)));
    }

    [Fact]
    public void Cells_AtABend_IncludeTheOuterCornerCellThatTheRectanglesLeaveOut()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000)];
        var corner = Shape.IndexOf(new GridCell(10, 4));

        var withoutBevel = PathFootprint.Cells(
            [.. StrokeBand.Rectangles(axis, 6000)], ReadOnlySpan<Mm2[]>.Empty, Side, Side);

        Assert.DoesNotContain(withoutBevel, run => run.Row == 4 && run.FirstX <= 10 && run.LastX >= 10);
        Assert.Contains(corner, StrokeBand.Cells(axis, 6000, Shape));
    }

    [Theory]
    [InlineData(11000, 1)]
    [InlineData(10000, 2)]
    public void Cells_OfAStraightStrokeAsWideAsACell_HaveOneOrTwoRowsAccordingToTheOffsetWithoutGaps(
        int axisZ, int expectedRows)
    {
        Mm2[] axis = [new(10000, axisZ), new(30000, axisZ)];

        var cells = StrokeBand.Cells(axis, Cell, Shape);

        var byRow = cells.Select(index => Shape.CellAt(index)).GroupBy(cell => cell.Z).ToArray();
        Assert.Equal(expectedRows, byRow.Length);
        Assert.All(byRow, row => Assert.Equal(row.Max(cell => cell.X) - row.Min(cell => cell.X) + 1, row.Count()));
    }

    [Theory]
    [InlineData(10000, 2)]
    [InlineData(11000, 2)]
    public void Cells_OfAStraightStrokeTwoCellsWide_HaveTwoRowsWhateverTheOffset(int axisZ, int expectedRows)
    {
        Mm2[] axis = [new(10000, axisZ), new(30000, axisZ)];

        var cells = StrokeBand.Cells(axis, 2 * Cell, Shape);

        Assert.Equal(expectedRows, cells.Select(index => Shape.CellAt(index).Z).Distinct().Count());
    }

    [Fact]
    public void Cells_AreInAscendingOrderWithoutRepeats()
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000), new(20000, 20000), new(10000, 20000)];

        var cells = StrokeBand.Cells(axis, 6000, Shape);

        Assert.Equal(cells.Distinct().OrderBy(index => index.Value), cells);
    }

    [Fact]
    public void Cells_OutsideTheMap_AreCutOff()
    {
        Mm2[] axis = [new(-20000, 10000), new(10000, 10000)];

        var cells = StrokeBand.Cells(axis, 4000, Shape);

        Assert.NotEmpty(cells);
        Assert.All(cells, index => Assert.InRange(Shape.CellAt(index).X, 0, Side - 1));
    }

    [Fact]
    public void Cells_OfADegenerateAxis_AreNone()
    {
        Assert.Empty(StrokeBand.Cells(ReadOnlyMemory<Mm2>.Empty, 4000, Shape));
        Assert.Empty(StrokeBand.Cells(new Mm2[] { new(10000, 10000) }, 4000, Shape));
        Assert.Empty(StrokeBand.Cells(new Mm2[] { new(10000, 10000), new(10000, 10000) }, 4000, Shape));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2000)]
    public void AWidthThatIsNotPositive_Throws(int widthMm)
    {
        Mm2[] axis = [new(10000, 10000), new(20000, 10000)];

        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeBand.Polygons(axis, widthMm));
        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeBand.Cells(axis, widthMm, Shape));
        Assert.Throws<ArgumentOutOfRangeException>(() => StrokeBand.Outline(axis, widthMm));
    }

    [Fact]
    public void Outline_OfADiagonalStroke_IsOneRingOfFourCornersAHalfWidthFromTheAxis()
    {
        Mm2[] axis = [new(0, 0), new(20000, 14000)];

        var ring = Assert.Single(StrokeBand.Outline(axis, 2000));

        Assert.Equal(4, ring.Length);
        Assert.True(DoubleArea(ring) > 0);
        var length = Math.Sqrt((20000d * 20000) + (14000d * 14000));
        Assert.All(ring, corner => Assert.InRange(
            Math.Abs((20000d * corner.Z) - (14000d * corner.X)) / length, 999, 1001));
    }

    [Fact]
    public void Outline_AtABend_HasTwoOuterCornersAndOneInnerVertex()
    {
        Mm2[] axis = [new(0, 0), new(20000, 0), new(20000, 20000)];

        var ring = Assert.Single(StrokeBand.Outline(axis, 2000));

        Mm2[] expected =
        [
            new(0, -1000), new(20000, -1000), new(21000, 0), new(21000, 20000),
            new(19000, 20000), new(19000, 1000), new(0, 1000),
        ];
        Assert.Equal(expected, ring);

        // Two rectangles of 40 m2, less the square they share, plus the triangle of the bend.
        Assert.Equal(2 * 79_500_000L, DoubleArea(ring));
        Assert.All(
            StrokeBand.Polygons(axis, 2000).SelectMany(polygon => polygon),
            vertex => Assert.NotEqual(PointLocation.Outside, Predicates.Locate(vertex, ring)));
    }

    [Fact]
    public void Outline_SkipsChordsOfNoLengthAndAddsNoVertexWhereTheAxisGoesStraightOn()
    {
        Mm2[] axis = [new(0, 0), new(5000, 0), new(5000, 0), new(10000, 0)];

        var ring = Assert.Single(StrokeBand.Outline(axis, 2000));

        Assert.Equal([new(0, -1000), new(10000, -1000), new(10000, 1000), new(0, 1000)], ring);
        Assert.Empty(StrokeBand.Outline(new Mm2[] { new(5000, 0), new(5000, 0) }, 2000));
        Assert.Empty(StrokeBand.Outline(ReadOnlyMemory<Mm2>.Empty, 2000));
    }

    public static TheoryData<string, int[]> StrokesWithoutASingleRing => new()
    {
        { "a chord shorter than its bends ask for", [0, 0, 20000, 0, 20000, 500, 40000, 500] },
        { "a turn of nearly half a circle", [0, 0, 20000, 0, 0, 1000] },
        { "a turn back on itself", [0, 0, 20000, 0, 5000, 0] },
        { "a loop", [0, 0, 20000, 0, 20000, 20000, 10000, 20000, 10000, -10000] },
        { "a narrow U", [0, 0, 20000, 0, 20000, 1000, 0, 1000] },
    };

    [Theory]
    [MemberData(nameof(StrokesWithoutASingleRing))]
    public void Outline_WhenOneRingWouldNotBeSimple_GivesSeveralSimpleOnes(string what, int[] xz)
    {
        var rings = StrokeBand.Outline(AxisOf(xz), 2000);

        Assert.True(rings.Length > 1, what);
        Assert.All(rings, ring => AssertSimple(ring, what));
    }

    [Fact]
    public void Outline_OfAnyStroke_CoversWhatThePolygonsCoverWithSimpleRings()
    {
        var random = new Random(98);
        for (var trial = 0; trial < 300; trial++)
        {
            var width = random.Next(1, 4) * 1000;
            var axis = Enumerable.Range(0, random.Next(2, 6))
                .Select(_ => new Mm2(random.Next(0, 20000), random.Next(0, 20000)))
                .ToArray();
            var label = $"trial {trial}, width {width}: {string.Join(" → ", axis)}";

            var rings = StrokeBand.Outline(axis, width);
            var polygons = StrokeBand.Polygons(axis, width);

            Assert.All(rings, ring => AssertSimple(ring, label));
            for (var x = -3000; x <= 23000; x += 487)
            {
                for (var z = -3000; z <= 23000; z += 487)
                {
                    var point = new Mm2(x, z);
                    if (!IsNearAnEdge(point, rings) && !IsNearAnEdge(point, polygons))
                    {
                        Assert.True(IsCovered(point, polygons) == IsCovered(point, rings), $"{point}, {label}");
                    }
                }
            }
        }
    }

    private static Mm2[] AxisOf(int[] xz) =>
        [.. Enumerable.Range(0, xz.Length / 2).Select(i => new Mm2(xz[2 * i], xz[(2 * i) + 1]))];

    private static long DoubleArea(Mm2[] ring) => Enumerable.Range(0, ring.Length).Sum(i =>
    {
        var (from, to) = (ring[i], ring[(i + 1) % ring.Length]);
        return ((long)from.X * to.Z) - ((long)to.X * from.Z);
    });

    private static bool IsCovered(Mm2 point, Mm2[][] polygons) =>
        polygons.Any(polygon => Predicates.Locate(point, polygon) != PointLocation.Outside);

    // Within the rounding of the outline, in millimetres, of an edge: either answer is right there.
    private static bool IsNearAnEdge(Mm2 point, Mm2[][] polygons) => polygons.Any(polygon =>
        Enumerable.Range(0, polygon.Length).Any(i =>
        {
            var (from, to) = (polygon[i], polygon[(i + 1) % polygon.Length]);
            double x = to.X - from.X, z = to.Z - from.Z;
            var squared = (x * x) + (z * z);
            var along = squared == 0
                ? 0
                : Math.Clamp((((point.X - from.X) * x) + ((point.Z - from.Z) * z)) / squared, 0, 1);
            return Math.Sqrt(Math.Pow(point.X - from.X - (along * x), 2) + Math.Pow(point.Z - from.Z - (along * z), 2)) < 3;
        }));

    // Anticlockwise, no repeated vertex and no two edges that are not next to each other meet.
    private static void AssertSimple(Mm2[] ring, string label)
    {
        Assert.True(DoubleArea(ring) > 0, $"Flat or turned ring, {label}");
        Assert.True(ring.Distinct().Count() == ring.Length, $"Repeated vertex, {label}");
        for (var i = 0; i < ring.Length; i++)
        {
            for (var j = i + 2; j < ring.Length - (i == 0 ? 1 : 0); j++)
            {
                var (a, b, c, d) = (ring[i], ring[i + 1], ring[j], ring[(j + 1) % ring.Length]);
                var crosses = Predicates.Orientation(a, b, c) * Predicates.Orientation(a, b, d) < 0
                    && Predicates.Orientation(c, d, a) * Predicates.Orientation(c, d, b) < 0;
                var touches = IsOn(c, a, b) || IsOn(d, a, b) || IsOn(a, c, d) || IsOn(b, c, d);
                Assert.False(crosses || touches, $"Edges {i} and {j} meet, {label}");
            }
        }
    }

    private static bool IsOn(Mm2 point, Mm2 from, Mm2 to) =>
        Predicates.Orientation(from, to, point) == 0
        && point.X >= Math.Min(from.X, to.X) && point.X <= Math.Max(from.X, to.X)
        && point.Z >= Math.Min(from.Z, to.Z) && point.Z <= Math.Max(from.Z, to.Z);
}
