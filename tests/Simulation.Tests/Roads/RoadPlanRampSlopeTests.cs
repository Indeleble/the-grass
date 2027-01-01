using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 072: the ramp of a junction is no steeper than the type allows.
public sealed class RoadPlanRampSlopeTests
{
    private const int Centre = 101_000;
    private const int SpokeMm = 12_000;
    private const int CutMm = 3_000;
    private const int RampMm = 8_000;

    // max_slope_deg = 15 of the dirt road, as RoadRulesOfData gives it.
    private const int MaxRisePpm = 267_950;

    // 15° over a cell of 2 m is 5 359 tenths of a millimetre; one more is the rounding of the levels.
    private const int LimitRisePerCell = 5_360;

    private static readonly Mm2[] Straight = [new(0, 0), new(20_000, 0)];

    // The road of the evaluator tests is 4 m wide.
    private const int WidthMm = 4_000;

    // A platform tilted 15° across lies this much lower at an edge 2 m from the axis: 267 950 ppm of 2 000 mm.
    private const int TiltAcrossHalfWidthTenthMm = 5_359;

    private static readonly PlatformPlane Level = new(new(0, 0), 0, 0, 0);

    private static readonly PlatformPlane TiltedAcross = new(new(0, 0), 0, 0, MaxRisePpm);

    private static readonly RampLimits Limits = new(RampMm, MaxRisePpm, WidthMm);

    // CA-H072-1: a valley h = k d² along x, k = 11 ‰/m. The ground is never steeper than 15° under the spokes
    // (26.4 % at their end) and the profiles keep within it, but the ramps from the level platform at the bottom
    // climb 37 % (probe of the story: 7 407 tenths over the last cell). The section across, along z, lies on the
    // level bottom and keeps being buildable.
    [Fact]
    public void Evaluate_ARampSteeperThanTheType_IsNotBuildable()
    {
        var parts = Evaluate(Valley(11)).Parts;

        Assert.Equal(PlanPartClass.NotBuildable, parts[0].Class);
        Assert.Equal(
            [(0, 8_000), (16_000, 24_000)],
            parts[0].Reasons.Where(reason => reason.Code == RoadPlanReasons.RampTooSteep)
                .Select(reason => (reason.Parameters[0], reason.Parameters[1])));
        Assert.Equal(PlanPartClass.Buildable, parts[1].Class);
        Assert.Empty(parts[1].Reasons);
    }

    // CA-H072-2: k = 6 ‰/m climbs at most 20 % on the ramps (probe: 4 040 tenths over a cell).
    [Fact]
    public void Evaluate_ARampWithinTheType_IsStillBuildable()
    {
        var parts = Evaluate(Valley(6)).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
        Assert.All(parts, part => Assert.Empty(part.Reasons));
    }

    // CA-H072-2, the frontier: a level platform and a level profile 4 cells' rise above it make a straight ramp.
    // CA-H073-3: with no tilt across, the edges climb as the axis does, so the frontier is the same.
    [Theory]
    [InlineData(4 * LimitRisePerCell, false)]
    [InlineData((4 * LimitRisePerCell) + 4, true)]
    public void TooSteep_AStraightRamp_IsSteepOnlyOverTheLimit(int profileTenthMm, bool steep)
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // CA-H072-2: the ramp at the far end of a piece is checked the same way.
    [Fact]
    public void TooSteep_TheRampAtTheEndOfAPiece_IsAlongTheSection()
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, null, new PlatformEnd(CutMm, Level), JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 30_000).ToList();

        Assert.Equal([(20_000L - CutMm - RampMm, 20_000L - CutMm)], faults);
    }

    // CA-H073-1 (decision of the user on the [PREGUNTA] of story 072): the edges are read too. A platform tilted
    // 15° across a piece along x, a road 4 m wide and a ramp of 8 m: the axis climbs 21 % (16 800 tenths), but the
    // low edge, 5 359 tenths below the axis, climbs 27.7 %.
    [Fact]
    public void TooSteep_APlatformTiltedAcross_IsReadOnItsEdgesToo()
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, TiltedAcross), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => 16_800).ToList();

        Assert.Equal([(CutMm, CutMm + RampMm)], faults);
    }

    // CA-H073-2, the frontier on the edge: the low edge lies 5 359 tenths below the axis, so it climbs 4 cells'
    // limit when the profile is that much less above the platform; the axis keeps well within.
    [Theory]
    [InlineData((4 * LimitRisePerCell) - TiltAcrossHalfWidthTenthMm, false)]
    [InlineData((4 * LimitRisePerCell) - TiltAcrossHalfWidthTenthMm + 4, true)]
    public void TooSteep_TheLowEdgeOfATiltedPlatform_IsSteepOnlyOverTheLimit(int profileTenthMm, bool steep)
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, TiltedAcross), null, JunctionMeasuresTests.Polyline(axis.Span));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // CA-H073-3: a platform tilted only along the piece leaves its edges as high as its axis, so a road 4 m wide
    // gives what the axis alone gave in story 072 (a width of nothing), on both sides of the limit.
    [Theory]
    [InlineData(0)]
    [InlineData(12_000)]
    [InlineData(21_440)]
    [InlineData(21_444)]
    [InlineData(25_000)]
    [InlineData(-25_000)]
    public void TooSteep_APlatformTiltedAlong_GivesWhatTheAxisAloneGave(int profileTenthMm)
    {
        var axis = Straight.AsMemory();
        var tiltedAlong = new PlatformPlane(new(0, 0), 0, MaxRisePpm / 2, 0);
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, tiltedAlong), null, JunctionMeasuresTests.Polyline(axis.Span));

        var onTheAxis = RoadPlanRamps.TooSteep(axis, [piece], Limits with { WidthMm = 0 }, _ => profileTenthMm);
        var onTheEdges = RoadPlanRamps.TooSteep(axis, [piece], Limits, _ => profileTenthMm);

        Assert.Equal(onTheAxis.ToList(), onTheEdges.ToList());
    }

    private static RoadTestWorld Valley(int kPerMille) => new(
        new RoadTestNetwork(),
        TestTerrain.Of((x, _) => (int)((long)kPerMille * (x - Centre) * (x - Centre) / 100_000)));

    private static PlanEvaluation Evaluate(RoadTestWorld world)
    {
        var plan = new RoadPlan([
            Section(new(Centre - SpokeMm, Centre), new(Centre + SpokeMm, Centre)),
            Section(new(Centre, Centre - SpokeMm), new(Centre, Centre + SpokeMm)),
        ]);
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(plan, world, evaluation);

        return evaluation;
    }

    private static RoadPlanSection Section(Mm2 start, Mm2 end) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), 4_000)
        {
            ProfileMode = RoadProfileMode.FollowTerrain,
        };
}
