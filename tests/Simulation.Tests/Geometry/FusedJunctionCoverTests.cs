using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TheGrass.Simulation.Geometry;
using Xunit;
using static TheGrass.Simulation.Tests.Geometry.JunctionCatalog;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 079b-6 (CA-H079b6-9): the platform of two fused nodes covers the whole road between them,
// whatever the angles, the widths and the distance. It looks at the ground covered, not at the vertices.
public class FusedJunctionCoverTests
{
    private const int Narrow = 1_500;
    private const int Wide = 4_000;

    // Read from data/ only once: the sweep builds thousands of junctions.
    private static readonly JunctionLimits Limits = CompoundJunctionTests.Limits();

    // What rounding to the grid may leave out along an edge.
    private const int MarginMm = 5;

    // The plans of the fifth review, and the ones at four metres.
    [Theory]
    [InlineData(3_000, 90, 130)]
    [InlineData(3_000, 120, 134)]
    [InlineData(3_000, 120, 136)]
    [InlineData(4_000, 90, 130)]
    [InlineData(4_000, 90, 135)]
    [InlineData(4_000, 45, 150)]
    public void Merge_RoadsOpeningOnOneSide_CoverTheRoadBetweenTheirNodes(int apartMm, int east, int west)
    {
        var pieces = Built(new(apartMm, east, west, Narrow, Narrow, Narrow)).Pieces;

        Assert.NotNull(pieces);
        Assert.Equal(0, LeftOut(pieces, apartMm, Narrow));
    }

    // Every pair of angles, on the same side of the road and on opposite ones. What is drawn covers the road, and two
    // roads that open and have room for their widths are drawn.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(2_000)]
    [InlineData(3_000)]
    [InlineData(4_000)]
    [InlineData(6_000)]
    public void Merge_AnyTwoTees_CoverTheRoadBetweenTheirNodes(int apartMm)
    {
        const int Threads = 8;
        var all = AnyTees(apartMm).ToArray();
        var results = new (bool IsDrawn, string? Failure)[all.Length];

        // Nothing is shared, so the threads change nothing but the time.
        Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = Threads }, i => results[i] = Look(all[i]));

        var drawn = results.Count(result => result.IsDrawn);
        var failed = results.Select(result => result.Failure).OfType<string>().ToArray();
        Assert.True(failed.Length == 0, $"{failed.Length}, {drawn} drawn: {string.Join(" | ", failed.Take(6))}");
        Assert.True(drawn > 1_000, $"only {drawn} drawn");
    }

    // Moving the pointer a degree does not make the platform jump.
    [Theory]
    [InlineData(3_000, 90)]
    [InlineData(3_000, 120)]
    [InlineData(4_000, 90)]
    public void Merge_TurningOneRoadDegreeByDegree_NeverJumps(int apartMm, int east)
    {
        const double MostSquareMetres = 0.2;
        double? before = null;
        for (var west = east; west <= 150; west++)
        {
            var pieces = Built(new(apartMm, east, west, Narrow, Narrow, Narrow)).Pieces;
            Assert.NotNull(pieces);
            var area = GroundNearTheRoad(pieces, apartMm);
            Assert.True(Math.Abs(area - (before ?? area)) < MostSquareMetres, $"at {west}°: from {before} to {area} m²");
            before = area;
        }
    }

    private readonly record struct Tees(int ApartMm, int East, int West, int MainMm, int EastMm, int WestMm);

    private static (bool IsDrawn, string? Failure) Look(Tees tees)
    {
        var junction = Built(tees);
        if (junction.Pieces is not { } pieces)
        {
            return (false, HaveRoom(tees) ? $"{tees}: not drawn" : null);
        }

        var failure = Record.Exception(() => JunctionShapeTests.AssertPartition(pieces));
        var points = LeftOut(pieces, tees.ApartMm, tees.MainMm);

        return (true, failure is not null ? $"{tees}: {failure.Message}" : points > 0 ? $"{tees}: {points} points left out" : null);
    }

    private static IEnumerable<Tees> AnyTees(int apartMm)
    {
        int[] widths = [Narrow, Wide];
        foreach (var main in widths)
        {
            foreach (var eastMm in widths)
            {
                foreach (var westMm in widths)
                {
                    for (var east = 30; east <= 150; east += 8)
                    {
                        for (var west = 30; west <= 150; west += 8)
                        {
                            yield return new(apartMm, east, west, main, eastMm, westMm);
                            yield return new(apartMm, -east, west, main, eastMm, westMm);
                        }
                    }
                }
            }
        }
    }

    // On the same side, opening, and far enough apart for both widths.
    private static bool HaveRoom(Tees tees)
    {
        double Sine(int degrees) => Math.Sin(degrees * Math.PI / 180);

        return tees.East > 0 && tees.West >= tees.East
            && tees.ApartMm * Math.Min(Sine(tees.East), Sine(tees.West)) > (tees.EastMm + tees.WestMm) / 2.0;
    }

    // Two T on a road that runs eastwards, the second one that far from the first.
    private static CompoundJunction Built(Tees tees)
    {
        var second = new Mm2(Node.X + tees.ApartMm, Node.Z);
        Mm2 End(Mm2 node, int bearing)
        {
            var end = At(bearing);

            return new(end.X + node.X - Node.X, end.Z);
        }

        return Assert.Single(CompoundJunction.Merge(
            [
                new(10, Node,
                [
                    new(1, End(Node, 180), tees.MainMm),
                    new(2, second, tees.MainMm),
                    new(100, End(Node, tees.West), tees.WestMm),
                ]),
                new(11, second,
                [
                    new(2, Node, tees.MainMm),
                    new(3, End(second, 0), tees.MainMm),
                    new(101, End(second, tees.East), tees.EastMm),
                ]),
            ],
            Shape,
            Limits));
    }

    // Points of the road between the nodes that no piece covers, from one node to the other and edge to edge.
    private static int LeftOut(JunctionPieces pieces, int apartMm, int widthMm)
    {
        const int Along = 24;
        const int Across = 8;
        var half = (widthMm / 2) - MarginMm;
        var count = 0;
        for (var i = 0; i <= Along; i++)
        {
            for (var j = -Across; j <= Across; j++)
            {
                var point = new Mm2(Node.X + (apartMm * i / Along), Node.Z + (half * j / Across));
                count += JunctionOverlap.Contains(pieces.Vertices, pieces.Outline, point) ? 0 : 1;
            }
        }

        return count;
    }

    // Square metres covered between the nodes, up to a metre and a half to the side of the roads.
    private static double GroundNearTheRoad(JunctionPieces pieces, int apartMm)
    {
        const int StepMm = 50;
        var count = 0;
        for (var x = 0; x <= apartMm; x += StepMm)
        {
            for (var z = 0; z <= Narrow; z += StepMm)
            {
                count += JunctionOverlap.Contains(pieces.Vertices, pieces.Outline, new(Node.X + x, Node.Z - z)) ? 1 : 0;
            }
        }

        return count * (StepMm / 1_000.0) * (StepMm / 1_000.0);
    }
}
