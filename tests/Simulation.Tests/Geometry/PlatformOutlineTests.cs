using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 079b-6 (CA-H079b6-6): the edges of the paths are cut once, where they meet, however
// close to each other they run. Cutting the pieces again drifts from them a millimetre at a time, for hundreds of rounds.
public class PlatformOutlineTests
{
    // Half the diagonal of a cell of the grid, and a hair for the doubles of the test.
    private const double RoundingMm = 0.7072;

    // Thirteen edges that took 318 rounds of cuts.
    private static readonly Mm2[][] AlmostTheSameBand =
    [
        [new(0, 0), new(-145, -736), new(-3_934, 12), new(-3_644, 1_483), new(145, 736)],
        [new(0, 0), new(-145, -736), new(-2_163, -338), new(-1_873, 1_134), new(145, 736)],
        [new(0, 0), new(-143, -737), new(-3_162, -151), new(-2_876, 1_323), new(143, 737)],
    ];

    [Fact]
    public void Around_BandsThatAlmostCoincide_TurnsOnlyWhereTheirEdgesMeet() => AssertOutlines(AlmostTheSameBand);

    [Fact]
    public void Around_AnyBandsThatAlmostCoincide_TurnsOnlyWhereTheirEdgesMeet()
    {
        var random = new Random(79_006);
        for (var round = 0; round < 400; round++)
        {
            var (heading, halfWidth) = (random.NextDouble() * 2 * Math.PI, random.Next(750, 2_001));
            AssertOutlines([.. Enumerable.Range(0, random.Next(2, 5)).Select(_ => Band(
                new(random.Next(-1, 2), random.Next(-1, 2)),
                heading + ((random.NextDouble() - 0.5) * 0.003),
                random.Next(1_500, 6_000),
                halfWidth))]);
        }
    }

    // Two squares that cross at right angles make a cross, and the hole that four bands leave belongs to the platform.
    [Fact]
    public void Around_CrossedBands_GivesTheirCommonBorder()
    {
        var outline = PlatformOutline.Around([Box(-30, -10, 30, 10), Box(-10, -30, 10, 30)]);

        Assert.Equal(12, outline.Count);
        Assert.Equal(
            [.. Box(-30, -10, 30, 10).Concat(Box(-10, -30, 10, 30)).Concat(Box(-10, -10, 10, 10)).Order(ByPlace)],
            outline.Order(ByPlace));
        Assert.Equal(
            Box(0, 0, 50, 50).Order(ByPlace),
            PlatformOutline.Around([Box(0, 0, 50, 10), Box(0, 40, 50, 50), Box(0, 0, 10, 50), Box(40, 0, 50, 50)])
                .Where(point => point.X is 0 or 50 && point.Z is 0 or 50).Order(ByPlace));
    }

    private static readonly Comparer<Mm2> ByPlace =
        Comparer<Mm2>.Create((one, two) => (one.X, one.Z).CompareTo((two.X, two.Z)));

    private static void AssertOutlines(Mm2[][] paths)
    {
        var label = string.Join(" | ", paths.Select(path => string.Join(" ", path.Select(point => $"({point.X},{point.Z})"))));
        var outline = PlatformOutline.Around(paths);
        var edges = paths.SelectMany(path => path.Select((from, i) => (From: from, To: path[(i + 1) % path.Length]))).ToArray();
        var corners = paths.SelectMany(path => path).ToHashSet();

        Assert.True(outline.Count >= 3, $"nothing left of {label}");
        foreach (var vertex in outline.Where(vertex => !corners.Contains(vertex)))
        {
            Assert.True(
                edges.Any(edge => edges.Any(other => MeetAt(edge, other, vertex))),
                $"({vertex.X},{vertex.Z}), one of {outline.Count} vertices, is no meeting of two edges of {label}");
        }

        foreach (var corner in corners)
        {
            Assert.True(
                Predicates.Locate(corner, outline.ToArray()) != PointLocation.Outside
                    || outline.Select((from, i) => DistanceTo(corner, from, outline[(i + 1) % outline.Count])).Min() <= 2 * RoundingMm,
                $"({corner.X},{corner.Z}) is outside the outline of {label}");
        }
    }

    // Whether the point is where both edges cross, rounded to the grid.
    private static bool MeetAt((Mm2 From, Mm2 To) edge, (Mm2 From, Mm2 To) other, Mm2 point)
    {
        double from = Predicates.Cross(other.From, other.To, edge.From);
        double to = Predicates.Cross(other.From, other.To, edge.To);
        if (from * to >= 0)
        {
            return false;
        }

        var part = from / (from - to);
        var x = edge.From.X + (part * ((double)edge.To.X - edge.From.X));
        var z = edge.From.Z + (part * ((double)edge.To.Z - edge.From.Z));

        return Math.Sqrt(Math.Pow(x - point.X, 2) + Math.Pow(z - point.Z, 2)) <= RoundingMm;
    }

    private static double DistanceTo(Mm2 point, Mm2 from, Mm2 to)
    {
        double squared = Predicates.Dot(from, to, to);
        var part = Math.Clamp(Predicates.Dot(from, to, point) / squared, 0, 1);

        return Math.Sqrt(
            Math.Pow(from.X + (part * ((double)to.X - from.X)) - point.X, 2)
            + Math.Pow(from.Z + (part * ((double)to.Z - from.Z)) - point.Z, 2));
    }

    // Anticlockwise from its node: the right edge outwards and the left one back.
    private static Mm2[] Band(Mm2 node, double heading, int lengthMm, int halfWidthMm)
    {
        var (x, z) = (Math.Cos(heading), -Math.Sin(heading));
        Mm2 At(double along, double left) => new(
            node.X + (int)Math.Round((along * x) + (left * z)), node.Z + (int)Math.Round((along * z) - (left * x)));

        return [node, At(0, -halfWidthMm), At(lengthMm, -halfWidthMm), At(lengthMm, halfWidthMm), At(0, halfWidthMm)];
    }

    private static Mm2[] Box(int west, int north, int east, int south) =>
        [new(west, north), new(west, south), new(east, south), new(east, north)];
}
