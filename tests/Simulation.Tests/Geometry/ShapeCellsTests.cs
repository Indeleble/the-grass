using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CE-43 (domain part) and CA-GEO007-1 to 4: the cells of a shape, E1 (ADR-0016 D5). East is +X and south is
// +Z; the centre of the cell (x, z) is at (2000x + 1000, 2000z + 1000) mm.
public class ShapeCellsTests
{
    private const int Seed = 7007;
    private const int Side = 20;

    [Fact]
    public void Triangle_WithAVertexInsideACell_GivesTheCellsWhoseCentreIsInside()
    {
        Mm2[] triangle = [new(5000, 700), new(9500, 6500), new(500, 6500)];

        CellRowRun[] expected = [new(0, 2, 2), new(1, 2, 2), new(2, 1, 3)];
        Assert.Equal(expected, Resolve(triangle));
    }

    [Theory]
    // Smaller than a cell and away from its centre.
    [InlineData(100, 100, 900, 100, 100, 900)]
    // No area at all, along a line of centres.
    [InlineData(1000, 1000, 5000, 5000, 9000, 9000)]
    [InlineData(1000, 1000, 9000, 1000, 5000, 1000)]
    public void ShapeWithoutAnyCentreInside_GivesAnEmptyList(int ax, int az, int bx, int bz, int cx, int cz)
    {
        Assert.Empty(Resolve([new(ax, az), new(bx, bz), new(cx, cz)]));
    }

    [Fact]
    public void CentreOnAWestOrNorthEdge_IsIn_AndOnAnEastOrSouthEdge_IsOut()
    {
        // Every edge runs through centres: cells 1 to 3 in each direction have one on or inside the square.
        var square = Rectangle(3000, 3000, 7000, 7000);

        CellRowRun[] expected = [new(1, 1, 2), new(2, 1, 2)];
        Assert.Equal(expected, Resolve(square));
    }

    [Fact]
    public void CentreOnAVertex_FollowsTheSameRule()
    {
        // A diamond with its four corners on centres: only the west one has the shape to its east and south.
        Mm2[] diamond = [new(3000, 1000), new(5000, 3000), new(3000, 5000), new(1000, 3000)];

        CellRowRun[] expected = [new(1, 0, 1)];
        Assert.Equal(expected, Resolve(diamond));
    }

    [Theory]
    [InlineData(1000, 1001, 0, 0)]
    [InlineData(999, 1000, -1, -1)]
    [InlineData(1001, 3000, -1, -1)]
    [InlineData(1001, 3001, 1, 1)]
    public void ThinShape_TakesACentreOnItsWestSideButNotOnItsEastSide(int from, int to, int first, int last)
    {
        CellRowRun[] expected = first < 0 ? [] : [new(0, first, last)];

        Assert.Equal(expected, Resolve(Rectangle(from, 500, to, 1500)));
    }

    [Fact]
    public void RandomShapesSharingEdges_NeverShareACellNorLeaveOneOut()
    {
        var random = new Random(Seed);
        for (var round = 0; round < 50; round++)
        {
            var taken = new List<(int X, int Z)>();
            foreach (var triangle in Tessellation(random))
            {
                taken.AddRange(CellsOf(Resolve(triangle)));
            }

            // The outline is the square from the first centre to the last one, so the far row and column are out.
            var all = from z in Enumerable.Range(0, Side - 1)
                      from x in Enumerable.Range(0, Side - 1)
                      select (X: x, Z: z);
            Assert.Equal(all, taken.OrderBy(cell => cell.Z).ThenBy(cell => cell.X));
        }
    }

    [Fact]
    public void RandomPolygons_TakeEveryCentreStrictlyInsideAndNoneStrictlyOutside()
    {
        var random = new Random(Seed);
        for (var round = 0; round < 200; round++)
        {
            var polygon = RandomPolygon(random);

            var cells = CellsOf(Resolve(polygon)).ToHashSet();

            for (var z = 0; z < Side; z++)
            {
                for (var x = 0; x < Side; x++)
                {
                    var location = Predicates.Locate(Centre(x, z), polygon);
                    if (location != PointLocation.OnBoundary)
                    {
                        Assert.Equal(location == PointLocation.Inside, cells.Contains((x, z)));
                    }
                }
            }
        }
    }

    [Fact]
    public void Runs_OfARowThatEntersTheShapeTwice_AreInOrder()
    {
        // A U open to the north.
        Mm2[] shape =
        [
            new(0, 0), new(4000, 0), new(4000, 4000), new(8000, 4000),
            new(8000, 0), new(12000, 0), new(12000, 6000), new(0, 6000),
        ];

        CellRowRun[] expected = [new(0, 0, 1), new(0, 4, 5), new(1, 0, 1), new(1, 4, 5), new(2, 0, 5)];
        Assert.Equal(expected, Resolve(shape));
    }

    [Fact]
    public void Runs_SeparatedByAGapWithoutCentres_AreOne()
    {
        // The notch of this U lies between the centres at 3000 and 5000.
        Mm2[] shape =
        [
            new(0, 0), new(3500, 0), new(3500, 1500), new(4500, 1500),
            new(4500, 0), new(8000, 0), new(8000, 2000), new(0, 2000),
        ];

        CellRowRun[] expected = [new(0, 0, 3)];
        Assert.Equal(expected, Resolve(shape));
    }

    [Fact]
    public void Runs_OfRandomPolygons_AreSortedByRowAndColumnAndNeitherOverlapNorTouch()
    {
        var random = new Random(Seed);
        for (var round = 0; round < 200; round++)
        {
            var runs = Resolve(RandomPolygon(random));

            Assert.All(runs, run => Assert.True(run.FirstX <= run.LastX));
            foreach (var (previous, next) in runs.Zip(runs.Skip(1)))
            {
                Assert.True(
                    next.Row > previous.Row || (next.Row == previous.Row && next.FirstX > previous.LastX + 1),
                    $"{previous} before {next}");
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void FewerThanThreeVertices_Throw(int vertices)
    {
        var polygon = Rectangle(0, 0, 8000, 8000)[..vertices];

        Assert.Throws<ArgumentException>(() => Resolve(polygon));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, -1)]
    public void NegativeMapSize_Throws(int cellsX, int cellsZ)
    {
        var square = Rectangle(0, 0, 8000, 8000);

        Assert.Throws<ArgumentOutOfRangeException>(() => GridResolve.ShapeCells(square, cellsX, cellsZ));
    }

    [Fact]
    public void WhatFallsOutsideTheMap_IsCutOff()
    {
        var square = Rectangle(-50_000, -50_000, 50_000, 50_000);

        CellRowRun[] expected = [new(0, 0, 2), new(1, 0, 2)];
        Assert.Equal(expected, GridResolve.ShapeCells(square, cellsX: 3, cellsZ: 2));
    }

    [Theory]
    [InlineData(-9000, 0)]
    [InlineData(90_000, 0)]
    [InlineData(0, -9000)]
    [InlineData(0, 90_000)]
    public void ShapeWhollyOutsideTheMap_GivesAnEmptyList(int west, int north)
    {
        Assert.Empty(Resolve(Rectangle(west, north, west + 8000, north + 8000)));
    }

    [Fact]
    public void VerticesAsFarAsTheyCanBe_AreStillResolvedExactly()
    {
        // The diagonal of the whole integer range, x = z: the shape is south-west of it.
        Mm2[] half =
        [
            new(int.MinValue, int.MinValue),
            new(int.MaxValue, int.MaxValue),
            new(int.MinValue, int.MaxValue),
        ];

        // A centre on the diagonal is on an east edge, so it is out.
        CellRowRun[] expected = [new(1, 0, 0), new(2, 0, 1)];
        Assert.Equal(expected, GridResolve.ShapeCells(half, cellsX: 3, cellsZ: 3));
    }

    [Fact]
    public void SamePolygon_FromAnyStartAndEitherWayRound_GivesTheSameCells()
    {
        var random = new Random(Seed);
        for (var round = 0; round < 50; round++)
        {
            var polygon = RandomPolygon(random);
            var expected = Resolve(polygon);

            for (var start = 0; start < polygon.Length; start++)
            {
                Mm2[] rotated = [.. polygon[start..], .. polygon[..start]];
                Assert.Equal(expected, Resolve(rotated));
                Assert.Equal(expected, Resolve([.. Enumerable.Reverse(rotated)]));
            }
        }
    }

    [Fact]
    public void LargestMap_UnderAHugeShape_GivesOneRunPerRow()
    {
        var everything = Rectangle(int.MinValue, int.MinValue, int.MaxValue, int.MaxValue);

        var runs = GridResolve.ShapeCells(everything, cellsX: 4000, cellsZ: 4000);

        Assert.Equal(Enumerable.Range(0, 4000).Select(row => new CellRowRun(row, 0, 3999)), runs);
    }

    private static CellRowRun[] Resolve(Mm2[] polygon) => GridResolve.ShapeCells(polygon, Side, Side);

    private static Mm2[] Rectangle(int west, int north, int east, int south) =>
        [new(west, north), new(east, north), new(east, south), new(west, south)];

    private static Mm2 Centre(int x, int z) => new((2000 * x) + 1000, (2000 * z) + 1000);

    private static IEnumerable<(int X, int Z)> CellsOf(IEnumerable<CellRowRun> runs) =>
        from run in runs
        from x in Enumerable.Range(run.FirstX, run.LastX - run.FirstX + 1)
        select (x, run.Row);

    // Vertices on a 500 mm lattice, so that edges and vertices often fall on centres; some are off the map.
    private static Mm2[] RandomPolygon(Random random) =>
        [.. Enumerable.Range(0, random.Next(3, 8))
            .Select(_ => new Mm2(500 * random.Next(-8, 88), 500 * random.Next(-8, 88)))];

    // Triangles that fill the square between the first and the last centre, sharing every inner edge. The inner
    // nodes are shaken, by less than would fold a triangle over, and stay on a 500 mm lattice.
    private static IEnumerable<Mm2[]> Tessellation(Random random)
    {
        const int Blocks = 5;
        var last = Centre(Side - 1, Side - 1).X;
        var nodes = new Mm2[Blocks + 1, Blocks + 1];
        for (var i = 0; i <= Blocks; i++)
        {
            for (var j = 0; j <= Blocks; j++)
            {
                nodes[i, j] = new(Node(random, i, Blocks, last), Node(random, j, Blocks, last));
            }
        }

        for (var i = 0; i < Blocks; i++)
        {
            for (var j = 0; j < Blocks; j++)
            {
                var (a, b, c, d) = (nodes[i, j], nodes[i + 1, j], nodes[i + 1, j + 1], nodes[i, j + 1]);
                var split = random.Next(2) == 0;
                yield return split ? [a, b, c] : [a, b, d];
                yield return split ? [a, c, d] : [b, c, d];
            }
        }
    }

    // The outline runs from the centre at 1000 to the centre at the far end.
    private static int Node(Random random, int index, int blocks, int farCentre)
    {
        const int First = 1000;
        var even = First + (index * (farCentre - First) / blocks);

        return index == 0 || index == blocks ? even : (500 * (even / 500)) + (500 * random.Next(-2, 3));
    }
}
