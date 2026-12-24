using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 033: the ramp of a junction is measured along the edge it is read on.
public sealed class JunctionMeasuresTests
{
    private const int CutMm = 1_000;
    private const int RampMm = 8_000;
    private const int RadiusMm = 3_000;
    private const int WidthMm = 4_000;

    // max_slope_deg = 15 of the dirt road: 21 440 tenths of a millimetre over a ramp of 8 m.
    private const int MaxRisePpm = 267_950;
    private const int AxisLimitTenthMm = 21_440;

    private static readonly PlatformPlane Level = new(new(0, 0), 0, 0, 0);

    private static readonly RampLimits Limits = new(RampMm, MaxRisePpm, WidthMm);

    // CA-H033-1: the inner edge of a curve of 3 m, 2 m beside the axis, is a third as long as the axis, so it
    // climbs three times as steeply: about 7 000 tenths is the most the ramp may climb, not the 21 440 of the axis.
    [Theory]
    [InlineData(1, 16_000, true)]
    [InlineData(-1, 16_000, true)]
    [InlineData(1, 8_000, true)]
    [InlineData(1, 6_500, false)]
    [InlineData(-1, 6_500, false)]
    public void TooSteep_ARampRoundATightCurve_IsMeasuredAlongItsInnerEdge(int turn, int profileTenthMm, bool steep)
    {
        var axis = HalfCircle(turn).AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // CA-H033-1: the axis of the same curve alone keeps within the limit.
    [Fact]
    public void TooSteep_TheAxisOfTheSameCurve_IsNotSteep()
    {
        var axis = HalfCircle(1).AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits with { WidthMm = 0 }, _ => 16_000);

        Assert.Empty(faults);
    }

    // CA-H033-3: an oblique straight road with vertices along it has both edges as long as its axis.
    [Theory]
    [InlineData(AxisLimitTenthMm, false)]
    [InlineData(AxisLimitTenthMm + 4, true)]
    public void TooSteep_AStraightRampOfSeveralChords_IsAsBefore(int profileTenthMm, bool steep)
    {
        var axis = new Mm2[] { new(0, 0), new(1_200, 900), new(4_000, 3_000), new(16_000, 12_000) }.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // A random plan of the cross tests: an axis that all but turns back on itself has no line beside it to measure,
    // and is still checked.
    [Fact]
    public void TooSteep_AnAxisThatTurnsBackOnItself_IsSteepAndDoesNotFail()
    {
        var axis = new Mm2[] { new(0, 0), new(10_000, 0), new(0, 1) }.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 16_000).ToList();

        Assert.Equal([(CutMm, CutMm + RampMm)], faults);
    }

    // A stroke of lines through every vertex of an axis.
    internal static Stroke Polyline(ReadOnlySpan<Mm2> axis)
    {
        var points = new StrokePoint[axis.Length];
        for (var i = 0; i < axis.Length; i++)
        {
            points[i] = new(axis[i]);
        }

        return new(points, new Primitive[axis.Length - 1]);
    }

    // Half a turn from the origin heading east, to one side or the other, in chords of 15°.
    private static Mm2[] HalfCircle(int turn) =>
        [.. Enumerable.Range(0, 13).Select(step => step * Math.PI / 12).Select(angle => new Mm2(
            (int)Math.Round(RadiusMm * Math.Sin(angle)),
            (int)Math.Round(turn * RadiusMm * (1 - Math.Cos(angle)))))];
}
