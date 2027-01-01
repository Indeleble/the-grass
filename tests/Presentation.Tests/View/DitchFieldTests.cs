using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

/// <summary>The field of the ditches: distance and bed, by tiles (obras-hidraulicas 017c).</summary>
public sealed class DitchFieldTests
{
    private const int ChunkSideMm = 32_000;
    private const int Chunks = 4;
    private const int SampleMm = 250;
    private const int MarginMm = 1_000;
    private const int ToeMm = 150;
    private const int BankSlope = 2;
    private const int Narrow = 500;
    private const int Wide = 1_000;

    // The relief is in tenths of a millimetre.
    private const int UnitsPerMm = 10;
    private const int Bed = 100_000;
    private const float ToleranceMm = 1f;

    private readonly DitchField _field = Field();

    [Fact]
    public void Update_OfADitch_GivesATileUnderIt()
    {
        var changed = _field.Update([Ditch(1, Narrow, Bed, (4_000, 16_000), (28_000, 16_000))]);

        Assert.NotNull(_field.TileOf(0));
        Assert.Equal([0], changed);
    }

    // The bank leaves the toe and meets ground 0.3 m over the bed at the edge of the type.
    [Theory]
    [InlineData(Narrow)]
    [InlineData(Wide)]
    public void Update_OfAStraightDitch_ReachesTheGroundAtHalfItsWidthFromItsAxis(int widthMm)
    {
        _field.Update([Ditch(1, widthMm, Bed, (4_000, 16_000), (28_000, 16_000))]);

        Assert.Equal(-widthMm / 2f, DistanceAt(_field, 16_000, 16_000), ToleranceMm);
        Assert.Equal(0, DistanceAt(_field, 16_000, 16_000 + (widthMm / 2)), ToleranceMm);
        Assert.Equal(300, HeightAboveBedMm(_field, 16_000, 16_000 + (widthMm / 2)), ToleranceMm * BankSlope);
        Assert.Equal(Bed, BottomAt(_field, 16_000, 16_000));
    }

    // Ground 1.2 m over the bed: the same bank, and the mouth opens to 450 mm beyond the edge.
    [Fact]
    public void Update_OfADeepBed_KeepsTheDistanceAsFarAsTheBankNeeds()
    {
        _field.Update([Ditch(1, Narrow, Bed, (4_000, 16_000), (28_000, 16_000))]);

        Assert.Equal(1_200, HeightAboveBedMm(_field, 16_000, 16_700), ToleranceMm * BankSlope);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    [InlineData(45)]
    public void Update_OfASlantedDitch_DrawsBothEdgesAlongItsTrace(int degrees)
    {
        var (cos, sin) = (Math.Cos(degrees * Math.PI / 180), Math.Sin(degrees * Math.PI / 180));
        (int, int) At(double alongMm) =>
            ((int)Math.Round(6_130 + (alongMm * cos)), (int)Math.Round(7_070 + (alongMm * sin)));

        foreach (var width in new[] { Narrow, Wide })
        {
            var field = Field();
            field.Update([Ditch(1, width, Bed, At(0), At(20_000))]);

            for (var along = 1_000.0; along <= 19_000; along += 110)
            {
                var (x, z) = At(along);
                AssertEdges(field, x, z, -sin, cos, width);
            }
        }
    }

    [Theory]
    [InlineData(2_000)]
    [InlineData(5_000)]
    public void Update_OfAnArc_DrawsBothEdgesAlongItsTrace(int radiusMm)
    {
        const int Segments = 32;
        (double X, double Z) OnArc(double part) =>
            (12_090 + (radiusMm * Math.Cos(part * Math.PI / 2)), 12_040 + (radiusMm * Math.Sin(part * Math.PI / 2)));
        var trace = Enumerable.Range(0, Segments + 1)
            .Select(i => OnArc(i / (double)Segments))
            .Select(point => ((int)Math.Round(point.X), (int)Math.Round(point.Z)))
            .ToArray();

        foreach (var width in new[] { Narrow, Wide })
        {
            var field = Field();
            field.Update([Ditch(1, width, Bed, trace)]);

            for (var part = 0.2; part <= 0.8; part += 0.02)
            {
                var (x, z) = OnArc(part);
                AssertEdges(field, x, z, Math.Cos(part * Math.PI / 2), Math.Sin(part * Math.PI / 2), width);
            }
        }
    }

    // Face i of n lies at (i + 1/2) of the length over n.
    [Fact]
    public void Update_OfBedsThatFall_InterpolatesThemAlongTheTraceWithoutSteps()
    {
        int[] beds = [Bed, Bed - 1_000, Bed - 2_000, Bed - 3_000];
        _field.Update([Sloping(1, Narrow, beds, (4_000, 16_000), (44_000, 16_000))]);

        Assert.Equal(Bed, BottomAt(_field, 9_000, 16_000));
        Assert.Equal(Bed - 500, BottomAt(_field, 14_000, 16_000));
        Assert.Equal(Bed - 3_000, BottomAt(_field, 39_000, 16_000));
        Assert.Equal(Bed, BottomAt(_field, 4_000, 16_000));
        Assert.Equal(Bed - 3_000, BottomAt(_field, 44_000, 16_000));
        for (var x = 4_000; x < 44_000; x += SampleMm)
        {
            var step = BottomAt(_field, x, 16_000) - BottomAt(_field, x + SampleMm, 16_000);
            Assert.InRange(step, 0, 26);
        }
    }

    // 0.003 over faces of 2 m: the bed falls 6 mm from one to the next.
    [Fact]
    public void Update_OfASlopingDitch_KeepsTheWidthOfItsBottom()
    {
        var beds = Enumerable.Range(0, 12).Select(i => Bed - (i * 6 * UnitsPerMm)).ToArray();
        _field.Update([Sloping(1, Narrow, beds, (4_000, 16_000), (28_000, 16_000))]);

        for (var x = 5_000; x <= 27_000; x += SampleMm)
        {
            Assert.Equal(-250, DistanceAt(_field, x, 16_000), ToleranceMm);
        }
    }

    // Beside a lower ditch, the inside of the higher one goes no further than the toe, or it would leave a groove.
    [Fact]
    public void Update_OfTwoDitchesWithAnotherBed_CutsTheInsideBetweenThemAtTheToe()
    {
        var high = Ditch(1, Wide, Bed, (4_000, 16_000), (28_000, 16_000));
        var low = Ditch(2, Wide, Bed - (1_000 * UnitsPerMm), (4_000, 16_750), (28_000, 16_750));
        _field.Update([high]);
        Assert.Equal(-250, DistanceAt(_field, 16_000, 15_750), ToleranceMm);

        _field.Update([high, low]);

        Assert.Equal(-ToeMm, DistanceAt(_field, 16_000, 15_750), ToleranceMm);
        Assert.Equal(Bed, BottomAt(_field, 16_000, 15_750));
        Assert.Equal(Bed - (1_000 * UnitsPerMm), BottomAt(_field, 16_000, 16_000));
    }

    // Beds that differ by what cannot be seen: the ditch of 0.5 m keeps the width of its flat bottom up to the crossing. The
    // line lies on its toe, 100 mm off its axis.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(150)]
    [InlineData(-150)]
    public void Update_OfACrossingWithNearlyTheSameBed_LeavesNoBumpOnTheBottom(int wideUnder)
    {
        CrossNarrowAndWide(wideUnder);

        for (var z = 14_000; z <= 18_000; z += SampleMm / 5)
        {
            Assert.InRange(HeightAboveBedMm(_field, 16_100, z), 0, ToleranceMm);
        }
    }

    // What is drawn between samples mixes distances and beds apart: it may go under them by the little that is let go as
    // the same bed, and no more.
    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    [InlineData(-200)]
    [InlineData(201)]
    [InlineData(-201)]
    [InlineData(1_000)]
    [InlineData(-1_000)]
    [InlineData(10_000)]
    [InlineData(-10_000)]
    public void Update_OfACrossingWithAnotherBed_LeavesNoGrooveBetweenTheSamples(int wideUnder)
    {
        const double Unseen = 200;
        CrossNarrowAndWide(wideUnder);

        for (var z = 14_000; z < 18_000; z += SampleMm)
        {
            for (var x = 14_000; x < 18_000; x += SampleMm)
            {
                (int X, int Z)[] corners = [(x, z), (x + SampleMm, z), (x, z + SampleMm), (x + SampleMm, z + SampleMm)];
                var lowest = corners.Min(at => HeightUnits(DistanceAt(_field, at.X, at.Z), BottomAt(_field, at.X, at.Z)));
                var middle = HeightUnits(
                    DistanceAt(_field, x + (SampleMm / 2), z + (SampleMm / 2)), corners.Average(at => BottomAt(_field, at.X, at.Z)));

                Assert.True(middle >= lowest - Unseen, $"({x}, {z}): {middle} under {lowest}.");
            }
        }
    }

    // A T, a Y and a crossing at (16, 16) m, each arm with its own bed.
    [Theory]
    [InlineData("T")]
    [InlineData("Y")]
    [InlineData("cross")]
    public void Update_OfAJunction_GivesTheLowestGroundWhateverTheOrder(string kind)
    {
        (int, int) centre = (16_000, 16_000);
        PublishedDitch[] ditches = kind switch
        {
            "T" => [Ditch(1, Narrow, Bed, (8_000, 16_000), (24_000, 16_000)),
                Ditch(2, Wide, Bed - 500, (16_000, 8_000), centre)],
            "Y" => [Ditch(1, Narrow, Bed, (16_000, 24_000), centre),
                Ditch(2, Narrow, Bed - 500, centre, (10_000, 10_000)),
                Ditch(3, Wide, Bed - 900, centre, (22_000, 10_000))],
            _ => [Ditch(1, Narrow, Bed, (8_000, 16_000), (24_000, 16_000)),
                Ditch(2, Narrow, Bed - 500, (16_000, 8_000), (16_000, 24_000))],
        };
        var reversed = Field();

        _field.Update(ditches);
        reversed.Update([.. ditches.Reverse()]);

        Assert.Equal(ditches.Min(ditch => ditch.Faces[0].BedElevationUnits), BottomAt(_field, 16_000, 16_000));
        var (one, other) = (_field.TileOf(0)!, reversed.TileOf(0)!);
        for (var z = 0; z < one.SamplesPerSide; z++)
        {
            for (var x = 0; x < one.SamplesPerSide; x++)
            {
                Assert.Equal(one.DistanceMm(x, z), other.DistanceMm(x, z));
                Assert.Equal(one.BottomUnits(x, z), other.BottomUnits(x, z));
            }
        }
    }

    // Two ditches that go on into one another leave no wall at the node; an end with nothing beyond rises to the ground.
    [Fact]
    public void Update_OfTwoDitchesEndToEnd_LeavesNoWallBetweenThem()
    {
        _field.Update([
            Ditch(1, Narrow, Bed, (4_000, 16_000), (16_000, 16_000)),
            Ditch(2, Narrow, Bed, (16_000, 16_000), (28_000, 16_000)),
        ]);

        Assert.Equal(-250, DistanceAt(_field, 16_000, 16_000), ToleranceMm);
        Assert.Equal(0, DistanceAt(_field, 4_000, 16_000), ToleranceMm);
        Assert.Equal(250, DistanceAt(_field, 3_750, 16_000), ToleranceMm);
        Assert.Equal(0, DistanceAt(_field, 28_000, 16_000), ToleranceMm);
    }

    // A branch that ends on the trace of another carries its flat bottom as far as it, and stops within its width.
    [Theory]
    [InlineData(Narrow)]
    [InlineData(Wide)]
    public void Update_OfABranchIntoAnotherDitch_ReachesItsBottomWithoutASill(int branchMm)
    {
        _field.Update([
            Ditch(1, Narrow, Bed, (8_000, 16_125), (24_000, 16_125)),
            Ditch(2, branchMm, Bed, (16_000, 8_000), (16_000, 16_125)),
        ]);

        for (var z = 15_000; z <= 16_000; z += SampleMm / 2)
        {
            Assert.True(DistanceAt(_field, 16_000, z) <= -ToeMm, $"A sill at {z}.");
        }

        Assert.True(DistanceAt(_field, 16_000, 16_625) > 0);
    }

    [Fact]
    public void Update_OfNeighbourTiles_RepeatsTheSamplesOfTheirBorders()
    {
        var beds = Enumerable.Range(0, 12).Select(i => Bed - (i * 200)).ToArray();
        _field.Update([
            Sloping(1, Wide, beds, (20_000, 20_000), (44_000, 44_000)),
            Ditch(2, Narrow, Bed - 5_000, (32_000, 24_000), (32_000, 32_250)),
        ]);

        const int Last = ChunkSideMm / SampleMm;
        for (var i = 0; i <= Last; i++)
        {
            AssertSame(0, (Last, i), 1, (0, i));
            AssertSame(0, (i, Last), Chunks, (i, 0));
        }
    }

    [Fact]
    public void Update_RemakesOnlyTheTilesThatTheChangeReaches()
    {
        var first = Ditch(1, Narrow, Bed, (4_000, 16_000), (28_000, 16_000));
        var far = Ditch(2, Narrow, Bed, (100_000, 100_000), (120_000, 100_000));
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
        registry.Register(new Sharing(new PublishedDitches([Ditch(1, Narrow, Bed, (4_000, 16_000), (28_000, 16_000))])));
        registry.Publish(new(1, 60, default, default, 0, default, ClosesDay: false));
        Assert.True(registry.View.TryTakeNext(out var publication));
        Assert.Equal([0], _field.Apply(publication));

        var before = GC.GetAllocatedBytesForCurrentThread();
        var again = _field.Apply(publication);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Empty(again);
    }

    // At (16, 16) m, the wide one from west to east.
    private void CrossNarrowAndWide(int wideUnder) => _field.Update([
        Ditch(1, Narrow, Bed, (16_000, 8_000), (16_000, 24_000)),
        Ditch(2, Wide, Bed - wideUnder, (8_000, 16_000), (24_000, 16_000)),
    ]);

    private static double HeightUnits(double distance, double bed) =>
        bed + (Math.Max(0, distance + ToeMm) * BankSlope * UnitsPerMm);

    internal static DitchField Field() =>
        new(new DugFieldSettings(SampleMm, MarginMm, BankSlope, ToeMm), ChunkSideMm, Chunks, Chunks);

    internal static PublishedDitch Ditch(long id, int widthMm, int bed, params (int X, int Z)[] trace) =>
        Sloping(id, widthMm, [bed], trace);

    private static PublishedDitch Sloping(long id, int widthMm, int[] beds, params (int X, int Z)[] trace) => new(
        id, 0, widthMm, [.. trace.Select(point => new Mm2(point.X, point.Z))],
        [.. beds.Select(bed => new PublishedDitchFace(0, bed))], []);

    // Where the edge of the displaced trace is, the drawn one is within 50 mm; and the axis is dug all along.
    private static void AssertEdges(DitchField field, double x, double z, double normalX, double normalZ, int widthMm)
    {
        var half = widthMm / 2.0;
        foreach (var side in new[] { -1, 1 })
        {
            var edge = DistanceAt(field, x + (side * half * normalX), z + (side * half * normalZ));
            Assert.InRange(edge, -50, 50);
        }

        Assert.True(DistanceAt(field, x, z) < -100, $"A cut at {x:F0}, {z:F0}.");
    }

    // Between samples, as the shader mixes them.
    private static float DistanceAt(DitchField field, double x, double z)
    {
        var (chunkX, chunkZ) = ((int)(x / ChunkSideMm), (int)(z / ChunkSideMm));
        var tile = field.TileOf((chunkZ * Chunks) + chunkX)!;
        var (column, row) = ((x - (chunkX * ChunkSideMm)) / SampleMm, (z - (chunkZ * ChunkSideMm)) / SampleMm);
        var (west, north) = ((int)column, (int)row);
        var (tx, tz) = ((float)(column - west), (float)(row - north));
        var (east, south) = (Math.Min(west + 1, tile.SamplesPerSide - 1), Math.Min(north + 1, tile.SamplesPerSide - 1));
        var top = float.Lerp(tile.DistanceMm(west, north), tile.DistanceMm(east, north), tx);
        var bottom = float.Lerp(tile.DistanceMm(west, south), tile.DistanceMm(east, south), tx);

        return float.Lerp(top, bottom, tz);
    }

    private static int BottomAt(DitchField field, int x, int z) =>
        field.TileOf((z / ChunkSideMm * Chunks) + (x / ChunkSideMm))!
            .BottomUnits(x % ChunkSideMm / SampleMm, z % ChunkSideMm / SampleMm);

    private static float HeightAboveBedMm(DitchField field, int x, int z) =>
        Math.Max(0, DistanceAt(field, x, z) + ToeMm) * BankSlope;

    private void AssertSame(int chunk, (int X, int Z) sample, int neighbour, (int X, int Z) other)
    {
        var (one, two) = (_field.TileOf(chunk)!, _field.TileOf(neighbour)!);
        var distance = one.DistanceMm(sample.X, sample.Z);
        Assert.Equal(distance, two.DistanceMm(other.X, other.Z));
        if (distance < MarginMm)
        {
            Assert.Equal(one.BottomUnits(sample.X, sample.Z), two.BottomUnits(other.X, other.Z));
        }
    }

    private sealed class Sharing(PublishedDitches ditches) : IStatePublisher
    {
        public string PublisherId => "test.ditches";

        public void Publish(in PublishContext context, PublicationWriter writer) => writer.Share(ditches);
    }
}

/// <summary>The time a tile takes, measured with no other test running.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
[Collection(Name)]
public sealed class DitchFieldTimeTests
{
    private const string Name = "ditch-field-time";
    private const int SampleMm = 250;
    private const int Wide = 1_000;
    private const int Bed = 100_000;

    // 100 m in one chunk: four runs of 25 m in chords of 250 mm.
    [Fact]
    [Trait("Category", "Slow")]
    public void Update_OfATileWithAHundredMetresOfDitch_TakesUnderTwoMilliseconds()
    {
        const int Runs = 4;
        const int Chords = 100;
        var ditches = Enumerable.Range(0, Runs)
            .Select(run => DitchFieldTests.Ditch(run + 1, Wide, Bed, [.. Enumerable.Range(0, Chords + 1)
                .Select(i => (3_000 + (i * SampleMm), 5_000 + (run * 6_000) + (i % 2 * 20)))]))
            .ToArray();
        // Warm up first: the game runs this compiled, not on its first calls.
        for (var i = 0; i < 100; i++)
        {
            DitchFieldTests.Field().Update(ditches);
        }

        Thread.Sleep(300);
        var milliseconds = new List<double>();
        for (var i = 0; i < 41; i++)
        {
            var field = DitchFieldTests.Field();
            var started = Stopwatch.GetTimestamp();
            field.Update(ditches);
            milliseconds.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            Assert.NotNull(field.TileOf(0));
        }

        var median = milliseconds.Order().ElementAt(milliseconds.Count / 2);
        Assert.True(median <= 2, $"Median {median:F2} ms.");
    }
}
