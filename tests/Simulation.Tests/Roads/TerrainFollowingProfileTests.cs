using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 006: the profile that follows the terrain (roads rule 3 and F2; pruebas.md CA-11, CA-12, CA-13a,
// CA-13b and CA-36b) and the platform of a junction on a slope (rule 1, U1). RoadRulesOfData: dirt road of 15°
// (type 0), smoothing_length_m = 8, max_terrain_adjustment_m = 0.5, junction_ramp_m = 8.
public sealed class TerrainFollowingProfileTests
{
    private const int Path = 1_500;
    private const int Road = 2_000;
    private const int SteepType = 1;
    private const int West = 80_000;
    private const int East = 120_000;
    private const int Z = 101_000;

    [Fact]
    public void Profile_IsSampledEveryQuarterOfTheNodeSpacing_AndSmoothedOverItsLength()
    {
        // A step of 0.8 m between the cell centres at 99 m and 101 m.
        var terrain = TestTerrain.Of((x, _) => x > 100_000 ? 8_000 : 0);

        var samples = TerrainFollowingProfile.Sample(terrain, [new(80_000, Z), new(120_000, Z)], 500, 8_000);

        Assert.Equal(81, samples.Count);
        Assert.All(samples.Select((sample, i) => (sample, i)), pair => Assert.Equal(pair.i * 500, pair.sample.DistanceMm));

        // Half way up the step the mean of a symmetric window is half the step; 6 m away it is the ground.
        Assert.Equal(4_000, samples[40].HeightTenthMm);
        Assert.Equal(0, samples[28].HeightTenthMm);
        Assert.Equal(8_000, samples[52].HeightTenthMm);

        // The window of 17 samples at 99 m: four of the ramp of the step and five of its top.
        Assert.Equal(3_059, samples[38].HeightTenthMm);
    }

    [Fact]
    public void ShortStep_SteeperThanTheRoad_IsSmoothedAway()
    {
        var terrain = TestTerrain.Of((x, _) => x > 100_000 ? 8_000 : 0);

        Assert.Equal(PlanPartClass.Buildable, Single(terrain, Straight(Road)).Class);
    }

    // CA-12: a linear ramp, which the smoothing does not change.
    [Theory]
    [InlineData(15.00, PlanPartClass.Buildable)]
    [InlineData(15.01, PlanPartClass.NotBuildable)]
    public void LinearRamp_IsBuildableUpToTheMaximumOfItsType(double degrees, PlanPartClass expected)
    {
        var terrain = TestTerrain.Of((x, _) => Rise(x, degrees));

        var part = Single(terrain, Straight(Road));

        Assert.Equal(expected, part.Class);
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.SlopeTooSteep));
    }

    [Fact]
    public void TheMaximumSlope_IsThatOfTheTypeOfTheSection()
    {
        var terrain = TestTerrain.Of((x, _) => Rise(x, 20));

        Assert.Equal(PlanPartClass.NotBuildable, Single(terrain, Straight(Road)).Class);
        Assert.Equal(PlanPartClass.Buildable, Single(terrain, Straight(Road, SteepType)).Class);
    }

    // CA-36b: a bank of 16° in the middle of a flat section; only that part is reported.
    [Theory]
    [InlineData(15, PlanPartClass.Buildable)]
    [InlineData(16, PlanPartClass.NotBuildable)]
    public void Bank_IsNotBuildableAboveTheMaximum_AndOnlyThatPartIsMarked(int degrees, PlanPartClass expected)
    {
        var terrain = TestTerrain.Of((x, _) => Rise(Math.Clamp(x, 91_000, 109_000) - 91_000, degrees));

        var part = Single(terrain, Straight(Road));

        Assert.Equal(expected, part.Class);
        if (expected == PlanPartClass.NotBuildable)
        {
            var reason = Assert.Single(part.Reasons);
            Assert.Equal(RoadPlanReasons.SlopeTooSteep, reason.Code);

            // From and to, in millimetres along the section, which starts at x = 80 m.
            Assert.InRange(reason.Parameters[0], 11_000, 20_000);
            Assert.InRange(reason.Parameters[1], 20_000, 29_000);
        }
    }

    // CA-11: along a contour line of a 20° slope the slope is zero and the flattening is half the width × tan 20°.
    [Theory]
    [InlineData(2_000, PlanPartClass.Buildable)]
    [InlineData(2_740, PlanPartClass.Buildable)]
    [InlineData(2_760, PlanPartClass.NotBuildable)]
    public void ContourLine_IsLimitedByItsLateralAdjustment(int widthMm, PlanPartClass expected)
    {
        var terrain = TestTerrain.Of((_, z) => Rise(z, 20));

        var part = Single(terrain, Straight(widthMm));

        Assert.Equal(expected, part.Class);
        Assert.False(HasReason(part, RoadPlanReasons.SlopeTooSteep));
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.TerrainAdjustment));
    }

    // CA-13a: buildable if and only if the largest cut or fill is within the adjustment. Gentle enough slopes.
    [Theory]
    [MemberData(nameof(Reliefs))]
    public void Section_IsBuildableOnlyWithinTheAdjustment(string name, int amplitude)
    {
        var terrain = TestTerrain.Of((x, _) => Relief(name, x, amplitude));
        var samples = TerrainFollowingProfile.Sample(terrain, [new(West, Z), new(East, Z)], 500, 8_000);
        var largest = samples.Max(sample => Math.Abs(sample.HeightTenthMm - Ground(name, West + (int)sample.DistanceMm, amplitude)));

        var part = Single(terrain, Straight(Road));

        Assert.Equal(largest > 5_000, HasReason(part, RoadPlanReasons.TerrainAdjustment));
    }

    public static TheoryData<string, int> Reliefs => new()
    {
        { "flat", 0 },
        { "slope", 0 },
        { "hill", 8_000 },
        { "hill", 40_000 },
        { "seed 1", 3_000 },
        { "seed 2", 30_000 },
        { "seed 3", 30_000 },
    };

    // CA-13b: a flat plain and a node that imposes its height.
    [Theory]
    [InlineData(5_000, PlanPartClass.Buildable)]
    [InlineData(7_500, PlanPartClass.NotBuildable)]
    public void ImposedNodeHeight_IsLimitedByTheAdjustment(int heightTenthMm, PlanPartClass expected)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(60_000, Z), heightTenthMm, new(West, Z), heightTenthMm, Road, RoadProfileMode.FixedGrade);

        // Anchored to the second node of that section.
        var stroke = new Stroke(
            [new StrokePoint(new(West, Z), new Anchor(AnchorKind.Node, 2)), new StrokePoint(new(East, Z))],
            [default(Primitive)]);

        var part = Single(TestTerrain.Flat, Plan(new RoadPlanSection(stroke, Road)), network);

        Assert.Equal(expected, part.Class);
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.TerrainAdjustment));
    }

    // A junction on a road that follows the terrain takes its profile, not the line between its two nodes.
    [Fact]
    public void JunctionOnARoadThatFollowsTheTerrain_TakesTheHeightOfItsProfile()
    {
        var terrain = TestTerrain.Of((x, _) => Math.Max(0, 30_000 - (Math.Abs(x - 101_000) * 3 / 2)));
        var network = new RoadTestNetwork();
        network.AddSection(new(60_000, Z), 0, new(140_000, Z), 0, Road, RoadProfileMode.FollowTerrain);
        var plan = Plan(Section(Road, new(101_000, Z), new(101_000, 130_000)));

        var part = Single(terrain, plan, network);

        Assert.False(HasReason(part, RoadPlanReasons.TerrainAdjustment));
    }

    // U1: on a slope of 27° the platform is no steeper than its type, and leaves the ground along the spur, although
    // every branch is buildable on its own. A type that allows the slope has its platform on the ground.
    [Theory]
    [InlineData(0, PlanPartClass.NotBuildable)]
    [InlineData(SteepType, PlanPartClass.Buildable)]
    public void PlatformOnASlope_IsNoSteeperThanTheType(int typeId, PlanPartClass expected)
    {
        var terrain = TestTerrain.Of((_, z) => Rise(z, 27));
        var centre = new Mm2(100_000, Z);
        var plan = Plan(
            Section(Path, centre, new(80_000, Z), typeId),
            Section(Path, centre, new(120_000, Z), typeId),
            Section(Path, centre, new(117_321, Z + 10_000), typeId));

        var parts = Evaluate(terrain, plan, new RoadTestNetwork()).Parts;

        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        Assert.All(parts, part => Assert.Equal(
            expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.TerrainAdjustment)));
    }

    // The platform of a steeper type that reaches a road already built is no steeper than that road allows.
    [Fact]
    public void PlatformOnAnExistingRoad_IsNoSteeperThanItsType()
    {
        var terrain = TestTerrain.Of((_, z) => Rise(z, 27));
        var centre = new Mm2(100_000, Z);
        var network = new RoadTestNetwork();
        network.AddSection(new(80_000, Z), Rise(Z, 27), centre, Rise(Z, 27), Path, RoadProfileMode.FollowTerrain);
        var plan = Plan(
            Section(Path, centre, new(120_000, Z), SteepType),
            Section(Path, centre, new(117_321, Z + 10_000), SteepType));

        var parts = Evaluate(terrain, plan, network).Parts;

        Assert.All(parts, part => Assert.True(HasReason(part, RoadPlanReasons.TerrainAdjustment)));
    }

    // Two hollows of 0.8 m under the platform of a crossroads, which no vertex of its outline sees.
    [Fact]
    public void HollowInsideAPlatform_CountsAgainstItsPlane()
    {
        var terrain = TestTerrain.Of((x, z) => z == Z && Math.Abs(x - 101_000) == 2_000 ? -8_000 : 0);
        var centre = new Mm2(101_000, Z);
        var plan = Plan(
            Section(4_000, centre, new(81_000, Z)),
            Section(4_000, centre, new(121_000, Z)),
            Section(4_000, centre, new(101_000, 81_000)),
            Section(4_000, centre, new(101_000, 121_000)));

        var parts = Evaluate(terrain, plan, new RoadTestNetwork()).Parts;

        Assert.All(parts, part => Assert.Contains(part.Reasons, reason =>
            reason.Code == RoadPlanReasons.TerrainAdjustment && reason.Parameters[0] == 0 && reason.Parameters[1] == 0));
    }

    [Fact]
    public void Evaluation_OnARelief_IsTheSameTwice()
    {
        var terrain = TestTerrain.Of((x, z) => Relief("seed 2", x, 30_000) + Rise(z, 10));

        var first = Evaluate(terrain, Straight(Road), new RoadTestNetwork());
        var second = Evaluate(terrain, Straight(Road), new RoadTestNetwork());

        Assert.True(first.Fingerprint().Matches(second.Fingerprint()));
    }

    private static int Rise(int alongMm, double degrees) =>
        (int)Math.Round(alongMm * 10 * Math.Tan(degrees * Math.PI / 180));

    // The height at a cell centre.
    private static int Relief(string name, int x, int amplitude) => name switch
    {
        "slope" => Rise(x, 10),
        "hill" => Math.Max(0, amplitude - (Math.Abs(x - 101_000) * amplitude / 12_000)),
        "flat" => 0,
        _ => (int)((((x / 2_000 * 2_654_435_761L) + (name[^1] * 40_503L)) % 1_009) * amplitude / 1_009),
    };

    // The ground between cell centres, which the grid interpolates.
    private static int Ground(string name, int x, int amplitude)
    {
        var west = ((x - 1_000) / 2_000 * 2_000) + 1_000;
        var part = (x - west) / 2_000.0;

        return (int)Math.Round((Relief(name, west, amplitude) * (1 - part)) + (Relief(name, west + 2_000, amplitude) * part));
    }

    private static PlanPart Single(ITerrainReader terrain, RoadPlan plan, RoadTestNetwork? network = null) =>
        Assert.Single(Evaluate(terrain, plan, network ?? new RoadTestNetwork()).Parts);

    private static PlanEvaluation Evaluate(ITerrainReader terrain, RoadPlan plan, RoadTestNetwork network)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(plan, new World(network, terrain), evaluation);
        return evaluation;
    }

    private static bool HasReason(PlanPart part, string code) => part.Reasons.Any(reason => reason.Code == code);

    private static RoadPlan Straight(int widthMm, int typeId = 0) =>
        Plan(Section(widthMm, new(West, Z), new(East, Z), typeId));

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Section(int widthMm, Mm2 start, Mm2 end, int typeId = 0) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), widthMm, typeId);

    private sealed class World(IRoadNetworkReader roads, ITerrainReader terrain) : IWorldReaders
    {
        public IRoadNetworkReader Roads => roads;

        public ITerrainReader Terrain => terrain;
    }

    private sealed class RoadTestNetwork : IRoadNetworkReader
    {
        private readonly RoadNetwork _network = new(4, 4, 64_000);
        private readonly RoadId _road;

        public RoadTestNetwork() => _road = _network.AddRoad();

        public void AddSection(Mm2 start, int startHeight, Mm2 end, int endHeight, int widthMm, RoadProfileMode profile)
        {
            var stroke = new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]);
            var from = _network.AddNode(start, startHeight);
            var to = _network.AddNode(end, endHeight);
            _network.AddSection(new(_road, from, to, 0, widthMm, RoadPlanMode.Straight, profile, stroke));
        }

        public RoadNode Node(RoadNodeId id) => _network.Node(id);

        public RoadSection Section(RoadSectionId id) => _network.Section(id);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id)
        {
            var points = _network.Section(id).Stroke.Points;

            return new[] { points[0].Position, points[^1].Position };
        }

        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => _network.SectionIds;
    }
}
