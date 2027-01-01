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
    // with the boundary of CA-05c: surfaces that just touch overlap. The belly of the arc touches the straight
    // one: ends that touch would join instead (story 074).
    [Theory]
    [InlineData(3_000, PlanPartClass.NotBuildable)]
    [InlineData(3_001, PlanPartClass.Buildable)]
    public void TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap(int apartMm, PlanPartClass expected)
    {
        var plan = Plan(
            Section(Narrow, new(60_000, 100_000), new(140_000, 100_000)),
            new(new Stroke(
                [new StrokePoint(new(60_000, 110_000 + apartMm)), new StrokePoint(new(140_000, 110_000 + apartMm))],
                [new Primitive(10_000)]), Narrow));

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

    // CA-H061-3 and CA-H070-3/4 (TD-478): a branch in an arc leaves a T along the arc itself, by its tangent, both
    // where the limits are checked and where the platform is drawn: the same junction comes out of a node whose
    // branch is that arc. The guard makes sure that a branch along its first chord would give another platform.
    [Fact]
    public void ArcBranchAtATee_IsCheckedAndDrawnAlongItsArc()
    {
        var arc = ArcFromTheCentre(new(100_000, 140_000), 100);
        var junction = TeeWith(arc, out var graph);
        var end = arc.Stroke.Points[^1].Position;

        var alongTheArc = TeeOfBranch(junction, graph, new(0, end, Path, 100));
        var alongTheFirstChord = TeeOfBranch(junction, graph, new(0, RoadPlanTopology.SampleAxis(arc.Stroke)[1], Path));

        Assert.NotNull(junction.Pieces);
        Assert.NotNull(alongTheArc.Pieces);
        Assert.NotEqual(alongTheArc.Pieces!.Vertices.ToArray(), alongTheFirstChord.Pieces?.Vertices.ToArray());

        Assert.Equal(alongTheArc.Cause, junction.Cause);
        AssertClose(alongTheArc.Pieces.Vertices.ToArray(), junction.Pieces!.Vertices.ToArray());
    }

    // CA-H070-1 (TD-478, found by story 061): with 2 m of sagitta on a 10 m chord the first chord is 0.69 m (2.5 m
    // on 40 m: 2.5 m), shorter than the core of the T; the T is buildable as it is with a straight branch.
    [Theory]
    [InlineData(10_000, 2_000)]
    [InlineData(40_000, 2_500)]
    public void ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_IsBuildable(int chordMm, int sagittaMm)
    {
        var branch = ArcFromTheCentre(new(100_000, 100_000 + chordMm), sagittaMm);
        var arc = TeeWith(branch, out _);

        Assert.Null(arc.Cause);
        Assert.NotNull(arc.Pieces);
        Assert.All(Evaluate(new TestNetwork(), Plan(Spoke(Path, 0), Spoke(Path, 180), branch)).Parts, part =>
        {
            Assert.Equal(PlanPartClass.Buildable, part.Class);
            Assert.False(HasReason(part, RoadPlanReasons.Overlap));
        });
    }

    // CA-H070-1 (previa r532, M1): a line that crosses an arc halfway along one of its chords puts the node where
    // the two chords cut, up to the sampling tolerance off the arc; the branches still run the whole of each part of
    // the arc, so the crossing is buildable.
    [Fact]
    public void LineCrossingAnArcBetweenItsVertices_GivesBranchesAlongTheWholeArc()
    {
        var (start, end) = (new Mm2(95_000, 100_000), new Mm2(105_000, 100_000));
        var arc = new RoadPlanSection(
            new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(2_000)]), Path);
        var plan = Plan(arc, Section(Path, new(100_380, 90_000), new(100_380, 110_000)));
        var graph = new RoadPlanGraph(plan, new TestNetwork(), Rules);

        var parts = graph.Edges.Where(edge => edge.Section == 0).ToArray();
        Assert.Equal(2, parts.Length);
        Assert.All(parts, part =>
        {
            var fromTheCrossing = part.Axis.ToArray();
            if (fromTheCrossing[0] == start || fromTheCrossing[0] == end)
            {
                Array.Reverse(fromTheCrossing);
            }

            var branch = AxisBranch.Of(0, fromTheCrossing, Path, new HashSet<Mm2>());
            Assert.Equal(fromTheCrossing[^1], branch.End);
        });
        Assert.All(Evaluate(new TestNetwork(), plan).Parts, part =>
        {
            Assert.Equal(PlanPartClass.Buildable, part.Class);
            Assert.False(HasReason(part, RoadPlanReasons.Overlap));
        });
    }

    // CA-H070-1: the strip of the branch starts where the platform cuts it: none of its corners lies under it.
    [Fact]
    public void ArcBranchAtATee_HasAStripThatStartsWhereThePlatformEnds()
    {
        var plan = Plan(Spoke(Path, 0), Spoke(Path, 180), ArcFromTheCentre(new(100_000, 110_000), 2_000));

        var pieces = RoadPlanPieces.Of(plan, new TestNetwork(), Rules);

        var platform = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Junction);
        var strip = Assert.Single(pieces.Pieces, piece => piece.Kind == RoadPieceKind.Strip && piece.Section == 2);
        var ring = platform.Contour.Select(index => pieces.Vertices[index]).ToArray();
        Assert.All(strip.Contour, index => Assert.False(IsInside(ring, pieces.Vertices[index])));
    }

    // CA-H070-2: a straight branch still leaves the T towards its end.
    [Fact]
    public void StraightBranchAtATee_IsCheckedAndDrawnTowardsItsEnd()
    {
        var straight = ArcFromTheCentre(new(100_000, 110_000), 0);
        var junction = TeeWith(straight, out var graph);

        var towardsTheEnd = TeeOfBranch(junction, graph, new(0, straight.Stroke.Points[^1].Position, Path));

        Assert.Null(junction.Cause);
        Assert.Equal(towardsTheEnd.Pieces?.Vertices.ToArray(), junction.Pieces?.Vertices.ToArray());
    }

    // The arc is rebuilt from the sampled vertices of the plan, each rounded to the millimetre.
    private static void AssertClose(Mm2[] expected, Mm2[] actual)
    {
        const int RoundingMm = 3;
        Assert.Equal(expected.Length, actual.Length);
        Assert.All(expected.Zip(actual), pair =>
        {
            Assert.InRange(pair.Second.X, pair.First.X - RoundingMm, pair.First.X + RoundingMm);
            Assert.InRange(pair.Second.Z, pair.First.Z - RoundingMm, pair.First.Z + RoundingMm);
        });
    }

    // Strictly inside, by the even-odd rule; a corner on the border it shares with the platform is not.
    private static bool IsInside(Mm2[] ring, Mm2 point)
    {
        if (ring.Contains(point))
        {
            return false;
        }

        var inside = false;
        for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
        {
            var (a, b) = (ring[i], ring[j]);
            if ((a.Z > point.Z) != (b.Z > point.Z)
                && point.X < a.X + ((double)(b.X - a.X) * (point.Z - a.Z) / (b.Z - a.Z)))
            {
                inside = !inside;
            }
        }

        return inside;
    }

    // CA-H036-1: with a geometric tolerance of 1 mm, a turn of 2 degrees is gentle for an arc of 3 m (up to 2.96)
    // and not for one of 12 m (up to 1.48). The two branches of a node may differ in type: the larger radius rules.
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(1, 1, false)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    public void CurveNodeOfThePlan_TakesTheMinimumRadiusOfItsTypes(int firstType, int secondType, bool isCurve)
    {
        var rules = WithASecondRadiusOf(12_000);
        var graph = new RoadPlanGraph(
            Plan(
                Section(Wide, West, Centre) with { TypeId = firstType },
                Section(Wide, Centre, TurnedTwoDegrees) with { TypeId = secondType }),
            new TestNetwork(),
            rules);

        var set = new PlanJunctionSet(new TestNetwork(), rules, graph.Stops, graph.Edges);

        var node = Assert.Single(set.Nodes, stop => set.PositionOf(stop) == Centre);
        Assert.Equal(isCurve, set.IsCurveNode(node));
    }

    // CA-H036-1: the same between two built roads, which a plan leaving the far end of one of them brings in.
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(1, 1, false)]
    [InlineData(0, 1, false)]
    public void CurveNodeOfTheNetwork_TakesTheMinimumRadiusOfItsTypes(int firstType, int secondType, bool isCurve)
    {
        var rules = WithASecondRadiusOf(12_000);
        var network = new TestNetwork();
        network.AddSection(West, Centre, Wide, firstType);
        network.AddSection(Centre, TurnedTwoDegrees, Wide, secondType);
        var graph = new RoadPlanGraph(Plan(Section(Wide, West, new(80_000, 120_000))), network, rules);

        var set = new PlanJunctionSet(network, rules, graph.Stops, graph.Edges);

        var node = Assert.Single(set.Nodes, stop => set.PositionOf(stop) == Centre);
        Assert.Equal(isCurve, set.IsCurveNode(node));
    }

    private static Mm2 West => new(Centre.X - SpokeMm, Centre.Z);

    // 20 m on from the centre, 2 degrees off the way east: 20 000 sin 2° = 698.
    private static Mm2 TurnedTwoDegrees => new(Centre.X + 19_988, Centre.Z + 698);

    private static RoadPlanRules WithASecondRadiusOf(int radiusMm) => new(
        Rules.MaxRoadWidthMm, Rules.JunctionShape, Rules.JunctionLimits, Rules.Elevation,
        [Rules.Types[0], Rules.Types[1] with { MinCurveRadiusMm = radiusMm }], Rules.SurfaceWorkPerM2);

    private static RoadPlanSection ArcFromTheCentre(Mm2 end, int sagittaMm) =>
        new(new Stroke([new StrokePoint(Centre), new StrokePoint(end)], [new Primitive(sagittaMm)]), Path);

    // The junction of two spokes east and west with the branch, as the plan evaluates it.
    private static CompoundJunction TeeWith(RoadPlanSection branch, out RoadPlanGraph graph)
    {
        graph = new RoadPlanGraph(Plan(Spoke(Path, 0), Spoke(Path, 180), branch), new TestNetwork(), Rules);
        return Assert.Single(
            new PlanJunctionSet(new TestNetwork(), Rules, graph.Stops, graph.Edges).Junctions, junction => junction.BranchCount == 3);
    }

    // The same T built by hand, with the given branch for section 2 and the spokes as lines to their ends.
    private static CompoundJunction TeeOfBranch(CompoundJunction junction, RoadPlanGraph graph, JunctionBranch branch) =>
        CompoundJunction.Merge(
            [new JunctionNode(junction.Id, Centre, [.. graph.Edges.Select((edge, i) => edge.Section == 2
                ? branch with { SegmentId = CompoundJunction.ProvisionalId(i) }
                : new JunctionBranch(CompoundJunction.ProvisionalId(i), edge.Axis.Span[^1], edge.WidthMm))])],
            Rules.JunctionShape,
            Rules.JunctionLimits).Single();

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

        public void AddSection(Mm2 start, Mm2 end, int widthMm, int typeId = 0)
        {
            var stroke = new Stroke([new StrokePoint(start), new StrokePoint(end)], [default(Primitive)]);
            var id = _network.AddSection(new(
                _road, NodeAt(start), NodeAt(end), typeId, widthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade, stroke));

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
