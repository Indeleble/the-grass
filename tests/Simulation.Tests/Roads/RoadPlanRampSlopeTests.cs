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

    private static readonly PlatformPlane Level = new(new(0, 0), 0, 0, 0);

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
    [Theory]
    [InlineData(4 * LimitRisePerCell, false)]
    [InlineData((4 * LimitRisePerCell) + 4, true)]
    public void TooSteep_AStraightRamp_IsSteepOnlyOverTheLimit(int profileTenthMm, bool steep)
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, Level), null);

        var faults = RoadPlanRamps.TooSteep(axis, [piece], new(RampMm, MaxRisePpm), _ => profileTenthMm).ToList();

        Assert.Equal(steep ? [(CutMm, CutMm + RampMm)] : [], faults);
    }

    // CA-H072-2: the ramp at the far end of a piece is checked the same way.
    [Fact]
    public void TooSteep_TheRampAtTheEndOfAPiece_IsAlongTheSection()
    {
        var axis = Straight.AsMemory();
        var piece = new RampedPiece(axis, null, new PlatformEnd(CutMm, Level));

        var faults = RoadPlanRamps.TooSteep(axis, [piece], new(RampMm, MaxRisePpm), _ => 30_000).ToList();

        Assert.Equal([(20_000L - CutMm - RampMm, 20_000L - CutMm)], faults);
    }

    // Revisión previa r544, m1 [PREGUNTA: aplicada la recomendada]: only the axis is read. A platform tilted 15°
    // across a piece along x, a road 4 m wide and a ramp of 8 m: the axis climbs 21 % (16 800 tenths), so it is
    // buildable, though the low edge, 5 359 tenths below the axis, climbs 27.7 %.
    [Fact]
    public void TooSteep_APlatformTiltedAcross_IsReadOnTheAxisOnly()
    {
        var axis = Straight.AsMemory();
        var tilted = new PlatformPlane(new(0, 0), 0, 0, MaxRisePpm);
        var piece = new RampedPiece(axis, new PlatformEnd(CutMm, tilted), null);

        var faults = RoadPlanRamps.TooSteep(axis, [piece], new(RampMm, MaxRisePpm), _ => 16_800).ToList();

        Assert.Empty(faults);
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
