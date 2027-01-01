using System;
using System.Collections.Generic;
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
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, HalfCircleStroke(turn));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // CA-H033-1: the axis of the same curve alone keeps within the limit.
    [Fact]
    public void TooSteep_TheAxisOfTheSameCurve_IsNotSteep()
    {
        var axis = HalfCircle(1).AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, HalfCircleStroke(1));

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
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // A random plan of the cross tests: an axis that all but turns back on itself has no line beside it to measure,
    // and is still checked.
    [Fact]
    public void TooSteep_AnAxisThatTurnsBackOnItself_IsSteepAndDoesNotFail()
    {
        var axis = new Mm2[] { new(0, 0), new(10_000, 0), new(0, 1) }.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 16_000).ToList();

        Assert.Equal([(CutMm, CutMm + RampMm)], faults);
    }

    // Review of 033, finding 1: a ramp that lies wholly on a line is as long on its edges as on its axis, whatever
    // the arc that follows it does. 21 300 is 99.4 % of the limit.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TooSteep_ARampOnALineBeforeAnArc_IsMeasuredAlongTheLine(int turn)
    {
        var (axis, stroke) = LineArcLine(turn, lineMm: 9_000, arcChords: 6, afterMm: 0);
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, stroke);

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 21_300);

        Assert.Empty(faults);
    }

    // Review of 033, finding 1: a kink of 9 degrees at the far end of the ramp shortens its inner edge by the mitre
    // alone, 157 mm, not by one at each end. 20 800 is 97.0 % of the limit.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TooSteep_ARampOnALineBeforeAGentleKink_TakesTheTurnOfTheKinkAlone(int turn)
    {
        var axis = new Mm2[] { new(0, 0), new(9_000, 0), new(16_902, turn * 1_252) }.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 20_800);

        Assert.Empty(faults);
    }

    // Review of 033, finding 2: a platform and a profile on one tilted plane leave no step to climb, only the slope
    // of the plane, within the limit on both edges. The height of an edge is read where the edge is, which turns
    // evenly along each chord of the curve.
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void TooSteep_ACurveOnATiltedPlane_ReadsTheEdgeWhereItIs(int turn)
    {
        const double Heading = -0.15;
        const double RisePpm = 185_000;
        var plane = new PlatformPlane(
            new(0, 0),
            0,
            (int)Math.Round(RisePpm * Math.Cos(Heading)),
            (int)Math.Round(turn * RisePpm * Math.Sin(Heading)));
        var (axis, stroke) = LineArcLine(turn, lineMm: 2_000, arcChords: 9, afterMm: 8_000);
        var piece = new RampedPiece(axis, new PlatformEnd(3_000, plane), null, stroke);

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, along => plane.HeightAt(PointAt(axis.Span, along)));

        Assert.Empty(faults);
    }

    // A line east, an arc of 3 m to one side in chords of 15 degrees and, if any, a line on along its tangent.
    private static (ReadOnlyMemory<Mm2> Axis, Stroke Stroke) LineArcLine(int turn, int lineMm, int arcChords, int afterMm)
    {
        var total = arcChords * Math.PI / 12;
        var arc = Enumerable.Range(0, arcChords + 1).Select(step => step * Math.PI / 12).Select(angle => new Mm2(
            lineMm + (int)Math.Round(RadiusMm * Math.Sin(angle)),
            (int)Math.Round(turn * RadiusMm * (1 - Math.Cos(angle))))).ToArray();
        var sagitta = turn * (int)Math.Round(RadiusMm * (1 - Math.Cos(total / 2)));
        var points = new List<StrokePoint> { new(new(0, 0)), new(arc[0]), new(arc[^1]) };
        var primitives = new List<Primitive> { default, new(sagitta) };
        var axis = new List<Mm2> { new(0, 0) };
        axis.AddRange(arc);
        if (afterMm > 0)
        {
            var end = new Mm2(
                arc[^1].X + (int)Math.Round(afterMm * Math.Cos(total)),
                arc[^1].Z + (int)Math.Round(turn * afterMm * Math.Sin(total)));
            axis.Add(end);
            points.Add(new(end));
            primitives.Add(default);
        }

        return (axis.ToArray(), new(points.ToArray(), primitives.ToArray()));
    }

    private static Mm2 PointAt(ReadOnlySpan<Mm2> axis, long alongMm)
    {
        var travelled = 0.0;
        for (var i = 1; i < axis.Length; i++)
        {
            double x = axis[i].X - axis[i - 1].X, z = axis[i].Z - axis[i - 1].Z;
            var run = Math.Sqrt((x * x) + (z * z));
            if (alongMm <= travelled + run || i == axis.Length - 1)
            {
                var fraction = (alongMm - travelled) / run;

                return new(
                    (int)Math.Round(axis[i - 1].X + (x * fraction)), (int)Math.Round(axis[i - 1].Z + (z * fraction)));
            }

            travelled += run;
        }

        return axis[0];
    }

    private static Stroke HalfCircleStroke(int turn) => new(
        [new StrokePoint(new(0, 0)), new StrokePoint(new(0, turn * 2 * RadiusMm))], [new Primitive(turn * RadiusMm)]);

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
