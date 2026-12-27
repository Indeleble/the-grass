using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Tests.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 068b: how the arcs of two kinks in a row with no room share the leg between them (rule 11
// of the tool, «Dos quiebros muy juntos»).
public sealed class TightStraightStrokeTests
{
    private const int Width = 2_000;

    private static StraightStrokeLimits Limits => TightKinksTests.Limits;

    // CA-H068b-1.
    [Fact]
    public void TwoKinksWithoutRoom_ShareTheLegWithArcsOfOneRadius()
    {
        var points = TightKinksTests.Smallest;

        var rounded = StraightStroke.Round(points, Width, Limits)!;

        var stroke = rounded.Stroke;
        Assert.Equal(points[0], stroke.Points[0].Position);
        Assert.Equal(points[^1], stroke.Points[^1].Position);

        // The arcs meet on the shared leg: no line between them, and no overlap.
        Assert.Equal([false, true, true, false], stroke.Primitives.ToArray().Select(primitive => primitive.SagittaMm != 0));
        Assert.Equal([false, true, true, false], Enumerable.Range(0, 4).Select(rounded.IsAdjusted));
        Assert.InRange(DistanceToTheLine(stroke.Points[2].Position, points[1], points[2]), 0, 1);

        var (first, second) = (stroke.Primitives[1].SagittaMm, stroke.Primitives[2].SagittaMm);
        Assert.True(first * second < 0);
        Assert.InRange(Math.Abs(first) - Math.Abs(second), -1, 1);
        Assert.All([1, 2], i => Assert.False(ArcRadius.IsAtLeast(
            stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, Limits.Curve.MinRadiusMm)));
        AssertTangent(stroke, "smallest");
    }

    // Two kinks that turn the same way and whose arcs of the minimum radius just meet, as the halves of one arc would, keep
    // that radius.
    [Fact]
    public void KinksWithJustTheRoomOfTheirArcs_KeepTheMinimumRadius()
    {
        var minRadiusMm = Limits.Curve.MinRadiusMm;
        var meeting = 0;
        for (var turn = 10; turn <= 120; turn++)
        {
            var reach = (int)(minRadiusMm * Math.Tan(turn * Math.PI / 360));
            for (var more = 0; more < 12; more++)
            {
                var (before, first) = (new Mm2(80_000, 100_000), new Mm2(100_000, 100_000));
                var second = Towards(first, turn, (2 * reach) + more);
                var after = Towards(second, 2 * turn, 40_000);
                if (Fillet.Round(before, first, second, minRadiusMm)?.Arc.End is not { } end
                    || Fillet.Round(first, second, after, minRadiusMm)?.Start != end)
                {
                    continue;
                }

                meeting++;
                var stroke = StraightStroke.Round([before, first, second, after], Width, Limits)!.Stroke;
                Assert.All(Enumerable.Range(0, stroke.Primitives.Length), i => Assert.True(ArcRadius.IsAtLeast(
                    stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, minRadiusMm), $"{turn}°, {more} mm"));
            }
        }

        Assert.True(meeting > 0);
    }

    private static Mm2 Towards(Mm2 from, double degrees, int distanceMm) => new(
        from.X + (int)Math.Round(distanceMm * Math.Cos(degrees * Math.PI / 180)),
        from.Z + (int)Math.Round(distanceMm * Math.Sin(degrees * Math.PI / 180)));

    // Preguntas abiertas, 22: each takes of the leg in proportion to what it would take with the minimum radius.
    [Fact]
    public void TwoUnevenKinks_HaveTheSameRadius()
    {
        // 90° and then 45°, 3 m apart: tan 45° + tan 22.5° = 1.414 21, so 2 121 mm of radius each.
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 103_000), new(120_000, 123_000)];

        var stroke = StraightStroke.Round(points, Width, Limits)!.Stroke;

        Assert.Equal(new Mm2(100_000 - 2_121, 100_000), stroke.Points[1].Position);
        Assert.Equal(new Mm2(100_000, 100_000 + 2_121), stroke.Points[2].Position);
    }

    // Preguntas abiertas, 22: of three, each takes the lesser of the radii of its two sides.
    [Fact]
    public void KinkBetweenTwoOthers_TakesTheLesserRadiusOfItsSides()
    {
        // Right turns 3 m and 5 m apart: 1.5 m, 1.5 m and 2.5 m.
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 103_000), new(105_000, 103_000), new(105_000, 130_000)];

        var stroke = StraightStroke.Round(points, Width, Limits)!.Stroke;

        Mm2[] expected =
        [
            points[0], new(98_500, 100_000), new(100_000, 101_500), new(101_500, 103_000), new(102_500, 103_000), new(105_000, 105_500), points[^1],
        ];
        Assert.Equal(expected, stroke.Points.ToArray().Select(point => point.Position));
    }

    // CA-H068b-4: with a leg of a millimetre there is no arc, and the clicks stay.
    [Fact]
    public void KinksTooCloseForAnyArc_AreLeftAsDrawn()
    {
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_001), new(120_000, 100_001)];

        var stroke = StraightStroke.Round(points, Width, Limits)!.Stroke;

        Assert.Equal(points, stroke.Points.ToArray().Select(point => point.Position));
    }

    // CA-H068b-5: a side that no other kink shares still needs the room of the minimum radius.
    [Fact]
    public void KinkWithoutRoomOnASideItDoesNotShare_IsLeftAsDrawn()
    {
        Mm2[] points = [new(98_000, 100_000), new(100_000, 100_000), new(100_000, 104_000), new(120_000, 104_000)];

        var stroke = StraightStroke.Round(points, Width, Limits)!.Stroke;

        Assert.Contains(points[1], stroke.Points.ToArray().Select(point => point.Position));
    }

    // Over the class: the arcs come in order, never turn back on a leg, are tangent to the lines, and are never a line
    // marked as adjusted.
    [Fact]
    public void KinksInARow_HaveTheirArcsInOrderAndTangent()
    {
        var random = new Random(681);
        for (var trial = 0; trial < 20_000; trial++)
        {
            var (points, label) = TightKinksTests.RandomRow(random, trial);

            var rounded = StraightStroke.Round(points, Width, Limits)!;

            for (var i = 0; i < rounded.Stroke.Primitives.Length; i++)
            {
                Assert.True(!rounded.IsAdjusted(i) || rounded.Stroke.Primitives[i].SagittaMm != 0, $"Line {i} adjusted: {label}");
            }

            AssertTangent(rounded.Stroke, label);
        }
    }

    // Wherever an arc meets a line or another arc within the tolerance of the evaluator (story 084).
    private static void AssertTangent(Stroke stroke, string label)
    {
        for (var i = 0; i + 1 < stroke.Primitives.Length; i++)
        {
            var (one, other) = (stroke.Primitives[i].SagittaMm, stroke.Primitives[i + 1].SagittaMm);
            if (one == 0 && other == 0)
            {
                continue;
            }

            var (from, joint, to) = (stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Points[i + 2].Position);
            Assert.True(
                StraightStroke.AreTangent(new(from, joint, one), new(to, joint, -other), Limits.Curve), $"Joint {i + 1} of {stroke}: {label}");
        }
    }

    private static double DistanceToTheLine(Mm2 point, Mm2 from, Mm2 to)
    {
        var (x, z) = ((double)to.X - from.X, (double)to.Z - from.Z);

        return Math.Abs((x * (point.Z - from.Z)) - (z * (point.X - from.X))) / Math.Sqrt((x * x) + (z * z));
    }
}
