using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Geometry;

// Story herramientas-de-trazado 039: the kinks of a straight stroke rounded with the minimum radius (roads rule 2;
// pruebas.md I6 and CU-05). RoadRulesOfData: min_curve_radius_m = 3, geometric_tolerance_m = 0.001, junction angle
// 30° and 20° for roads up to 3 m wide.
public sealed class StraightStrokeTests
{
    private const int Wide = 4_000;
    private const int Narrow = 2_000;

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static StraightStrokeLimits Limits => new(
        new CurveLimits(Rules.Types[0].MinCurveRadiusMm, Rules.JunctionShape.ToleranceMm), Rules.JunctionLimits);

    private static int MinRadiusMm => Limits.Curve.MinRadiusMm;

    private static int ToleranceMm => Limits.Curve.ToleranceMm;

    // CA-H039-1 (I6, CU-05): the arc at the kink has the minimum radius, the ends stay and only the arc is adjusted.
    [Theory]
    [InlineData(90)]
    [InlineData(45)]
    public void Kink_GetsAnArcOfTheMinimumRadius_MarkedAsAdjusted(int turnDegrees)
    {
        var points = Turning(turnDegrees);

        var rounded = StraightStroke.Round(points, Wide, Limits)!;

        var stroke = rounded.Stroke;
        Assert.Equal(points[0], stroke.Points[0].Position);
        Assert.Equal(points[^1], stroke.Points[^1].Position);
        Assert.Equal(3, stroke.Primitives.Length);
        Assert.Equal([0, 1, 0], stroke.Primitives.ToArray().Select(primitive => primitive.SagittaMm != 0 ? 1 : 0));
        Assert.Equal([false, true, false], Enumerable.Range(0, 3).Select(rounded.IsAdjusted));
        var (start, end, sagitta) = (stroke.Points[1].Position, stroke.Points[2].Position, stroke.Primitives[1].SagittaMm);
        Assert.True(ArcRadius.IsAtLeast(start, end, sagitta, MinRadiusMm));
        Assert.InRange(Math.Abs(sagitta) - SagittaOfTheMinimumRadius(start, end), -ToleranceMm, ToleranceMm);
    }

    // CA-H039-6: the point of the click leaves the axis; the arc starts and ends on the two legs.
    [Fact]
    public void Kink_IsReplacedByTheStartAndEndOfItsArc()
    {
        var points = Turning(90);

        var stroke = StraightStroke.Round(points, Wide, Limits)!.Stroke;

        Assert.DoesNotContain(points[1], stroke.Points.ToArray().Select(point => point.Position));
        Assert.Equal(points[1].Z, stroke.Points[1].Position.Z);
        Assert.Equal(points[1].X, stroke.Points[2].Position.X);
    }

    // CA-H039-2: a point at the tolerance from the chord of its neighbours is aligned, and adds neither arc nor mark.
    [Fact]
    public void PointAtTheToleranceOffTheChord_IsAligned()
    {
        Mm2[] points = [new(80_000, 100_000), new(100_000, 100_000 + ToleranceMm), new(120_000, 100_000)];

        var rounded = StraightStroke.Round(points, Wide, Limits)!;

        Assert.Equal(StraightVertex.Aligned, StraightStroke.Classify(new(points[0], points[1], points[2]), Wide, Limits));
        AssertLeftAsDrawn(points, rounded);
    }

    // CA-H039-2 and previa r457 S1: at twice the tolerance the point is a kink when its legs are short (20 mm, a turn
    // of about 11°); with legs of 20 m it turns so little that the arc of the minimum radius would be a fraction of a
    // millimetre off it, so it needs no arc either.
    [Theory]
    [InlineData(20, true)]
    [InlineData(20_000, false)]
    public void PointAtTwiceTheTolerance_IsAKinkOnlyWhenItTurnsEnough(int legMm, bool isKink)
    {
        var kink = new Mm2(100_000, 100_000 + (2 * ToleranceMm));
        Mm2[] points = [new(kink.X - legMm, 100_000), kink, new(kink.X + legMm, 100_000)];

        var vertex = StraightStroke.Classify(new(points[0], points[1], points[2]), Wide, Limits);

        Assert.NotEqual(StraightVertex.Aligned, vertex);
        Assert.Equal(isKink, vertex == StraightVertex.Kink);
        if (!isKink)
        {
            AssertLeftAsDrawn(points, StraightStroke.Round(points, Wide, Limits)!);
        }
    }

    // Previa r457 S1: a hand click 26 cm off a straight road of 20 m legs turns 1.5°; the arc of 3 m would be 0.3 mm off
    // the kink, under the tolerance. No arc, no mark: never a line marked as adjusted.
    [Fact]
    public void GentleKink_IsLeftAsDrawn()
    {
        Mm2[] points = [new(0, 0), new(20_000, 0), new(39_993, 524)];

        AssertLeftAsDrawn(points, StraightStroke.Round(points, Wide, Limits)!);
    }

    private static void AssertLeftAsDrawn(Mm2[] points, FittedStroke rounded)
    {
        Assert.Equal(points, rounded.Stroke.Points.ToArray().Select(point => point.Position));
        Assert.DoesNotContain(true, Enumerable.Range(0, rounded.Stroke.Primitives.Length).Select(rounded.IsAdjusted));
    }

    // A point in line but beyond the next one turns the way back: it is no aligned point.
    [Fact]
    public void PointInLineThatTurnsBack_IsTooSharp()
    {
        var vertex = StraightStroke.Classify(new(new(80_000, 100_000), new(120_000, 100_000), new(100_000, 100_000)), Wide, Limits);

        Assert.Equal(StraightVertex.TooSharp, vertex);
    }

    // CA-H039-4 (CU-05): first the angle, then the room. 170° leaves 10° between the branches, never rounded; 150°
    // is the limit of 30° of a wide road, and 160° that of 20° of a narrow one.
    [Theory]
    [InlineData(170, Wide, false)]
    [InlineData(170, Narrow, false)]
    [InlineData(150, Wide, true)]
    [InlineData(155, Wide, false)]
    [InlineData(160, Narrow, true)]
    public void Kink_IsRoundedOnlyWhenItsBranchesAreAsWideAsAJunction(int turnDegrees, int widthMm, bool rounded)
    {
        var points = Turning(turnDegrees, legMm: 60_000);

        var stroke = StraightStroke.Round(points, widthMm, Limits)!;

        Assert.Equal(rounded, stroke.Stroke.Primitives.ToArray().Any(primitive => primitive.SagittaMm != 0));
        var expected = rounded ? StraightVertex.Kink : StraightVertex.TooSharp;
        Assert.Equal(expected, StraightStroke.Classify(new(points[0], points[1], points[2]), widthMm, Limits));
    }

    // CA-H039-3: a kink whose legs are shorter than the reach of its arc stays a kink.
    [Fact]
    public void KinkWithoutRoomForItsArc_IsLeftAsDrawn()
    {
        Mm2[] points = [new(100_000, 100_000), new(102_000, 100_000), new(102_000, 102_000)];

        var stroke = StraightStroke.Round(points, Wide, Limits)!.Stroke;

        Assert.Equal(points, stroke.Points.ToArray().Select(point => point.Position));
        Assert.All(stroke.Primitives.ToArray(), primitive => Assert.Equal(0, primitive.SagittaMm));
    }

    // CA-H039-3 and 8: two right turns are rounded exactly when the leg between them holds both reaches, and left
    // as drawn a millimetre short of that.
    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void TwoKinks_AreRoundedOnlyWhenTheirArcsDoNotOverlap(int offsetMm, bool rounded)
    {
        var reach = ReachOfARightTurn();
        Mm2[] points =
        [
            new(80_000, 100_000), new(100_000, 100_000), new(100_000, 100_000 + (2 * reach) + offsetMm),
            new(120_000, 100_000 + (2 * reach) + offsetMm),
        ];

        var stroke = StraightStroke.Round(points, Wide, Limits)!.Stroke;

        Assert.Equal(rounded ? 2 : 0, stroke.Primitives.ToArray().Count(primitive => primitive.SagittaMm != 0));
        if (!rounded)
        {
            Assert.Equal(points, stroke.Points.ToArray().Select(point => point.Position));
        }
    }

    [Fact]
    public void RepeatedPoints_AreOne()
    {
        Mm2[] points = [new(80_000, 100_000), new(80_000, 100_000), new(120_000, 100_000), new(120_000, 100_000)];

        var stroke = StraightStroke.Round(points, Wide, Limits)!.Stroke;

        Assert.Equal(2, stroke.Points.Length);
        Assert.Null(StraightStroke.Round([new(80_000, 100_000), new(80_000, 100_000)], Wide, Limits));
    }

    // The class of defect of story 038: strokes of 3 to 6 points on a small grid, with points in line ahead, turning
    // back exactly or short and a few millimetres apart. Rounding never throws, no arc is tighter than the minimum
    // and the network the rounded stroke leaves gives the pieces of its plan (I7).
    [Fact]
    public void GridStrokes_RoundWithoutThrowingWithinTheRadius_AndBuildAsPlanned()
    {
        var random = new Random(39);
        var crossingThemselves = 0;
        for (var trial = 0; trial < 400; trial++)
        {
            var points = GridStroke(random);
            var label = string.Join(" → ", points);
            var stroke = StraightStroke.Round(points, Wide, Limits)?.Stroke;
            Assert.True(stroke is not null, $"No stroke for {label}");

            for (var i = 0; i < stroke.Primitives.Length; i++)
            {
                Assert.True(
                    ArcRadius.IsAtLeast(stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm, MinRadiusMm),
                    $"Arc {i} under the radius for {label}");
            }

            var plan = RoadPlanPiecesTests.Plan(new RoadPlanSection(stroke, Wide));
            var network = new PieceTestNetwork();
            if (RoadPlanTopology.Resolve(plan, network, Rules).Single().Stops.Length > 2)
            {
                // A stroke that crosses itself has a node there (066): it is no section with two nodes.
                RoadPlanPiecesTests.AssertDrawsAndEvaluates(plan, label);
                crossingThemselves++;
                continue;
            }

            network.Add(Wide, RoadPlanTopology.SampleAxis(stroke));
            var planned = RoadPieces.CanonicalHash(ToleranceMm, [RoadPlanPiecesTests.Of(plan)]);
            var built = RoadPieces.CanonicalHash(ToleranceMm, [RoadPlanPieces.OfNetwork(network, network.All, Rules)]);
            Assert.True(planned == built, $"Plan and network differ for {label}");
        }

        Assert.InRange(crossingThemselves, RoadPlanPiecesTests.MinCrossingThemselves, RoadPlanPiecesTests.MaxCrossingThemselves);
    }

    internal static int ReachOfARightTurn()
    {
        var stroke = StraightStroke.Round(Turning(90), Wide, Limits)!.Stroke;

        return 100_000 - stroke.Points[1].Position.X;
    }

    // From (80; 100) east to (100; 100), then turning that many degrees to the right (towards +Z).
    internal static Mm2[] Turning(int turnDegrees, int legMm = 20_000)
    {
        var radians = turnDegrees * Math.PI / 180;
        var kink = new Mm2(100_000, 100_000);

        return
        [
            new(kink.X - legMm, kink.Z), kink,
            new(kink.X + (int)Math.Round(legMm * Math.Cos(radians)), kink.Z + (int)Math.Round(legMm * Math.Sin(radians))),
        ];
    }

    // The radius ± the tolerance of I6, measured as the tolerance is, a distance: how far the arc is from that of
    // the minimum radius over the same chord. A sagitta to the millimetre cannot keep the radius itself within a
    // millimetre (at 45°, half a millimetre of sagitta is about 6 mm of radius).
    private static double SagittaOfTheMinimumRadius(Mm2 start, Mm2 end)
    {
        var (x, z) = ((double)end.X - start.X, (double)end.Z - start.Z);
        var halfChordSquared = ((x * x) + (z * z)) / 4;

        return MinRadiusMm - Math.Sqrt(((double)MinRadiusMm * MinRadiusMm) - halfChordSquared);
    }

    // Points of a 5 × 5 grid of 10 m, one in four nudged by up to 3 mm, none equal to the one before and the ends
    // apart.
    private static Mm2[] GridStroke(Random random)
    {
        var points = new List<Mm2>();
        var count = random.Next(3, 7);
        while (points.Count < count)
        {
            var point = new Mm2(80_000 + (10_000 * random.Next(5)), 80_000 + (10_000 * random.Next(5)));
            if (random.Next(4) == 0)
            {
                point = new(point.X + random.Next(-3, 4), point.Z + random.Next(-3, 4));
            }

            if ((points.Count == 0 || points[^1] != point) && (points.Count < count - 1 || points[0] != point))
            {
                points.Add(point);
            }
        }

        return [.. points];
    }
}
