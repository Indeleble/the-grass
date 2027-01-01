using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

public class SimplePiecesTests
{
    private const int GridStepMm = 500;
    private const long NearMm = 2;

    // Far more than any of these traces takes: only a cut that never ends gets there.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private static readonly Mm2[] Square = [At(0, 0), At(10, 0), At(10, 10), At(0, 10)];

    private static readonly Mm2[] Ell = [At(0, 0), At(20, 0), At(20, 10), At(10, 10), At(10, 20), At(0, 20)];

    private static readonly Mm2[] BowTie = [At(0, 0), At(20, 0), At(0, 20), At(20, 20)];

    // A five-pointed star drawn in one go: each vertex two fifths of a turn after the one before.
    private static readonly Mm2[] Star =
        [At(0, -20), new(11756, 16180), new(-19021, -6180), new(19021, -6180), new(-11756, 16180)];

    private static readonly Mm2[] Holed =
        [At(0, 0), At(30, 0), At(15, 40), At(10, 5), At(20, 5), At(20, 15)];

    // A square with another one inside, reached by a side walked there and back.
    private static readonly Mm2[] Keyhole =
    [
        At(0, 0), At(30, 0), At(30, 30), At(0, 30), At(0, 0),
        At(10, 10), At(20, 10), At(20, 20), At(10, 20), At(10, 10),
    ];

    public static TheoryData<string> Shapes => ["square", "ell", "bowtie", "star", "holed", "keyhole"];

    [Theory]
    [InlineData("square", false)]
    [InlineData("square", true)]
    [InlineData("ell", false)]
    [InlineData("ell", true)]
    public void A_simple_area_is_one_ring_with_the_same_vertices_turned_as_the_drawing(string name, bool reversed)
    {
        var shape = Named(name);
        Mm2[] drawn = reversed ? [.. shape.Reverse()] : shape;

        var piece = Assert.Single(SimplePieces.Of(drawn));

        Assert.Equal(Sorted(shape), Sorted(piece));
        Assert.True(DoubleArea(piece) > 0);
        AssertSamePlacing(shape, piece);
    }

    [Fact]
    public void A_bow_tie_is_two_triangles_that_share_only_the_crossing()
    {
        var pieces = SimplePieces.Of(BowTie);

        Assert.Equal(2, pieces.Length);
        Assert.All(pieces, piece => Assert.Equal(3, piece.Length));
        Assert.Equal(At(10, 10), Assert.Single(pieces[0].Intersect(pieces[1])));
        Assert.Equal(400_000_000L, pieces.Sum(DoubleArea));
    }

    [Fact]
    public void A_star_is_its_five_points_without_the_middle()
    {
        var pieces = SimplePieces.Of(Star);

        Assert.Equal(5, pieces.Length);
        Assert.All(pieces, piece => Assert.Equal(3, piece.Length));
        Assert.All(pieces, piece => Assert.NotEqual(PointLocation.Inside, Predicates.Locate(default, piece)));
    }

    [Fact]
    public void A_hole_is_left_out_and_the_cuts_are_shared_by_two_pieces()
    {
        var pieces = SimplePieces.Of(Holed);

        Assert.DoesNotContain(pieces, piece => Predicates.Locate(At(16, 8), piece) != PointLocation.Outside);
        Assert.Single(pieces, piece => Predicates.Locate(At(16, 3), piece) != PointLocation.Outside);
        Assert.Equal(new(10_400, 7_800), Assert.Single(pieces.SelectMany(piece => piece).Distinct().Except(Holed)));
        Assert.Equal(777_000_000L, pieces.Sum(DoubleArea));
        AssertSidesOffTheTraceAreShared(Holed, pieces);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Each_point_is_in_one_piece_if_the_area_holds_it_and_in_none_if_not(string name) =>
        AssertCovers(Named(name), SimplePieces.Of(Named(name)), GridStepMm);

    [Theory]
    [MemberData(nameof(Shapes))]
    public void The_pieces_are_simple_turned_alike_and_cut_only_where_the_trace_is_or_shared(string name)
    {
        var pieces = SimplePieces.Of(Named(name));

        Assert.NotEmpty(pieces);
        AssertWellFormed(pieces);
        AssertSidesOffTheTraceAreShared(Named(name), pieces);
    }

    [Fact]
    public void Random_tangled_traces_are_covered_by_well_formed_pieces()
    {
        var random = new Random(8_954);
        for (var round = 0; round < 300; round++)
        {
            // A coarse lattice on every other round, to force vertices on sides and sides over each other.
            var (cells, stepMm) = round % 2 == 0 ? (20_001, 1) : (5, 5000);
            var shape = Enumerable.Range(0, random.Next(3, 11))
                .Select(_ => new Mm2(random.Next(cells) * stepMm, random.Next(cells) * stepMm))
                .ToArray();

            var pieces = SimplePieces.Of(shape);

            AssertWellFormed(pieces);
            AssertCovers(shape, pieces, 977);
        }
    }

    // A few millimetres across, the rounding of a crossing is as large as the shape and bends sides into others.
    [Fact]
    public void Traces_of_a_few_millimetres_still_give_well_formed_pieces()
    {
        var random = new Random(8_955);
        for (var round = 0; round < 2_000; round++)
        {
            var shape = Enumerable.Range(0, random.Next(3, 13))
                .Select(_ => new Mm2(random.Next(8), random.Next(8)))
                .ToArray();

            AssertWellFormed(SimplePieces.Of(shape));
        }
    }

    // As long as the map and crossing itself hundreds of times.
    [Fact]
    public void Long_tangled_traces_are_covered_by_well_formed_pieces()
    {
        var random = new Random(8_956);
        for (var round = 0; round < 3; round++)
        {
            var shape = Enumerable.Range(0, 30)
                .Select(_ => new Mm2(random.Next(4_000_001), random.Next(4_000_001)))
                .ToArray();

            var pieces = SimplePieces.Of(shape);

            AssertWellFormed(pieces);
            AssertCovers(shape, pieces, 97_777);
        }
    }

    // Four clicks, two at each end of a line of 20 m: its sides lie over each other two by two once rounded.
    [Fact]
    public async Task A_line_there_and_back_thinner_than_a_millimetre_gives_nothing_in_time() =>
        Assert.Empty(await PiecesInTime(Points("6 6 20000 8 7 7 20015 8")));

    // Sides nearly level with each other: a crossing rounded to the millimetre bends them into a new one further on.
    [Fact]
    public async Task A_long_and_narrow_zigzag_is_cut_in_time()
    {
        var shape = Points(
            "857 544 20972 938 9 229 20141 64 16 892 20140 328 935 590 20086 529 "
            + "552 267 20199 407 8 556 20286 360 265 555 20394 894 413 542 20541 546");

        var pieces = await PiecesInTime(shape);

        Assert.NotEmpty(pieces);
        AssertWellFormed(pieces);
        AssertCovers(shape, pieces, GridStepMm, NarrowStepMm(shape));
    }

    [Theory]
    [InlineData(12)]
    [InlineData(100)]
    [InlineData(1_000)]
    public async Task Random_zigzags_along_a_narrow_strip_are_covered_by_well_formed_pieces(int widthMm)
    {
        var random = new Random(8_957);
        for (var round = 0; round < 100; round++)
        {
            var shape = Enumerable.Range(0, random.Next(4, 17))
                .Select(i => new Mm2(((i % 2) * 20_000) + random.Next(1_000), random.Next(widthMm)))
                .ToArray();

            var pieces = await PiecesInTime(shape);

            AssertWellFormed(pieces);
            AssertCovers(shape, pieces, 977, NarrowStepMm(shape));
        }
    }

    [Fact]
    public void A_crossing_half_way_between_two_millimetres_is_the_same_drawn_either_way()
    {
        Mm2[] shape = [new(0, 0), new(5, 5), new(5, 0), new(0, 5)];

        var drawn = SimplePieces.Of(shape);
        var reversed = SimplePieces.Of([.. shape.Reverse()]);

        Assert.Equal(new(3, 3), Assert.Single(drawn.SelectMany(piece => piece).Distinct().Except(shape)));
        Assert.Equal(new(3, 3), Assert.Single(reversed.SelectMany(piece => piece).Distinct().Except(shape)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0 0")]
    [InlineData("0 0 5 5")]
    [InlineData("0 0 5 0 10 0")]
    [InlineData("0 0 0 0 0 0")]
    [InlineData("0 0 10 0 4 0")]
    [InlineData("0 0 5 5 0 0 5 5")]
    public void A_degenerate_trace_gives_nothing(string metres)
    {
        Mm2[] shape = [.. Points(metres).Select(point => At(point.X, point.Z))];

        Assert.Empty(SimplePieces.Of(shape));
        Assert.Equal(0, SimplePieces.AreaSquareMm(shape));
    }

    [Fact]
    public void Repeated_vertices_and_a_spur_do_not_add_to_the_area()
    {
        Mm2[] shape = [At(0, 0), At(0, 0), At(10, 0), At(15, 0), At(10, 0), At(10, 10), At(0, 10), At(0, 10)];

        var piece = Assert.Single(SimplePieces.Of(shape));

        Assert.Equal(Sorted(Square), Sorted(piece));
    }

    [Theory]
    [InlineData("square", 100_000_000L)]
    [InlineData("bowtie", 200_000_000L)]
    [InlineData("keyhole", 800_000_000L)]
    public void The_area_is_that_of_the_even_odd_rule(string name, long expected) =>
        Assert.Equal(expected, SimplePieces.AreaSquareMm(Named(name)));

    [Fact]
    public void The_area_of_the_holed_trace_leaves_the_hole_out() =>
        Assert.Equal(388_500_000L, SimplePieces.AreaSquareMm(Holed));

    [Theory]
    [MemberData(nameof(Shapes))]
    public void The_same_trace_gives_the_same_pieces_in_the_same_order(string name)
    {
        var first = SimplePieces.Of(Named(name));

        var second = SimplePieces.Of(Named(name));

        Assert.NotEmpty(first);
        Assert.Equal(first.Length, second.Length);
        Assert.All(first.Zip(second), pair => Assert.Equal(pair.First, pair.Second));
    }

    private static Mm2 At(int xMetres, int zMetres) => new(xMetres * 1000, zMetres * 1000);

    private static Mm2[] Points(string numbers) =>
    [
        .. numbers.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(text => int.Parse(text, CultureInfo.InvariantCulture))
            .Chunk(2)
            .Select(pair => new Mm2(pair[0], pair[1])),
    ];

    // On a thread of its own, so that a cut that never ends fails the test instead of hanging the run.
    private static async Task<Mm2[][]> PiecesInTime(Mm2[] shape)
    {
        var cutting = Task.Factory.StartNew(
            () => SimplePieces.Of(shape), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var first = await Task.WhenAny(cutting, Task.Delay(Limit));
        Assert.True(first == cutting, $"Still cutting after {Limit}: {string.Join(' ', shape)}");

        return await cutting;
    }

    // A dozen rows of points across the strip, however narrow.
    private static int NarrowStepMm(Mm2[] shape) => Math.Max(1, (shape.Max(p => p.Z) - shape.Min(p => p.Z)) / 12);

    private static Mm2[] Named(string name) => name switch
    {
        "square" => Square,
        "ell" => Ell,
        "bowtie" => BowTie,
        "star" => Star,
        "holed" => Holed,
        _ => Keyhole,
    };

    private static Mm2[] Sorted(IEnumerable<Mm2> points) => [.. points.OrderBy(p => p.Z).ThenBy(p => p.X)];

    private static IEnumerable<(Mm2 From, Mm2 To)> Sides(Mm2[] ring) =>
        ring.Select((from, i) => (from, ring[(i + 1) % ring.Length]));

    private static long DoubleArea(Mm2[] ring) =>
        Sides(ring).Sum(side => Predicates.Cross(default, side.From, side.To));

    // The ring goes round the same neighbours as the shape, whatever vertex it starts on and whichever way.
    private static void AssertSamePlacing(Mm2[] shape, Mm2[] ring)
    {
        static string[] Neighbours(Mm2[] points) =>
            [.. Sides(points).Select(side => string.Join('|', Sorted([side.From, side.To]))).Order()];

        Assert.Equal(Neighbours(shape), Neighbours(ring));
    }

    private static void AssertCovers(Mm2[] shape, Mm2[][] pieces, int stepMm) =>
        AssertCovers(shape, pieces, stepMm, stepMm);

    private static void AssertCovers(Mm2[] shape, Mm2[][] pieces, int stepMm, int stepSouthMm)
    {
        var (west, east) = (shape.Min(p => p.X), shape.Max(p => p.X));
        var (north, south) = (shape.Min(p => p.Z), shape.Max(p => p.Z));
        for (var x = west - stepMm; x <= east + stepMm; x += stepMm)
        {
            for (var z = north - stepSouthMm; z <= south + stepSouthMm; z += stepSouthMm)
            {
                var point = new Mm2(x, z);
                if (IsNear(point, shape) || pieces.Any(piece => IsNear(point, piece)))
                {
                    continue;
                }

                var expected = Predicates.Locate(point, shape) == PointLocation.Inside ? 1 : 0;
                var holding = pieces.Count(piece => Predicates.Locate(point, piece) == PointLocation.Inside);
                Assert.True(expected == holding, $"{point}: {holding} pieces of {string.Join(' ', shape)}");
            }
        }
    }

    private static bool IsNear(Mm2 point, Mm2[] ring) => Sides(ring).Any(side => Distance(point, side) <= NearMm);

    private static double Distance(Mm2 point, (Mm2 From, Mm2 To) side)
    {
        double x = side.To.X - side.From.X, z = side.To.Z - side.From.Z;
        double px = point.X - side.From.X, pz = point.Z - side.From.Z;
        var square = (x * x) + (z * z);
        var along = square == 0 ? 0 : Math.Clamp(((px * x) + (pz * z)) / square, 0, 1);

        return Math.Sqrt(Math.Pow(px - (along * x), 2) + Math.Pow(pz - (along * z), 2));
    }

    // Simple rings turned alike, whose sides only meet at their ends and are not walked twice the same way.
    private static void AssertWellFormed(Mm2[][] pieces)
    {
        Assert.All(pieces, piece =>
        {
            Assert.Equal(piece.Length, piece.Distinct().Count());
            Assert.True(DoubleArea(piece) > 0);
        });
        var sides = pieces.SelectMany(Sides).ToArray();
        Assert.Equal(sides.Length, sides.Distinct().Count());
        foreach (var (from, to) in sides)
        {
            foreach (var other in sides)
            {
                var crossing = Predicates.Orientation(from, to, other.From) * Predicates.Orientation(from, to, other.To) < 0
                    && Predicates.Orientation(other.From, other.To, from) * Predicates.Orientation(other.From, other.To, to) < 0;
                Assert.False(crossing, $"{from}-{to} crosses {other.From}-{other.To}");
                var inTheMiddle = other.From != from && other.From != to
                    && Predicates.Orientation(from, to, other.From) == 0 && Predicates.Dot(other.From, from, to) < 0;
                Assert.False(inTheMiddle, $"{other.From} is in the middle of {from}-{to}");
            }
        }
    }

    // A side is along the trace, or another piece has it the other way round.
    private static void AssertSidesOffTheTraceAreShared(Mm2[] shape, Mm2[][] pieces)
    {
        var sides = pieces.SelectMany(Sides).ToHashSet();
        foreach (var (from, to) in sides)
        {
            var middle = new Mm2((from.X + to.X) / 2, (from.Z + to.Z) / 2);
            var onTrace = IsNear(from, shape) && IsNear(middle, shape) && IsNear(to, shape);
            Assert.True(onTrace || sides.Contains((to, from)), $"{from}-{to} is a cut with one piece");
        }
    }
}
