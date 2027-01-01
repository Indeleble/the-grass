using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The field of the axes of the ditches, for widths down to 0.2 m (obras-hidraulicas 043).</summary>
public sealed class DitchAxisFieldTests
{
    private const int ChunkSideMm = 32_000;
    private const int Chunks = 4;
    private const int SampleMm = 250;
    private const int MarginMm = 1_000;
    private const int ToeMaxMm = 150;
    private const double ToeFraction = 0.3;
    private const int Bed = 100_000;

    // What the prototype measured as the worst between the drawn edge and the asked one.
    private const double StraightToleranceMm = 2;
    private const double ArcToleranceMm = 13;

    // The limit of the story 042: no hole and no spur further than this from the true edge.
    private const double JunctionToleranceMm = 30;

    private readonly DitchAxisField _field = Field();

    [Fact]
    public void Samples_AreFourIntegersOfSixteenBits() => Assert.Equal(8, Marshal.SizeOf<DitchAxisSample>());

    [Fact]
    public void Update_OfADitch_GivesASampleWithItsAxisItsWidthAndItsBed()
    {
        var changed = _field.Update([Ditch(1, 200, Bed, (4_000, 16_100), (28_000, 16_100))]);

        var tile = _field.TileOf(0)!;
        var sample = tile.Samples[(64 * tile.SamplesPerSide) + 64];
        var (offset, _, normalX, normalZ) = DitchAxisReading.Way(sample);
        Assert.Equal([0], changed);
        Assert.Equal((ChunkSideMm / SampleMm) + 1, tile.SamplesPerSide);
        Assert.Equal(100, Math.Abs(offset), 0.1);
        Assert.Equal(0, normalX, 0.001);
        Assert.Equal(1, Math.Abs(normalZ), 0.001);
        Assert.Equal(200, DitchAxisReading.WidthMm(sample));
        Assert.Equal(Bed, tile.BaseBedUnits + (sample.Bed * 5));
    }

    // The axis passes at a different distance from the samples in each case.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 125)]
    [InlineData(20, 40)]
    [InlineData(45, 90)]
    public void Update_OfAStraightDitchOfTwoTenths_KeepsItsEdgeWithinTwoMillimetres(int degrees, int shiftMm)
    {
        var (cos, sin) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
        (double X, double Z) At(double alongMm, double besideMm) =>
            (6_000 + (alongMm * cos) - (besideMm * sin), 7_000 + shiftMm + (alongMm * sin) + (besideMm * cos));
        var ditch = Ditch(1, 200, Bed, Whole(At(0, 0)), Whole(At(16_000, 0)));

        _field.Update([ditch]);

        for (var along = 1_000.0; along <= 15_000; along += 97)
        {
            for (var beside = -180; beside <= 180; beside += 15)
            {
                var (x, z) = At(along, beside);
                var exact = Exact([ditch], x, z);
                Assert.Equal(exact, Edge(_field, x, z), StraightToleranceMm);
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(170)]
    public void Update_OfAnArcOfTwoMetres_KeepsItsEdgeWithinThirteenMillimetres(int shiftMm)
    {
        var ditch = Arc(shiftMm, out var onArc);

        _field.Update([ditch]);

        for (var part = 0.15; part <= 0.85; part += 0.013)
        {
            for (var beside = -180; beside <= 180; beside += 20)
            {
                var (x, z) = onArc(part, beside);
                Assert.Equal(Exact([ditch], x, z), Edge(_field, x, z), ArcToleranceMm);
            }
        }
    }

    [Theory]
    [InlineData(0, 125)]
    [InlineData(7, 0)]
    [InlineData(45, 88)]
    [InlineData(83, 201)]
    public void Update_OfADitchOfTwoTenths_NeverDisappearsAlongItsAxis(int degrees, int shiftMm)
    {
        var (cos, sin) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
        var (fromX, fromZ) = (6_000.0 + shiftMm, 7_000.0 + shiftMm);
        _field.Update([Ditch(1, 200, Bed, Whole((fromX, fromZ)), Whole((fromX + (15_000 * cos), fromZ + (15_000 * sin))))]);

        for (var along = 100.0; along <= 14_900; along += 10)
        {
            var edge = Edge(_field, fromX + (along * cos), fromZ + (along * sin));
            Assert.True(edge < -50, $"{edge} at {along}.");
        }
    }

    [Fact]
    public void Update_OfTwoDitchesThatComeNear_GivesEachItsTurnInGroupsOfTwoByTwo()
    {
        _field.Update([
            Ditch(1, 200, Bed, (4_000, 16_000), (28_000, 16_000)),
            Ditch(2, 300, Bed, (4_000, 16_500), (28_000, 16_500)),
        ]);

        var tile = _field.TileOf(0)!;
        for (var x = 40; x < 44; x++)
        {
            // On the first one both are within reach: the turn of the sample says which of the two it speaks of.
            Assert.Equal(x % 2 == 0 ? (0, 200) : (1, 300), TurnAndWidth(tile, x, 64));
            // A row whose turns neither has: the nearest.
            Assert.Equal((1, 300), TurnAndWidth(tile, x, 65));
        }
    }

    [Fact]
    public void Update_OfDitchesFarApart_GivesThemTheSameTurn()
    {
        _field.Update([
            Ditch(1, 200, Bed, (4_000, 8_000), (28_000, 8_000)),
            Ditch(2, 200, Bed, (4_000, 24_000), (28_000, 24_000)),
        ]);

        var tile = _field.TileOf(0)!;
        Assert.Equal(0, TurnAndWidth(tile, 41, 32).Turn);
        Assert.Equal(0, TurnAndWidth(tile, 41, 96).Turn);
    }

    // The first one goes away: the second keeps its turn, so the tiles that the change does not reach stay true.
    [Fact]
    public void Update_WhenANeighbourGoes_KeepsTheTurnOfTheOther()
    {
        var first = Ditch(1, 200, Bed, (4_000, 16_000), (28_000, 16_000));
        var second = Ditch(2, 200, Bed, (4_000, 16_500), (60_000, 16_500));
        _field.Update([first, second]);
        var beyond = _field.TileOf(1);

        var changed = _field.Update([second]);

        Assert.Equal([0], changed);
        Assert.Same(beyond, _field.TileOf(1));
        Assert.Equal(1, TurnAndWidth(_field.TileOf(0)!, 101, 66).Turn);
    }

    [Theory]
    [InlineData(200, 60)]
    [InlineData(400, 120)]
    [InlineData(500, 150)]
    [InlineData(1_000, 150)]
    public void ToeMm_IsThreeTenthsOfTheWidthUpToItsMost(int widthMm, double toeMm) =>
        Assert.Equal(toeMm, Settings().ToeMm(widthMm), 0.001);

    // The branch of 1 m ends on the axis of one of 0.2 m: it goes no further than the radius of that one (AM6).
    [Fact]
    public void Update_OfAWideBranchIntoANarrowDitch_EntersItNoFurtherThanItsRadius()
    {
        _field.Update([
            Ditch(1, 200, Bed, (8_000, 16_110), (24_000, 16_110)),
            Ditch(2, 1_000, Bed, (16_000, 8_000), (16_000, 16_110)),
        ]);

        Assert.True(Edge(_field, 16_400, 16_110 + 80) < 0);
        for (var x = 15_550; x <= 16_450; x += 30)
        {
            Assert.True(Edge(_field, x, 16_110 + 130) > 0, $"Out on the other side at {x}.");
        }
    }

    // A narrow branch goes its own toe past the axis it joins.
    [Fact]
    public void Update_OfANarrowBranch_ReachesItsBottomAsFarAsTheAxis()
    {
        _field.Update([
            Ditch(1, 200, Bed, (8_000, 16_110), (24_000, 16_110)),
            Ditch(2, 200, Bed, (16_000, 8_000), (16_000, 16_110)),
        ]);

        for (var z = 15_000; z <= 16_110; z += 40)
        {
            Assert.True(Edge(_field, 16_000, z) < -50, $"A sill at {z}.");
        }
    }

    // The cases of the prototype, with its widths: straight pieces in a window of 4 m.
    [Theory]
    [InlineData("T 0.2 into 0.2")]
    [InlineData("T 0.2 into 1")]
    [InlineData("T 1 into 0.2")]
    [InlineData("T 0.5 into 0.5")]
    [InlineData("T slanted 0.2 into 0.2")]
    [InlineData("T slanted 0.2 into 1")]
    [InlineData("cross 0.2 and 0.2")]
    [InlineData("cross 1 and 0.2")]
    [InlineData("cross 0.3 and 0.5")]
    [InlineData("cross at 20 degrees")]
    [InlineData("Y 0.2")]
    [InlineData("0.2 going on as 1")]
    [InlineData("two 0.2 at 0.3 m")]
    [InlineData("ends")]
    public void Update_OfAJunctionOrAnEnd_LeavesNoSpurAndNoHole(string kind)
    {
        var ditches = Junction(kind);

        _field.Update(ditches);

        var wrong = new List<string>();
        for (var z = 14_000; z <= 18_000; z += 20)
        {
            for (var x = 14_000; x <= 18_000; x += 20)
            {
                var (exact, drawn) = (Exact(ditches, x, z), Edge(_field, x, z));
                if ((exact > JunctionToleranceMm && drawn < 0) || (exact < -JunctionToleranceMm && drawn >= 0))
                {
                    wrong.Add($"({x}, {z}) exact {exact:F0} drawn {drawn:F0}");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count} points, first {string.Join("; ", wrong.Take(5))}");
    }

    [Theory]
    [InlineData("T 0.2 into 1")]
    [InlineData("cross 0.3 and 0.5")]
    [InlineData("Y 0.2")]
    public void Update_OfAJunction_GivesTheSameSamplesWhateverTheOrder(string kind)
    {
        var ditches = Junction(kind);
        var reversed = Field();

        _field.Update(ditches);
        reversed.Update([.. ditches.Reverse()]);

        Assert.Equal(_field.TileOf(0)!.Samples.ToArray(), reversed.TileOf(0)!.Samples.ToArray());
    }

    // The bed of each tile is counted from its own lowest: both sides of a border must still say the same level.
    [Fact]
    public void Update_OfNeighbourTiles_SaysTheSameOnTheirBorder()
    {
        int[] beds = [Bed, Bed - 1_003, Bed - 2_006, Bed - 3_009];
        _field.Update([
            Sloping(1, 300, beds, (20_000, 20_000), (44_000, 44_000)),
            Ditch(2, 200, Bed - 5_001, (32_000, 24_000), (32_000, 32_250)),
        ]);

        const int Last = ChunkSideMm / SampleMm;
        for (var i = 0; i <= Last; i++)
        {
            AssertSame(0, (Last, i), 1, (0, i));
            AssertSame(0, (i, Last), Chunks, (i, 0));
        }
    }

    // Face i of n lies at (i + 1/2) of the length over n.
    [Fact]
    public void Update_OfBedsThatFall_InterpolatesThemAlongTheTrace()
    {
        int[] beds = [Bed, Bed - 1_000, Bed - 2_000, Bed - 3_000];
        _field.Update([Sloping(1, 200, beds, (4_000, 16_000), (28_000, 16_000))]);

        Assert.Equal(Bed, BedAt(7_000, 16_000), 5.0);
        Assert.Equal(Bed - 500, BedAt(10_000, 16_000), 5.0);
        Assert.Equal(Bed - 3_000, BedAt(25_000, 16_000), 5.0);
    }

    // Too far to be drawn, a sample only says how near the edge is, so that a ray does not jump over it.
    [Fact]
    public void Update_OfASampleTooFarToBeDrawn_OnlySaysHowNearTheEdgeIs()
    {
        _field.Update([Ditch(1, 200, Bed, (4_000, 16_000), (28_000, 16_000))]);

        var tile = _field.TileOf(0)!;
        // 750 mm off the axis, 650 mm off the edge.
        var near = tile.Samples[(67 * tile.SamplesPerSide) + 64];
        var far = tile.Samples[(20 * tile.SamplesPerSide) + 64];
        Assert.Equal(new DitchAxisSample(0, 0, (ushort)((1 + ((MarginMm - 650) / 10)) << 8), 0), near);
        Assert.Equal(default, far);
    }

    [Fact]
    public void Update_RemakesOnlyTheTilesThatTheChangeReaches()
    {
        var first = Ditch(1, 200, Bed, (4_000, 16_000), (28_000, 16_000));
        var far = Ditch(2, 200, Bed, (100_000, 100_000), (120_000, 100_000));
        _field.Update([first]);
        var tile = _field.TileOf(0);

        Assert.Empty(_field.Update([first]));
        Assert.Equal([15], _field.Update([first, far]));
        Assert.Same(tile, _field.TileOf(0));

        Assert.Equal([0], _field.Update([far]));
        Assert.Null(_field.TileOf(0));
    }

    [Fact]
    public void Apply_OfThePublicationAlreadyTaken_AllocatesNothing()
    {
        var registry = new PublisherRegistry();
        registry.Register(new Sharing(new PublishedDitches([Ditch(1, 200, Bed, (4_000, 16_000), (28_000, 16_000))])));
        registry.Publish(new(1, 60, default, default, 0, default, ClosesDay: false));
        Assert.True(registry.View.TryTakeNext(out var publication));
        Assert.Equal([0], _field.Apply(publication));

        var before = GC.GetAllocatedBytesForCurrentThread();
        var again = _field.Apply(publication);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(again);
    }

    private static DitchAxisSettings Settings() => new(SampleMm, MarginMm, ToeMaxMm, ToeFraction);

    internal static DitchAxisField Field() => new(Settings(), ChunkSideMm, Chunks, Chunks);

    internal static PublishedDitch Ditch(long id, int widthMm, int bed, params (int X, int Z)[] trace) =>
        Sloping(id, widthMm, [bed], trace);

    private static PublishedDitch Sloping(long id, int widthMm, int[] beds, params (int X, int Z)[] trace) => new(
        id, 0, widthMm, [.. trace.Select(point => new Mm2(point.X, point.Z))],
        [.. beds.Select(bed => new PublishedDitchFace(0, bed))], []);

    private static (int X, int Z) Whole((double X, double Z) point) => ((int)Math.Round(point.X), (int)Math.Round(point.Z));

    private static PublishedDitch Arc(int shiftMm, out Func<double, double, (double X, double Z)> onArc)
    {
        const int Segments = 32;
        const double Radius = 2_000;
        onArc = (part, beside) => (
            12_000 + shiftMm + ((Radius + beside) * Math.Cos(part * Math.PI / 2)),
            12_000 + shiftMm + ((Radius + beside) * Math.Sin(part * Math.PI / 2)));
        var at = onArc;

        return Ditch(1, 200, Bed, [.. Enumerable.Range(0, Segments + 1).Select(i => Whole(at(i / (double)Segments, 0)))]);
    }

    // Around (16, 16) m.
    private static PublishedDitch[] Junction(string kind)
    {
        static PublishedDitch[] Tee(int main, int branch, int slantMm) => [
            Ditch(1, main, Bed, (14_000, 16_110), (18_000, 16_110)),
            Ditch(2, branch, Bed, (16_070, 16_110), (16_070 + slantMm, 18_110)),
        ];
        static PublishedDitch[] Cross(int one, int other, int leanMm) => [
            Ditch(1, one, Bed, (14_000, 16_110), (18_000, 16_110)),
            Ditch(2, other, Bed - 500, (16_070 - leanMm, 14_000), (16_070 + leanMm, 18_000)),
        ];

        return kind switch
        {
            "T 0.2 into 0.2" => Tee(200, 200, 0),
            "T 0.2 into 1" => Tee(1_000, 200, 0),
            "T 1 into 0.2" => Tee(200, 1_000, 0),
            "T 0.5 into 0.5" => Tee(500, 500, 0),
            "T slanted 0.2 into 0.2" => Tee(200, 200, 2_000),
            "T slanted 0.2 into 1" => Tee(1_000, 200, 2_000),
            "cross 0.2 and 0.2" => Cross(200, 200, 0),
            "cross 1 and 0.2" => Cross(1_000, 200, 0),
            "cross 0.3 and 0.5" => Cross(300, 500, 1_000),
            "cross at 20 degrees" => [
                Ditch(1, 200, Bed, (14_000, 16_110), (18_000, 16_110)),
                Ditch(2, 200, Bed, (14_000, 15_380), (18_000, 16_840)),
            ],
            "Y 0.2" => [
                Ditch(1, 200, Bed, (14_200, 14_200), (16_100, 16_100)),
                Ditch(2, 200, Bed, (17_900, 14_100), (16_100, 16_100)),
                Ditch(3, 200, Bed, (16_100, 16_100), (16_100, 18_100)),
            ],
            "0.2 going on as 1" => [
                Ditch(1, 200, Bed, (14_000, 16_130), (16_100, 16_130)),
                Ditch(2, 1_000, Bed, (16_100, 16_130), (18_000, 16_130)),
            ],
            "two 0.2 at 0.3 m" => [
                Ditch(1, 200, Bed, (14_000, 16_000), (18_000, 16_400)),
                Ditch(2, 200, Bed, (14_000, 16_300), (18_000, 16_700)),
            ],
            _ => [
                Ditch(1, 200, Bed, (15_060, 15_080), (17_030, 15_080)),
                Ditch(2, 500, Bed, (15_040, 16_130), (16_910, 16_530)),
                Ditch(3, 1_000, Bed, (15_130, 17_370), (16_880, 17_370)),
            ],
        };
    }

    // The true edge of straight pieces and of the chords of an arc: half a width around the trace; round where the ditch
    // goes on into another, flat at a free end, and a branch reaches a toe past the axis it joins, never past its radius.
    private static double Exact(IReadOnlyList<PublishedDitch> ditches, double x, double z) =>
        ditches.Min(ditch => ExactOf(ditch, ditches, x, z));

    private static double ExactOf(PublishedDitch ditch, IReadOnlyList<PublishedDitch> all, double x, double z)
    {
        var half = ditch.WidthMm / 2.0;
        var trace = ditch.Trace;
        var round = Enumerable.Range(0, trace.Count - 1).Min(i => Distance(trace[i], trace[i + 1], x, z)) - half;
        foreach (var (end, before) in new[] { (trace[0], trace[1]), (trace[^1], trace[^2]) })
        {
            var (dx, dz) = ((double)end.X - before.X, (double)end.Z - before.Z);
            var length = Math.Sqrt((dx * dx) + (dz * dz));
            var past = (((x - end.X) * dx) + ((z - end.Z) * dz)) / length;
            var goesOn = all.Any(other => other.Id != ditch.Id && (other.Trace[0] == end || other.Trace[^1] == end));
            if (goesOn || past <= -half)
            {
                continue;
            }

            var joined = all.Where(other => other.Id != ditch.Id
                && Distance(other.Trace[0], other.Trace[^1], end.X, end.Z) < other.WidthMm / 2.0).ToList();
            var cap = joined.Count == 0
                ? 0
                : Math.Min(Settings().ToeMm(ditch.WidthMm), joined.Min(other => other.WidthMm / 2.0));
            round = Math.Max(round, past - cap);
        }

        return round;
    }

    private static double Distance(Mm2 from, Mm2 to, double x, double z)
    {
        var (dx, dz) = ((double)to.X - from.X, (double)to.Z - from.Z);
        var part = Math.Clamp((((x - from.X) * dx) + ((z - from.Z) * dz)) / ((dx * dx) + (dz * dz)), 0, 1);
        var (offX, offZ) = (x - from.X - (part * dx), z - from.Z - (part * dz));

        return Math.Sqrt((offX * offX) + (offZ * offZ));
    }

    // The margin where nothing is drawn.
    private static double Edge(DitchAxisField field, double x, double z) => Read(field, x, z)?.EdgeMm ?? MarginMm;

    private static DitchReading? Read(DitchAxisField field, double x, double z)
    {
        var (chunkX, chunkZ) = ((int)(x / ChunkSideMm), (int)(z / ChunkSideMm));

        return field.TileOf((chunkZ * Chunks) + chunkX) is { } tile
            ? DitchAxisReading.At(tile, SampleMm, x - (chunkX * ChunkSideMm), z - (chunkZ * ChunkSideMm))
            : null;
    }

    private double BedAt(double x, double z) => Read(_field, x, z)!.Value.BedUnits;

    private static (int Turn, int WidthMm) TurnAndWidth(DitchAxisTile tile, int x, int z)
    {
        var sample = tile.Samples[(z * tile.SamplesPerSide) + x];

        return (DitchAxisReading.Way(sample).Turn, DitchAxisReading.WidthMm(sample));
    }

    private void AssertSame(int chunk, (int X, int Z) sample, int neighbour, (int X, int Z) other)
    {
        var (one, two) = (_field.TileOf(chunk)!, _field.TileOf(neighbour)!);
        var first = one.Samples[(sample.Z * one.SamplesPerSide) + sample.X];
        var second = two.Samples[(other.Z * two.SamplesPerSide) + other.X];
        Assert.Equal(first with { Bed = 0 }, second with { Bed = 0 });
        if (DitchAxisReading.WidthMm(first) > 0)
        {
            Assert.Equal(one.BaseBedUnits + (first.Bed * 5), two.BaseBedUnits + (second.Bed * 5));
        }
    }

    private sealed class Sharing(PublishedDitches ditches) : IStatePublisher
    {
        public string PublisherId => "test.ditches";

        public void Publish(in PublishContext context, PublicationWriter writer) => writer.Share(ditches);
    }
}

/// <summary>The time a tile of the axes takes, measured with no other test running.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
[Collection(Name)]
public sealed class DitchAxisFieldTimeTests
{
    private const string Name = "ditch-axis-field-time";

    // 100 m in one chunk: four runs of 25 m in chords of 250 mm.
    [Fact]
    [Trait("Category", "Slow")]
    public void Update_OfATileWithAHundredMetresOfDitch_TakesUnderTwoMilliseconds()
    {
        var ditches = Enumerable.Range(0, 4)
            .Select(run => DitchAxisFieldTests.Ditch(run + 1, 1_000, 100_000, [.. Enumerable.Range(0, 101)
                .Select(i => (3_000 + (i * 250), 5_000 + (run * 6_000) + (i % 2 * 20)))]))
            .ToArray();
        // Warm up first: the game runs this compiled, not on its first calls.
        for (var i = 0; i < 100; i++)
        {
            DitchAxisFieldTests.Field().Update(ditches);
        }

        Thread.Sleep(300);
        var milliseconds = new List<double>();
        for (var i = 0; i < 41; i++)
        {
            var field = DitchAxisFieldTests.Field();
            var started = Stopwatch.GetTimestamp();
            field.Update(ditches);
            milliseconds.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            Assert.NotNull(field.TileOf(0));
        }

        var median = milliseconds.Order().ElementAt(milliseconds.Count / 2);
        Assert.True(median <= 2, $"Median {median:F2} ms.");
    }
}
