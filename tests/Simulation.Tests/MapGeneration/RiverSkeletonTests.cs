using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>Valley axis and channel (generacion-del-mapa 007; rule 2, F2; ADR-0009 D2, D3).</summary>
public sealed class RiverSkeletonTests
{
    private const double Epsilon = 1e-9;

    // Positions are given with half the diagonal of a 2 m cell (ADR-0009 D9).
    private const double PositionToleranceM = 1.4142135623730951;

    private static readonly MapGenerationData Data = MapTestData.Base;

    private static readonly Lazy<IReadOnlyList<(string Seed, MapSkeleton Skeleton)>> All = new(
        () => [.. MapTestData.Seeds.Select(seed => (seed, MapTestData.Draft(seed).Skeleton!))]);

    private static double Size => Data.River.MapSizeM;

    // CA-03a
    [Fact]
    public void Channel_EntersAndLeavesByOppositeEdges()
    {
        Assert.All(All.Value, one =>
        {
            var line = one.Skeleton.Channel.Line;
            var (entry, exit) = (line[0], line[line.Count - 1]);

            var alongX = OnBothEdges(entry.X, exit.X);
            var alongZ = OnBothEdges(entry.Z, exit.Z);

            Assert.True(alongX ^ alongZ, $"{one.Seed}: {entry} -> {exit}");
        });
    }

    // The four ways across the map all happen.
    [Fact]
    public void Channel_OverTheSeeds_FlowsInEveryDirection()
    {
        var ways = All.Value
            .Select(one => one.Skeleton.Channel.Line[0])
            .Select(entry => (entry.X <= Epsilon, entry.X >= Size - Epsilon, entry.Z <= Epsilon))
            .Distinct();

        Assert.Equal(4, ways.Count());
    }

    // CA-03b
    [Fact]
    public void Axis_PassesNearTheCentreOfTheMap()
    {
        Assert.All(All.Value, one => Assert.True(
            DistanceToCentre(one.Skeleton.Axis.Line) <= Data.River.MaxChannelToCentreDistanceM + Epsilon,
            one.Seed));
    }

    // CA-03e
    [Fact]
    public void Axis_WithNoRoomFromTheCentre_PassesThroughIt()
    {
        var data = Data with { River = Data.River with { MaxChannelToCentreDistanceM = 0 } };

        foreach (var seed in MapTestData.Seeds.Take(20))
        {
            var skeleton = MapTestData.Draft(seed, data).Skeleton!;

            Assert.True(DistanceToCentre(skeleton.Channel.Line) <= PositionToleranceM, seed);
        }
    }

    // CA-03c
    [Fact]
    public void Channel_EntryAndExit_AreFarFromTheCorners()
    {
        var least = Data.River.MinRiverToCornerDistanceM;

        Assert.All(All.Value, one =>
        {
            var line = one.Skeleton.Channel.Line;
            foreach (var end in new[] { line[0], line[line.Count - 1] })
            {
                var along = Math.Abs(end.X) <= Epsilon || Math.Abs(end.X - Size) <= Epsilon ? end.Z : end.X;
                Assert.InRange(along, least - Epsilon, Size - least + Epsilon);
            }
        });
    }

    // CA-03c
    [Fact]
    public void Channel_FirstAndLastStretch_IsStraightAndPerpendicular()
    {
        var length = Data.River.RiverStraightEdgeLengthM;

        Assert.All(All.Value, one =>
        {
            var line = one.Skeleton.Channel.Line;
            var alongX = OnBothEdges(line[0].X, line[line.Count - 1].X);
            foreach (var (end, from, to) in new[]
            {
                (0, 0.0, length),
                (line.Count - 1, line.Length - length, line.Length),
            })
            {
                for (var i = 0; i < line.Count; i++)
                {
                    if (line.ArcLengthAt(i) >= from && line.ArcLengthAt(i) <= to)
                    {
                        var aside = alongX ? line[i].Z - line[end].Z : line[i].X - line[end].X;
                        Assert.True(Math.Abs(aside) <= 1e-6, $"{one.Seed}: point {i} is {aside} m aside");
                    }
                }
            }
        });
    }

    // CA-03d
    [Fact]
    public void Channel_Length_StaysWithinTheMaximumSinuosity()
    {
        Assert.All(All.Value, one => Assert.True(
            Sinuosity(one.Skeleton.Channel.Line) <= Data.River.MaxSinuosity, one.Seed));
    }

    // CA-03d
    [Fact]
    public void Channel_MedianSinuosity_ShowsItsMeanders()
    {
        var sorted = All.Value.Select(one => Sinuosity(one.Skeleton.Channel.Line)).Order().ToList();

        Assert.True(sorted[sorted.Count / 2] >= 1.2, $"median {sorted[sorted.Count / 2]}");
    }

    // CA-03d: with little room to wind, the meanders flatten instead of breaking the limit.
    [Fact]
    public void Channel_WithALowMaximumSinuosity_StaysWithinIt()
    {
        var data = Data with { River = Data.River with { MaxSinuosity = 1.1 } };

        foreach (var seed in MapTestData.Seeds.Take(20))
        {
            Assert.True(Sinuosity(MapTestData.Draft(seed, data).Skeleton!.Channel.Line) <= 1.1, seed);
        }
    }

    // CA-03d: no two parts of the channel touch.
    [Trait("Category", "Slow")]
    [Fact]
    public void Channel_NeverTouchesItself()
    {
        const int window = 150;
        const double apartM = 12;
        const double touchM = 2 * PositionToleranceM;

        Assert.All(All.Value, one =>
        {
            var line = one.Skeleton.Channel.Line;
            for (var i = 0; i < line.Count; i++)
            {
                for (var j = i + 1; j < Math.Min(line.Count, i + window); j++)
                {
                    if (line.ArcLengthAt(j) - line.ArcLengthAt(i) > apartM)
                    {
                        Assert.True(Distance(line[i], line[j]) > touchM, $"{one.Seed}: {i} touches {j}");
                    }
                }
            }
        });
    }

    // CA-04a
    [Fact]
    public void Channel_EveryStep_DescendsAtLeastTheMinimumGradient()
    {
        Assert.All(All.Value, one => AssertDescends(one.Seed, one.Skeleton, Data.River.MinChannelGradient));
    }

    // CA-04b
    [Theory]
    [InlineData(0.0002)]
    [InlineData(0.005)]
    public void Channel_AtTheExtremeGradients_Descends(double gradient)
    {
        var data = Data with { River = Data.River with { MinChannelGradient = gradient } };

        foreach (var seed in MapTestData.Seeds.Take(20))
        {
            AssertDescends(seed, MapTestData.Draft(seed, data).Skeleton!, gradient);
        }
    }

    // No cell goes below zero: the exit leaves room for the pond and the meanders (V18).
    [Fact]
    public void Channel_Heights_LeaveRoomBelowAndFitInTheRelief()
    {
        var lowest = Math.Max(
            Data.Landforms.PondDepthM,
            Data.Landforms.MeanderDepthM - Data.Valley.FloodplainHeightAboveChannelM);

        Assert.All(All.Value, one =>
        {
            var last = one.Skeleton.Channel.Line.Count - 1;
            Assert.Equal(lowest, one.Skeleton.ChannelElevationAt(last), 6);
            Assert.True(one.Skeleton.ChannelElevationAt(0) <= Data.River.MaxHeightM, one.Seed);
        });
    }

    // ADR-0009 D2: smooth axis, and the start curve is at its closest point to the centre.
    [Fact]
    public void Axis_Curvature_IsGentleAndTightestAtTheStartCurve()
    {
        var shape = Data.TechnicalShape;

        Assert.All(All.Value, one =>
        {
            var line = one.Skeleton.Axis.Line;
            var closest = Enumerable.Range(0, line.Count).MinBy(i => Distance(line[i], Centre));

            // "At the vertex" (CA-05e): the neighbouring samples, as the bend is only that tight there.
            var atVertex = RadiusAt(line, closest, 1);
            Assert.True(atVertex <= shape.MaxStartCurveRadiusM * 1.02, $"{one.Seed}: radius {atVertex} m");
            for (var i = 25; i < line.Count - 25; i++)
            {
                Assert.True(RadiusAt(line, i, 25) >= shape.MinCurveRadiusM * 0.99, $"{one.Seed}: point {i}");
            }

            Assert.InRange(Math.Abs(line.ArcLengthAt(closest) - one.Skeleton.Axis.ApexAbscissa), 0, 60);
        });
    }

    // ADR-0009 D2: the channel stays inside the dry bed, and runs on the axis at the start curve.
    [Fact]
    public void Channel_StaysInsideTheDryBedAndOnTheAxisAtTheStartCurve()
    {
        var room = (Data.Valley.DryBedWidthM / 2) - (Data.River.ChannelWidthM / 2)
            - MapTestData.BankFlatWidthM - Data.TechnicalShape.ChannelMarginM;
        var apexHalf = Data.TechnicalShape.ChannelStraightApexLengthM / 2;

        Assert.All(All.Value, one =>
        {
            var (axis, channel) = (one.Skeleton.Axis, one.Skeleton.Channel);
            for (var i = 0; i < channel.Line.Count; i++)
            {
                var abscissa = channel.ValleyAbscissaAt(i);
                var aside = Distance(channel.Line[i], axis.PointAt(abscissa));

                Assert.True(aside <= room + 1e-6, $"{one.Seed}: point {i} is {aside} m from the axis");
                if (Math.Abs(abscissa - axis.ApexAbscissa) < apexHalf)
                {
                    Assert.True(aside <= 1e-6, $"{one.Seed}: point {i} leaves the axis at the start curve");
                }
            }
        });
    }

    // Determinism: same seed, same polylines; another seed, others.
    [Fact]
    public void Skeleton_TheSameSeed_GivesTheSamePolylines()
    {
        var one = MapTestData.Draft("valle-1").Skeleton!;
        var again = MapTestData.Draft("valle-1").Skeleton!;
        var other = MapTestData.Draft("valle-2").Skeleton!;

        Assert.Equal(Points(one.Axis.Line), Points(again.Axis.Line));
        Assert.Equal(Points(one.Channel.Line), Points(again.Channel.Line));
        Assert.Equal(one.ChannelElevationAt(0), again.ChannelElevationAt(0));
        Assert.NotEqual(Points(one.Channel.Line), Points(other.Channel.Line));
    }

    private static MapPoint Centre => new(Size / 2, Size / 2);

    private static bool OnBothEdges(double entry, double exit) =>
        (Math.Abs(entry) <= Epsilon && Math.Abs(exit - Size) <= Epsilon)
        || (Math.Abs(entry - Size) <= Epsilon && Math.Abs(exit) <= Epsilon);

    private static void AssertDescends(string seed, MapSkeleton skeleton, double gradient)
    {
        var line = skeleton.Channel.Line;
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var most = skeleton.ChannelElevationAt(i) - (gradient * Distance(line[i], line[i + 1]));
            Assert.True(skeleton.ChannelElevationAt(i + 1) <= most + Epsilon, $"{seed}: step {i}");
        }
    }

    private static double Distance(MapPoint a, MapPoint b) =>
        Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Z - b.Z) * (a.Z - b.Z)));

    private static double DistanceToCentre(Polyline line)
    {
        var least = double.MaxValue;
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var (a, b) = (line[i], line[i + 1]);
            var (dx, dz) = (b.X - a.X, b.Z - a.Z);
            var along = (((Centre.X - a.X) * dx) + ((Centre.Z - a.Z) * dz)) / ((dx * dx) + (dz * dz));
            var t = Math.Clamp(along, 0, 1);
            least = Math.Min(least, Distance(Centre, new MapPoint(a.X + (t * dx), a.Z + (t * dz))));
        }

        return least;
    }

    private static double Sinuosity(Polyline line) => line.Length / Distance(line[0], line[line.Count - 1]);

    // Radius of the circle through the point and those some samples before and after it.
    private static double RadiusAt(Polyline line, int i, int samples)
    {
        var a = line[Math.Max(0, i - samples)];
        var b = line[i];
        var c = line[Math.Min(line.Count - 1, i + samples)];
        var cross = Math.Abs(((b.X - a.X) * (c.Z - b.Z)) - ((b.Z - a.Z) * (c.X - b.X)));
        return cross == 0 ? double.PositiveInfinity : Distance(a, b) * Distance(b, c) * Distance(a, c) / (2 * cross);
    }

    private static List<MapPoint> Points(Polyline line) =>
        [.. Enumerable.Range(0, line.Count).Select(i => line[i])];
}
