using System;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 007: the fixed grade profile and the adjustment of heights (roads rules 1 and 4, F2 and F3;
// pruebas.md CA-03, CA-04 and CA-14 to CA-17). RoadRulesOfData: dirt road of 15° (type 0) and a type of 30°.
public sealed class FixedGradeProfileTests
{
    private const int Width = 2_000;
    private const int West = 40_000;
    private const int East = 90_000;
    private const int Z = 101_000;
    private const int TenMetres = 100_000;

    // 15° of the dirt road (RoadRulesOfData), in millionths: over 10 m, a tenth of it in tenths of a millimetre.
    private const int MaxRisePpm = 267_950;

    // CA-14: a uniform ramp from node to node, whatever the distance along the axis is measured on.
    [Fact]
    public void Ramp_HasTheSameSlopeAtEveryMetreBetweenItsNodes()
    {
        var profile = new FixedGradeProfile([new(0, 0), new(50_000, 40_000)]);
        var expected = Math.Atan(4.0 / 50) * 180 / Math.PI;

        for (var at = 0; at < 50_000; at += 1_000)
        {
            var rise = profile.HeightAt(at + 1_000) - profile.HeightAt(at);
            Assert.InRange(Math.Atan(rise / 10_000.0) * 180 / Math.PI, expected - 0.1, expected + 0.1);
        }
    }

    // CA-15: 4 m in 50 m are 4.57°, so a limit of 4.58° leaves the click and one of 4.56° lowers it.
    [Theory]
    [InlineData(4.58, PlanPartClass.Buildable)]
    [InlineData(4.56, PlanPartClass.Adjusted)]
    public void FourMetresInFifty_AreFourPointFiveSevenDegrees(double limit, PlanPartClass expected)
    {
        var part = Single(Step(40_000), Plan(Fixed(West, East, limit)));

        Assert.Equal(expected, part.Class);
    }

    // CA-16: a limit of 8° over 50 m leaves at most 7.03 m, up or down.
    [Theory]
    [InlineData(TenMetres, 70_270)]
    [InlineData(-TenMetres, -70_270)]
    public void PlayerLimit_AdjustsTheSecondNode_AndShowsBothHeights(int click, int adjusted)
    {
        var part = Single(Step(click), Plan(Fixed(West, East, 8)));

        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        AssertHeights(part, click, adjusted);
    }

    [Fact]
    public void PlayerLimit_LeavesASlopeWithinIt()
    {
        var part = Single(Step(50_000), Plan(Fixed(West, East, 8)));

        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
    }

    [Fact]
    public void LimitOfZero_LeavesTheSectionLevel()
    {
        var part = Single(Step(TenMetres), Plan(Fixed(West, East, 0)));

        AssertHeights(part, TenMetres, 0);
    }

    // CA-17: the smaller of the limit of the player and the maximum of the type, 15°, rules.
    [Theory]
    [InlineData(10, 88_163)]
    [InlineData(15.01, 133_975)]
    [InlineData(20, 133_975)]
    public void TheSmallerOfTheTypeAndThePlayerRules(double limit, int adjusted)
    {
        var part = Single(Step(200_000), Plan(Fixed(West, East, limit)));

        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        AssertHeights(part, 200_000, adjusted);
    }

    [Fact]
    public void WithoutALimit_ARampSteeperThanItsTypeIsNotBuildable()
    {
        var part = Single(Step(200_000), Plan(Fixed(West, East)));

        var reason = Assert.Single(part.Reasons);
        Assert.Equal(RoadPlanReasons.SlopeTooSteep, reason.Code);
        Assert.Equal([0, 50_000], reason.Parameters);
    }

    // Rule 4: the earthworks take the difference with the ground, which has no limit here.
    [Fact]
    public void TheGroundBetweenTheNodes_DoesNotLimitAFixedGrade()
    {
        var terrain = TestTerrain.Of((x, _) => x is > 55_000 and < 75_000 ? TenMetres : 0);

        Assert.Equal(PlanPartClass.Buildable, Single(terrain, Plan(Fixed(West, East))).Class);
    }

    // The distance of a ramp is that of its axis: an arc of 55.17 m over a chord of 50 m.
    [Fact]
    public void Curve_MeasuresTheRampAlongItsArc()
    {
        var stroke = new Stroke(
            [new StrokePoint(new(West, Z)), new StrokePoint(new(East, Z))], [new Primitive(10_000)]);
        var section = new RoadPlanSection(stroke, Width, 0, RoadProfileMode.FixedGrade, Ppm(8));

        var part = Single(Step(TenMetres), Plan(section));

        var adjusted = Assert.Single(part.Reasons).Parameters[1];
        Assert.InRange(adjusted, 77_000, 77_600);
    }

    // CA-03: the existing node is 1 m above the ground of the click.
    [Fact]
    public void ExistingNode_GivesItsHeight_AndTheBuiltRoadDoesNotChange()
    {
        var network = NetworkToTheEast(10_000);

        var part = Single(TestTerrain.Flat, Plan(Joining(West, 8)), network);

        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        AssertHeights(part, 0, 10_000);
        Assert.Equal(10_000, network.Node(new RoadNodeId(1)).HeightTenthMm);
    }

    // CA-04: 3 m up at 10 m are 16.7°.
    [Fact]
    public void ExistingNode_ThreeMetresUpInTen_IsNotBuildable()
    {
        var part = Single(TestTerrain.Flat, Plan(Joining(East - 10_000, null)), NetworkToTheEast(30_000));

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.SlopeTooSteep);
    }

    // CA-16b: the height of a junction rules over the limit, and the section is then not buildable.
    [Fact]
    public void JunctionAboveTheLimit_KeepsItsHeight_AndIsNotBuildable()
    {
        var part = Single(TestTerrain.Flat, Plan(Joining(West, 8)), NetworkToTheEast(TenMetres));

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.SlopeTooSteep);
        AssertHeights(part, 0, TenMetres);
    }

    // Rule 1: a written height rules over the limit, like that of a junction.
    [Fact]
    public void WrittenHeight_RulesOverTheLimit()
    {
        var stroke = new Stroke(
            [new StrokePoint(new(West, Z)), new StrokePoint(new(East, Z), default, TenMetres)], [default(Primitive)]);

        var part = Single(
            TestTerrain.Flat, Plan(new RoadPlanSection(stroke, Width, 0, RoadProfileMode.FixedGrade, Ppm(8))));

        var reason = Assert.Single(part.Reasons);
        Assert.Equal(RoadPlanReasons.SlopeTooSteep, reason.Code);
    }

    // Rule 1: no steps between sections; the next one starts from the adjusted node.
    [Fact]
    public void NextSectionOfThePlan_StartsFromTheAdjustedHeight()
    {
        var parts = Evaluate(Step(TenMetres), Plan(Fixed(West, East, 8), Fixed(East, 190_000))).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.Adjusted, part.Class));
        AssertHeights(parts[1], TenMetres, 70_270);
    }

    // Two sections of the plan that cross share the height of the node: here 2.5 m, half way up the first.
    [Fact]
    public void CrossingOfTwoSections_TakesTheHeightOfTheFirstDrawn()
    {
        var first = new Stroke(
            [new StrokePoint(new(West, Z), default, 0), new StrokePoint(new(East, Z), default, 50_000)],
            [default(Primitive)]);
        var across = new Stroke(
            [new StrokePoint(new(65_000, Z - 25_000)), new StrokePoint(new(65_000, Z + 25_000))],
            [default(Primitive)]);
        var plan = Plan(
            new RoadPlanSection(first, Width, 0, RoadProfileMode.FixedGrade),
            new RoadPlanSection(across, Width, 0, RoadProfileMode.FixedGrade, Ppm(3)));

        var parts = Evaluate(TestTerrain.Flat, plan).Parts;

        Assert.Equal(PlanPartClass.Buildable, parts[0].Class);
        Assert.Contains(parts[1].Reasons, reason => reason.Code == RoadPlanReasons.SlopeTooSteep);
    }

    // Rule 3: the limit of the player also bounds a section that follows the terrain.
    [Fact]
    public void PlayerLimit_AlsoBoundsASectionThatFollowsTheTerrain()
    {
        var terrain = TestTerrain.Of((x, _) => (int)Math.Round(x * 10 * Math.Tan(10 * Math.PI / 180)));
        var section = Fixed(West, East, 8) with { ProfileMode = RoadProfileMode.FollowTerrain };

        var part = Single(terrain, Plan(section));

        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.SlopeTooSteep);
    }

    // The platform of fixed grades is cut and filled by the earthworks: the adjustment of rule 3 is not theirs.
    // The third arm climbs with the platform, 15° up the slope over its 10 m across it, so that its ramp keeps to
    // the type (story 072): rising with the ground, 27°, it would be steeper.
    [Fact]
    public void PlatformOfFixedGrades_IsNotBoundByTheTerrainAdjustment()
    {
        var terrain = TestTerrain.Of((_, z) => (int)Math.Round(z * 10 * Math.Tan(27 * Math.PI / 180)));
        var centre = new Mm2(100_000, Z);
        var withThePlatform = (int)Math.Round(Z * 10 * Math.Tan(27 * Math.PI / 180)) + (MaxRisePpm / 10);
        var plan = Plan(
            Arm(centre, new(80_000, Z)),
            Arm(centre, new(120_000, Z)),
            Arm(centre, new(117_321, Z + 10_000), withThePlatform));

        var parts = Evaluate(terrain, plan).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
    }

    private static RoadPlanSection Arm(Mm2 from, Mm2 to, int? endHeightTenthMm = null) => new(
        new Stroke([new StrokePoint(from), new StrokePoint(to, default, endHeightTenthMm)], [default(Primitive)]),
        1_500, 0, RoadProfileMode.FixedGrade);

    // Flat at zero in the west half of the sections and at the height in the east one.
    private static ITerrainReader Step(int heightTenthMm) =>
        TestTerrain.Of((x, _) => x > 65_000 ? heightTenthMm : 0);

    private static int Ppm(double degrees) => (int)Math.Round(Math.Tan(degrees * Math.PI / 180) * 1_000_000);

    private static RoadPlanSection Fixed(int from, int to, double? limit = null) => new(
        new Stroke([new StrokePoint(new(from, Z)), new StrokePoint(new(to, Z))], [default(Primitive)]),
        Width, 0, RoadProfileMode.FixedGrade, limit is { } degrees ? Ppm(degrees) : null);

    // A road from 90 m to 140 m whose first node is the one with id 1.
    private static RoadTestNetwork NetworkToTheEast(int heightTenthMm)
    {
        var network = new RoadTestNetwork();
        network.AddSection(
            new(East, Z), heightTenthMm, new(140_000, Z), heightTenthMm, Width, RoadProfileMode.FixedGrade);

        return network;
    }

    private static RoadPlanSection Joining(int from, double? limit)
    {
        var stroke = new Stroke(
            [new StrokePoint(new(from, Z)), new StrokePoint(new(East, Z), new Anchor(AnchorKind.Node, 1))],
            [default(Primitive)]);

        return new(stroke, Width, 0, RoadProfileMode.FixedGrade, limit is { } degrees ? Ppm(degrees) : null);
    }

    private static void AssertHeights(PlanPart part, int original, int adjusted) => Assert.Equal(
        [original, adjusted],
        part.Reasons.Single(reason => reason.Code == RoadPlanReasons.AdjustedHeight).Parameters);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static PlanPart Single(ITerrainReader terrain, RoadPlan plan, RoadTestNetwork? network = null) =>
        Assert.Single(Evaluate(terrain, plan, network).Parts);

    private static PlanEvaluation Evaluate(ITerrainReader terrain, RoadPlan plan, RoadTestNetwork? network = null)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(
            plan, new RoadTestWorld(network ?? new RoadTestNetwork(), terrain), evaluation);

        return evaluation;
    }
}
