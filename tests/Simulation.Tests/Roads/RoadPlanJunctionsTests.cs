using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Content;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 005: the junctions of a roads plan and their limits (roads rule 1; pruebas.md CA-94 and CA-95),
// and the crossings and overlaps between sections of the same plan that 004 left. The limits are those of
// data/logistics/roads/junctions.jsonc, cited by parameter.
public sealed class RoadPlanJunctionsTests
{
    private const int Path = 1_500;
    private const int Narrow = 3_000;
    private const int Wide = 4_000;
    private const int SpokeMm = 20_000;

    private static readonly Mm2 Centre = new(100_000, 100_000);

    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    // junction_min_angle_deg = 30, and junction_narrow_min_angle_deg = 20 up to narrow_road_max_width_m = 3.
    [Theory]
    [InlineData(Wide, 25, PlanPartClass.NotBuildable)]
    [InlineData(Wide, 35, PlanPartClass.Buildable)]
    [InlineData(Narrow, 15, PlanPartClass.NotBuildable)]
    [InlineData(Narrow, 25, PlanPartClass.Buildable)]
    public void Tee_WithABranchBelowTheMinimumAngle_IsNotBuildable(int widthMm, int angle, PlanPartClass expected)
    {
        var parts = Evaluate(new TestNetwork(), Spokes(widthMm, 0, 180, angle)).Parts;

        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        Assert.All(parts, part => Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.JunctionAngle)));
    }

    // An existing road keeps its branch at the node a plan joins.
    [Fact]
    public void PlanJoiningAnExistingNode_AtANarrowAngleToItsRoad_IsNotBuildable()
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), Centre, Wide);
        var plan = Plan(Section(Wide, Centre, new(80_000, 108_000)));

        var part = Assert.Single(Evaluate(network, plan).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.True(HasReason(part, RoadPlanReasons.JunctionAngle));
    }

    // max_junction_branches = 5.
    [Theory]
    [InlineData(5, PlanPartClass.Buildable)]
    [InlineData(6, PlanPartClass.NotBuildable)]
    public void Junction_WithMoreBranchesThanTheMaximum_IsNotBuildable(int branches, PlanPartClass expected)
    {
        var bearings = Enumerable.Range(0, branches).Select(i => i * 360 / branches).ToArray();

        var parts = Evaluate(new TestNetwork(), Spokes(Wide, bearings)).Parts;

        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        if (expected == PlanPartClass.NotBuildable)
        {
            Assert.All(parts, part => Assert.Equal(
                [branches, Rules.JunctionLimits.MaxBranches],
                part.Reasons.Single(reason => reason.Code == RoadPlanReasons.JunctionBranches).Parameters));
        }
    }

    // CA-94: the cases of prototypes/geometria-uniones, drawn as a plan.
    [Theory]
    [InlineData(Wide, Wide, "0,90,180")]
    [InlineData(Wide, Wide, "0,30,180")]
    [InlineData(Wide, Wide, "0,60,180,240")]
    [InlineData(Wide, Wide, "0,120,240")]
    [InlineData(Wide, 2_000, "0,90,180")]
    [InlineData(Wide, Wide, "0,72,144,216,288")]
    public void PrototypeCase_IsBuildable(int mainWidthMm, int spurWidthMm, string bearings)
    {
        var sections = bearings.Split(',').Select(int.Parse).Select((bearing, i) => Spoke(i < 2 ? mainWidthMm : spurWidthMm, bearing)).ToArray();

        AssertParts(new TestNetwork(), Plan(sections), PlanPartClass.Buildable);
    }

    // CA-94: the ring, four sections whose corners are bends.
    [Fact]
    public void Ring_IsBuildable()
    {
        Mm2[] corners = [new(80_000, 80_000), new(120_000, 80_000), new(120_000, 120_000), new(80_000, 120_000)];
        var sections = corners.Select((corner, i) => Section(Wide, corner, corners[(i + 1) % corners.Length])).ToArray();

        AssertParts(new TestNetwork(), Plan(sections), PlanPartClass.Buildable);
    }

    // CA-95: two crossings of 3 m roads closer than the fusion distance (9.2 m) are one junction of six
    // branches, over the maximum; 12 m apart they are two.
    [Theory]
    [InlineData(8_000, PlanPartClass.NotBuildable)]
    [InlineData(12_000, PlanPartClass.Buildable)]
    public void TwoCrossingsOfAnExistingRoad_CloserThanTheFusionDistance_AreOneJunction(int apartMm, PlanPartClass expected)
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), new(140_000, 100_000), Narrow);
        var plan = Plan(Crossing(Narrow, 100_000), Crossing(Narrow, 100_000 + apartMm));

        var parts = Evaluate(network, plan).Parts;

        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        Assert.All(parts, part => Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.JunctionBranches)));
    }

    // A new crossing fuses with an existing one nearby, which the plan does not touch.
    [Theory]
    [InlineData(6_000, PlanPartClass.NotBuildable)]
    [InlineData(12_000, PlanPartClass.Buildable)]
    public void NewCrossing_NearAnExistingOne_FusesWithIt(int apartMm, PlanPartClass expected)
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), Centre, Narrow);
        network.AddSection(Centre, new(140_000, 100_000), Narrow);
        network.AddSection(new(100_000, 80_000), Centre, Narrow);
        network.AddSection(Centre, new(100_000, 120_000), Narrow);

        var part = Assert.Single(Evaluate(network, Plan(Crossing(Narrow, 100_000 + apartMm))).Parts);

        Assert.Equal(expected, part.Class);
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.JunctionBranches));
    }

    // Debt of 004: two sections of the plan that cross share a new node there, an X.
    [Fact]
    public void TwoSectionsOfThePlan_ThatCross_ShareANewNodeAtTheCrossing()
    {
        var plan = Plan(
            Section(Path, new(80_000, 100_000), new(120_000, 100_000)),
            Section(Path, new(100_000, 80_000), new(100_000, 120_000)));

        var topology = RoadPlanTopology.Resolve(plan, new TestNetwork(), Rules);

        Assert.All(topology, section =>
        {
            Assert.Equal(3, section.Stops.Length);
            Assert.Equal(new RoadStop(RoadStopKind.NewNode, Centre, 0, null, false), section.Stops[1]);
        });
        AssertParts(new TestNetwork(), plan, PlanPartClass.Buildable);
    }

    // The crossing is the same point whichever section of the plan comes first.
    [Fact]
    public void CrossingInThePlan_DoesNotDependOnTheOrderOfItsSections()
    {
        var first = Section(Path, new(80_000, 80_001), new(120_003, 119_999));
        var second = Section(Path, new(80_002, 119_998), new(120_001, 80_003));

        var forwards = RoadPlanTopology.Resolve(Plan(first, second), new TestNetwork(), Rules);
        var backwards = RoadPlanTopology.Resolve(Plan(second, first), new TestNetwork(), Rules);

        Assert.Equal(forwards[0].Stops[1], forwards[1].Stops[1]);
        Assert.Equal(forwards[0].Stops[1], backwards[0].Stops[1]);
    }

    // Debt of 004: sections of the same plan that touch without a common node overlap (roads rules 1 and 5),
    // with the boundary of CA-05c: surfaces that just touch overlap.
    [Theory]
    [InlineData(3_000, PlanPartClass.NotBuildable)]
    [InlineData(3_001, PlanPartClass.Buildable)]
    public void TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap(int apartMm, PlanPartClass expected)
    {
        var plan = Plan(
            Section(Narrow, new(60_000, 100_000), new(140_000, 100_000)),
            Section(Narrow, new(60_000, 100_000 + apartMm), new(140_000, 100_000 + apartMm)));

        var parts = Evaluate(new TestNetwork(), plan).Parts;

        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        Assert.All(parts, part => Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.Overlap)));
    }

    [Fact]
    public void Evaluation_WithJunctions_IsTheSameTwice()
    {
        var plan = Plan(Crossing(Narrow, 100_000), Crossing(Narrow, 108_000), Spoke(Wide, 200));
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), new(140_000, 100_000), Narrow);

        Assert.True(Evaluate(network, plan).Fingerprint().Matches(Evaluate(network, plan).Fingerprint()));
    }

    // CA-H061-3 (no regression, TD-478): a branch in an arc, of 2 m on a 10 m chord, leaves a T along its first
    // sampled chord, both where the limits are checked and where the platform is drawn: the same junction comes out
    // of a node whose branch ends at that vertex as a line. That first chord is 0.69 m, shorter than the core of the
    // T, so today neither draws it and both give the same overlap (story 061, finding for the main session).
    [Fact]
    public void ArcBranchAtATee_IsCheckedAndDrawnAlongItsFirstChord()
    {
        var arc = new RoadPlanSection(
            new Stroke([new StrokePoint(Centre), new StrokePoint(new(100_000, 110_000))], [new Primitive(2_000)]), Path);
        var plan = Plan(Spoke(Path, 0), Spoke(Path, 180), arc);
        var graph = new RoadPlanGraph(plan, new TestNetwork(), Rules);
        var junction = Assert.Single(
            new PlanJunctionSet(new TestNetwork(), Rules, graph.Stops, graph.Edges).Junctions, junction => junction.BranchCount == 3);
        var firstChord = RoadPlanTopology.SampleAxis(arc.Stroke)[1];

        // Guard: the first chord is not the line from the node to the end of the arc.
        Assert.NotEqual(Centre.X, firstChord.X);

        var asLines = CompoundJunction.Merge(
            [new JunctionNode(junction.Id, Centre, [.. graph.Edges.Select((edge, i) => new JunctionBranch(
                CompoundJunction.ProvisionalId(i), edge.Section == 2 ? firstChord : edge.Axis.Span[^1], edge.WidthMm))])],
            Rules.JunctionShape,
            Rules.JunctionLimits).Single();

        Assert.Equal(asLines.Cause, junction.Cause);
        Assert.Equal(asLines.Pieces?.Vertices.ToArray(), junction.Pieces?.Vertices.ToArray());
    }

    private static PlanEvaluation Evaluate(TestNetwork network, RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new TestWorld(network), evaluation);
        return evaluation;
    }

    private static void AssertParts(TestNetwork network, RoadPlan plan, PlanPartClass expected)
    {
        var parts = Evaluate(network, plan).Parts;
        Assert.All(parts, part => Assert.Equal(expected, part.Class));
        Assert.All(parts, part => Assert.Empty(part.Reasons));
    }

    private static bool HasReason(PlanPart part, string code) => part.Reasons.Any(reason => reason.Code == code);

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlan Spokes(int widthMm, params int[] bearings) =>
        Plan([.. bearings.Select(bearing => Spoke(widthMm, bearing))]);

    // From the centre outwards, at a bearing in degrees anticlockwise from east.
    private static RoadPlanSection Spoke(int widthMm, int bearing)
    {
        var radians = bearing * Math.PI / 180;
        var end = new Mm2(
            Centre.X + (int)Math.Round(SpokeMm * Math.Cos(radians)),
            Centre.Z + (int)Math.Round(SpokeMm * Math.Sin(radians)));

        return Section(widthMm, Centre, end);
    }

    // North to south across the road along z = 100 m.
    private static RoadPlanSection Crossing(int widthMm, int x) => Section(widthMm, new(x, 80_000), new(x, 120_000));

    private static RoadPlanSection Section(int widthMm, Mm2 start, Mm2 end) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]), widthMm);

    private sealed class TestWorld(IRoadNetworkReader roads) : IWorldReaders
    {
        public IRoadNetworkReader Roads => roads;

        public ITerrainReader Terrain => TestTerrain.Flat;

        public IRoadEarthworksReader Earthworks { get; } = new TestEarthworks();
    }

    // Stands for the readers of the state, over a real network whose sections share the nodes at one place.
    private sealed class TestNetwork : IRoadNetworkReader
    {
        private const int Chunks = 4;
        private const int ChunkSideMm = 64_000;

        private readonly RoadNetwork _network = new(Chunks, Chunks, ChunkSideMm);
        private readonly Dictionary<Mm2, RoadNodeId> _nodes = [];
        private readonly RoadId _road;

        public TestNetwork() => _road = _network.AddRoad();

        public void AddSection(Mm2 start, Mm2 end, int widthMm)
        {
            var stroke = new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]);
            var id = _network.AddSection(new(
                _road, NodeAt(start), NodeAt(end), 0, widthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade, stroke));

            // A plan may only cut a road whose works are over (D78).
            _network.Transition(id, RoadSectionState.UnderConstruction);
            _network.Transition(id, RoadSectionState.Built);
        }

        public RoadNode Node(RoadNodeId id) => _network.Node(id);

        public RoadSection Section(RoadSectionId id) => _network.Section(id);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id) => RoadPlanTopology.SampleAxis(_network.Section(id).Stroke);

        // All of them, which the contract allows; the order is the only promise kept.
        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => _network.SectionIds;

        private RoadNodeId NodeAt(Mm2 position)
        {
            if (!_nodes.TryGetValue(position, out var id))
            {
                id = _network.AddNode(position, 0);
                _nodes[position] = id;
            }

            return id;
        }
    }
}

/// <summary>The rules of the evaluator with the junction limits of the base game data.</summary>
internal static class RoadRulesOfData
{
    // min_node_spacing_m of data/logistics/roads/limits.jsonc, and max_width_m of the dirt road.
    private const int MinNodeSpacingMm = 2_000;
    private const int MaxRoadWidthMm = 4_000;

    public static RoadPlanRules Rules { get; } = Load();

    private static RoadPlanRules Load()
    {
        var table = (IContentTable<RoadJunctionParameters>)DataFolderTests.LoadBaseGame().Tables[RoadJunctionBinding.Name];
        var junctions = table.Get(table.IdOf(RoadJunctionBinding.Name));

        return new(
            MaxRoadWidthMm,
            junctions.Shape,
            new JunctionLimits(junctions.Angles, junctions.MaxBranches, MinNodeSpacingMm, junctions.MinDistance),
            // smoothing_length_m, max_terrain_adjustment_m and junction_ramp_m, in millimetres.
            // Rises over 2 m at the resolution of the grid: 15° (dirt road) and a steeper type of 30°.
            new RoadElevationRules(8_000, 500, 8_000, [267_950, 577_350]),
            // min_curve_radius_m, min_width_m and max_width_m of the dirt road, for both types.
            [new(3_000, 1_500, MaxRoadWidthMm), new(3_000, 1_500, MaxRoadWidthMm)],
            // 0.5 h/m² (dirt road) and 1 h/m², in milliseconds.
            [new(1_800_000), new(3_600_000)]);
    }
}
