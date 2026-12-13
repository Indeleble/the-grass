using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// CA-GEO006: fitting of the free stroke of roads (ADR-0016 D3, TR-trazado-012).
// East is +X and south +Z; a positive sagitta bulges to the left of the way.
public class StrokeFittingTests
{
    private const int MinRadiusMm = 3_000;
    private const int StrokeToleranceMm = 500;
    private const int SampleSpacingMm = 250;

    private static readonly FreeStrokeLimits Limits =
        new(new CurveLimits(MinRadiusMm, ToleranceMm: 1), StrokeToleranceMm);

    // CA-GEO006-1

    [Theory]
    [InlineData(40_000, 0)]
    [InlineData(0, -40_000)]
    [InlineData(31_000, 17_000)]
    public void Fit_ANoisyStraightLine_GivesOneLine(int endX, int endZ)
    {
        var samples = Noisy(Path(new Mm2(0, 0), new Mm2(endX, endZ)), StrokeToleranceMm - 20, seed: 7);

        var fit = Fit(samples);

        Assert.Equal(new Primitive(0), Assert.Single(fit.Stroke.Primitives.ToArray()));
        Assert.Equal([new Mm2(0, 0), new Mm2(endX, endZ)], Positions(fit));
        Assert.False(fit.IsAdjusted(0));
    }

    // CA-GEO006-2

    [Theory]
    [InlineData(20_000, 20_000)] // 90 degrees to the right
    [InlineData(20_000, -20_000)] // 90 degrees to the left
    [InlineData(34_142, 14_142)] // 45 degrees to the right
    [InlineData(34_142, -14_142)] // 45 degrees to the left
    public void Fit_AKink_RoundsItWithTheMinimumRadius(int endX, int endZ)
    {
        var samples = Path(new Mm2(0, 0), new Mm2(20_000, 0), new Mm2(endX, endZ));

        var fit = Fit(samples);

        var primitives = fit.Stroke.Primitives.ToArray();
        Assert.Equal(3, primitives.Length);
        Assert.Equal(0, primitives[0].SagittaMm);
        Assert.Equal(0, primitives[2].SagittaMm);
        Assert.Equal([false, true, false], Adjusted(fit));
        Assert.InRange(RadiusOf(fit, 1), MinRadiusMm, MinRadiusMm * 1.01);
        Assert.Equal(Math.Sign(endZ), Math.Sign(primitives[1].SagittaMm));
        AssertTangent(fit);
    }

    [Theory]
    [InlineData(20_000, 0, 0, 100)] // doubles back next to where it came
    [InlineData(2_000, 0, 2_000, 2_000)] // arms too short for the minimum radius
    public void Fit_AKinkWithNoRoomForTheMinimumRadius_KeepsBothEndsAndIsAdjusted(
        int cornerX, int cornerZ, int endX, int endZ)
    {
        var end = new Mm2(endX, endZ);
        var samples = Path(new Mm2(0, 0), new Mm2(cornerX, cornerZ), end);

        var fit = Fit(samples);

        Assert.Equal(new Mm2(0, 0), Positions(fit)[0]);
        Assert.Equal(end, Positions(fit)[^1]);
        Assert.Contains(true, Adjusted(fit));
        AssertBuildableAndTangent(fit);
    }

    [Fact]
    public void Fit_AStrokeThatEndsGoingOutAndBack_IsAdjusted()
    {
        var corner = new Mm2(0, 0);
        var samples = Path(new Mm2(0, 20_000), corner, new Mm2(20_000, 0), corner);

        var fit = Fit(samples);

        Assert.Equal([new Mm2(0, 20_000), corner], Positions(fit));
        Assert.True(fit.IsAdjusted(0));
    }

    // CA-GEO021: a stroke that ends going out and back is fitted as the one without the excursion, only
    // marked as adjusted where it was. The fillet the excursion would ask for at (20000, 5000) leaves no room
    // on that leg for the one of the corner before it.
    [Theory]
    [InlineData(1)] // out to (30000, 5000) and back
    [InlineData(2)] // out to (30000, 5000), on to (30000, 15000) and back the same way
    public void Fit_AStrokeThatEndsGoingOutAndBackPastACorner_IsFittedWithoutTheExcursion(int legs)
    {
        Mm2[] drawn = [new(0, 0), new(20_000, 0), new(20_000, 5_000)];
        Mm2[] excursion = [new(30_000, 5_000), new(30_000, 15_000)];
        var there = excursion.Take(legs).ToArray();
        var back = there.SkipLast(1).Reverse().Append(drawn[^1]);

        var fit = Fit(Path([.. drawn, .. there, .. back]));

        Assert.Equal(
            [new Mm2(0, 0), new Mm2(16_999, 0), new Mm2(20_000, 3_001), new Mm2(20_000, 5_000)], Positions(fit));
        Assert.Equal([new Primitive(0), new Primitive(879), new Primitive(0)], fit.Stroke.Primitives.ToArray());
        Assert.Equal([false, true, true], Adjusted(fit));
    }

    [Fact]
    public void Fit_AStrokeThatEndsWithTwoExcursionsInARow_IsFittedWithoutEither()
    {
        var corner = new Mm2(20_000, 5_000);
        var samples = Path(
            new Mm2(0, 0), new Mm2(20_000, 0), corner, new Mm2(30_000, 5_000), corner, new Mm2(12_000, 13_000), corner);

        var fit = Fit(samples);

        Assert.Equal([new Mm2(0, 0), new Mm2(16_999, 0), new Mm2(20_000, 3_001), corner], Positions(fit));
        Assert.Equal([false, true, true], Adjusted(fit));
    }

    [Fact]
    public void Fit_AStrokeThatOnlyGoesOutAndBack_GivesNoStroke()
    {
        Assert.Null(StrokeFitting.Fit(Path(new Mm2(0, 0), new Mm2(20_000, 0), new Mm2(0, 0)), Limits));
    }

    // The ends of the ranges of radio_curva_min_m and tolerancia_trazo_libre_m.
    [Theory]
    [InlineData(1_000, 100)]
    [InlineData(1_000, 2_000)]
    [InlineData(50_000, 100)]
    [InlineData(50_000, 2_000)]
    public void Fit_AtTheEndsOfTheDataRanges_IsBuildableAndTangent(int minRadiusMm, int toleranceMm)
    {
        var limits = new FreeStrokeLimits(new CurveLimits(minRadiusMm, ToleranceMm: 1), toleranceMm);
        var random = new Random(11);
        for (var attempt = 0; attempt < 600; attempt++)
        {
            var fit = StrokeFitting.Fit(RandomWalk(random, 1 << (6 + (attempt % 12))), limits);

            if (fit is not null)
            {
                AssertBuildableAndTangent(fit, minRadiusMm);
            }
        }
    }

    [Theory]
    [InlineData(20_000)]
    [InlineData(60_000)]
    public void Fit_ADrawnCircle_FollowsItWithSmoothArcs(int radiusMm)
    {
        var samples = Circle(radiusMm, degrees: 270);

        var fit = Fit(samples);

        Assert.All(Adjusted(fit), Assert.False);
        Assert.All(fit.Stroke.Primitives.ToArray(), primitive => Assert.NotEqual(0, primitive.SagittaMm));
        Assert.All(
            Polyline(fit),
            point => Assert.InRange(
                Distance(point, new Mm2(0, radiusMm)), radiusMm - StrokeToleranceMm, radiusMm + StrokeToleranceMm));
        AssertBuildableAndTangent(fit);
    }

    [Fact]
    public void Fit_ADrawnWave_IsTangentThroughItsChangesOfSide()
    {
        var samples = Enumerable.Range(0, 321)
            .Select(i => new Mm2(i * 250, (int)Math.Round(5_000 * Math.Sin(i * 250 / 8_000.0))))
            .ToArray();

        var fit = Fit(samples);

        var sides = fit.Stroke.Primitives.ToArray().Select(primitive => Math.Sign(primitive.SagittaMm)).ToList();
        Assert.Contains(1, sides);
        Assert.Contains(-1, sides);

        // Its tightest turn has a radius of almost 13 m: there is no kink to round anywhere.
        Assert.All(Adjusted(fit), Assert.False);
        AssertBuildableAndTangent(fit);
    }

    // CA-GEO006-3

    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(1, 300)]
    [InlineData(2, 1_500)]
    [InlineData(3, 6_000)]
    [InlineData(4, 25_000)]
    [InlineData(5, 200_000)]
    public void Fit_AnyStroke_IsBuildableAndTangent(int seed, int stepMm)
    {
        var random = new Random(seed);
        for (var attempt = 0; attempt < 300; attempt++)
        {
            var samples = RandomWalk(random, stepMm);

            var fit = StrokeFitting.Fit(samples, Limits);

            if (fit is not null)
            {
                Assert.Equal(samples[0], Positions(fit)[0]);
                AssertBuildableAndTangent(fit);
            }
        }
    }

    [Fact]
    public void Fit_AHandDrawnStrokeWithNoise_NeverGoesUnderTheMinimumRadius()
    {
        var samples = Noisy(Circle(8_000, degrees: 180), amplitudeMm: 300, seed: 7);

        AssertBuildableAndTangent(Fit(samples));
    }

    // CA-GEO006-4

    [Fact]
    public void Fit_WithoutAtLeastTwoDifferentSamples_GivesNoStroke()
    {
        var point = new Mm2(1_000, 2_000);

        Assert.Null(StrokeFitting.Fit([], Limits));
        Assert.Null(StrokeFitting.Fit([point], Limits));
        Assert.Null(StrokeFitting.Fit([point, point, point], Limits));
    }

    [Fact]
    public void Fit_AStrokeThatReturnsToItsStartWithinTheTolerance_GivesNoStroke()
    {
        Assert.Null(StrokeFitting.Fit([new Mm2(0, 0), new Mm2(300, 0), new Mm2(0, 0)], Limits));
    }

    [Fact]
    public void Fit_IgnoresRepeatedConsecutiveSamples()
    {
        var samples = Path(new Mm2(0, 0), new Mm2(20_000, 0), new Mm2(20_000, 20_000));
        var repeated = samples.SelectMany(sample => new[] { sample, sample, sample }).ToArray();

        var fit = Fit(repeated);

        Assert.Equal(Positions(Fit(samples)), Positions(fit));
        Assert.Equal(Fit(samples).Stroke.Primitives.ToArray(), fit.Stroke.Primitives.ToArray());
    }

    // Determinism: golden vector, worked out by hand. The fillet starts a minimum radius plus 1 mm before
    // the kink, and its sagitta is 4244 / 2 * tan(22.5 degrees) = 879.

    [Fact]
    public void Fit_ARightAngle_GivesTheGoldenStroke()
    {
        var fit = Fit(Path(new Mm2(0, 0), new Mm2(20_000, 0), new Mm2(20_000, 20_000)));

        Assert.Equal(
            [new Mm2(0, 0), new Mm2(16_999, 0), new Mm2(20_000, 3_001), new Mm2(20_000, 20_000)], Positions(fit));
        Assert.Equal([new Primitive(0), new Primitive(879), new Primitive(0)], fit.Stroke.Primitives.ToArray());
    }

    // Recorded from the implementation: pins the biarcs, which are not worked out by hand.
    [Fact]
    public void Fit_ADrawnS_GivesTheGoldenStroke()
    {
        int[] heights =
        [
            0, 2_296, 4_243, 5_543, 6_000, 5_543, 4_243, 2_296, 0,
            -2_296, -4_243, -5_543, -6_000, -5_543, -4_243, -2_296, 0,
        ];

        var fit = Fit(heights.Select((z, i) => new Mm2(i * 2_500, z)).ToArray());

        Assert.Equal(
            "0,0 5000,4243 7417,5446 10000,6000 12572,5427 15000,4243 18855,1146 22500,-2296 24881,-4168 "
            + "27500,-5543 29994,-5845 32500,-5543 36457,-3225 40000,0",
            string.Join(" ", Positions(fit).Select(point => $"{point.X},{point.Z}")));
        Assert.Equal(
            [-333, -27, -140, -145, -10, -258, 161, -29, 164, 89, 63, 359, -122],
            fit.Stroke.Primitives.ToArray().Select(primitive => primitive.SagittaMm));
        Assert.All(Adjusted(fit), Assert.False);
    }

    private static FittedStroke Fit(Mm2[] samples)
    {
        var fit = StrokeFitting.Fit(samples, Limits);
        Assert.NotNull(fit);

        return fit;
    }

    private static List<Mm2> Positions(FittedStroke fit) =>
        fit.Stroke.Points.ToArray().Select(point => point.Position).ToList();

    private static List<bool> Adjusted(FittedStroke fit) =>
        Enumerable.Range(0, fit.Stroke.Primitives.Length).Select(fit.IsAdjusted).ToList();

    // Samples every quarter of a metre along straight legs, corners included.
    private static Mm2[] Path(params Mm2[] corners)
    {
        var samples = new List<Mm2> { corners[0] };
        for (var leg = 1; leg < corners.Length; leg++)
        {
            var (from, to) = (corners[leg - 1], corners[leg]);
            var steps = Math.Max(1, (int)(Distance(from, to) / SampleSpacingMm));
            for (var i = 1; i <= steps; i++)
            {
                samples.Add(new Mm2(
                    from.X + (int)((long)(to.X - from.X) * i / steps),
                    from.Z + (int)((long)(to.Z - from.Z) * i / steps)));
            }
        }

        return samples.ToArray();
    }

    // Leaves the origin eastwards and turns right, round a centre to the south.
    private static Mm2[] Circle(int radiusMm, int degrees)
    {
        var steps = (int)(radiusMm * degrees * Math.PI / 180 / SampleSpacingMm);

        return Enumerable.Range(0, steps + 1)
            .Select(i => i * degrees * Math.PI / 180 / steps)
            .Select(angle => new Mm2(
                (int)Math.Round(radiusMm * Math.Sin(angle)),
                (int)Math.Round(radiusMm * (1 - Math.Cos(angle)))))
            .ToArray();
    }

    // Moves every sample but the two ends, by less than the amplitude.
    private static Mm2[] Noisy(Mm2[] samples, int amplitudeMm, int seed)
    {
        var random = new Random(seed);
        var component = (int)(amplitudeMm / Math.Sqrt(2));

        return samples
            .Select((sample, i) => i == 0 || i == samples.Length - 1
                ? sample
                : new Mm2(
                    sample.X + random.Next(-component, component + 1),
                    sample.Z + random.Next(-component, component + 1)))
            .ToArray();
    }

    private static Mm2[] RandomWalk(Random random, int stepMm)
    {
        var samples = new Mm2[random.Next(2, 30)];
        samples[0] = new Mm2(4_000_000, 4_000_000);
        var heading = random.NextDouble() * 2 * Math.PI;
        var wander = random.NextDouble() * Math.PI;
        for (var i = 1; i < samples.Length; i++)
        {
            heading += wander * ((2 * random.NextDouble()) - 1);
            var length = random.Next(stepMm / 4, stepMm);
            samples[i] = new Mm2(
                samples[i - 1].X + (int)(length * Math.Cos(heading)),
                samples[i - 1].Z + (int)(length * Math.Sin(heading)));
        }

        return samples;
    }

    private static List<Mm2> Polyline(FittedStroke fit)
    {
        var points = Positions(fit);
        var polyline = new List<Mm2>();
        for (var i = 0; i < fit.Stroke.Primitives.Length; i++)
        {
            var sagitta = fit.Stroke.Primitives[i].SagittaMm;
            var vertices = new Mm2[ArcSampling.ChordCount(points[i], points[i + 1], sagitta) + 1];
            ArcSampling.WriteVertices(points[i], points[i + 1], sagitta, vertices);
            polyline.AddRange(vertices);
        }

        return polyline;
    }

    private static double Distance(Mm2 from, Mm2 to)
    {
        var dx = (double)to.X - from.X;
        var dz = (double)to.Z - from.Z;

        return Math.Sqrt((dx * dx) + (dz * dz));
    }

    private static double RadiusOf(FittedStroke fit, int primitive)
    {
        var chord = Distance(fit.Stroke.Points[primitive].Position, fit.Stroke.Points[primitive + 1].Position);
        var sagitta = Math.Abs((double)fit.Stroke.Primitives[primitive].SagittaMm);

        return (chord * chord / (8 * sagitta)) + (sagitta / 2);
    }

    private static void AssertBuildableAndTangent(FittedStroke fit, int minRadiusMm = MinRadiusMm)
    {
        var points = Positions(fit);
        for (var i = 0; i < fit.Stroke.Primitives.Length; i++)
        {
            Assert.True(
                ArcRadius.IsAtLeast(points[i], points[i + 1], fit.Stroke.Primitives[i].SagittaMm, minRadiusMm),
                $"Too tight from {points[i]} to {points[i + 1]}: {fit.Stroke.Primitives[i]}");
        }

        AssertTangent(fit);
    }

    // At every joint, the change of direction is one that a millimetre of sagitta of the shorter of the two
    // parts would take away.
    private static void AssertTangent(FittedStroke fit)
    {
        var points = Positions(fit);
        for (var i = 1; i < fit.Stroke.Primitives.Length; i++)
        {
            var (before, joint, after) = (points[i - 1], points[i], points[i + 1]);
            var arriving = Heading(before, joint) - HalfTurnOfArc(before, joint, fit.Stroke.Primitives[i - 1]);
            var leaving = Heading(joint, after) + HalfTurnOfArc(joint, after, fit.Stroke.Primitives[i]);
            var shorter = Math.Min(Distance(before, joint), Distance(joint, after));
            var error = Math.IEEERemainder(leaving - arriving, 2 * Math.PI) * shorter / 4;

            Assert.True(Math.Abs(error) <= 1, $"A kink of {error:F2} mm at {joint}, joint {i}.");
        }
    }

    // Headings are anticlockwise from east, as seen on the map.
    private static double Heading(Mm2 from, Mm2 to) => Math.Atan2((double)from.Z - to.Z, (double)to.X - from.X);

    private static double HalfTurnOfArc(Mm2 start, Mm2 end, Primitive primitive) =>
        2 * Math.Atan(2.0 * primitive.SagittaMm / Distance(start, end));
}
