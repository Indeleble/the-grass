using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 004: nodes, crossings and overlaps of a roads plan (roads rules 1 and 5; pruebas.md CA-01,
// CA-02, CA-05, CA-05b, CA-05c, CA-05d and CA-18).
public sealed class RoadPlanTopologyTests
{
    private const int Path = 1_500;
    private const int Wide = 3_000;
    private const int Width = 4_000;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    // CA-01
    [Fact]
    public void Plan_CrossingASection_SharesAnXNodeWithIt()
    {
        var network = new TestNetwork();
        var crossed = network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 8_000, Path);

        var topology = Resolve(network, Straight(Path, new(100_000, 80_000), new(100_000, 120_000)));

        var stops = topology.Single().Stops;
        Assert.Equal([RoadStopKind.NewNode, RoadStopKind.OnSection, RoadStopKind.NewNode], stops.Select(s => s.Kind));
        Assert.Equal(new RoadStop(RoadStopKind.OnSection, new(100_000, 100_000), crossed.Value, 4_000, false), stops[1]);
        AssertParts(network, Straight(Path, new(100_000, 80_000), new(100_000, 120_000)), PlanPartClass.Buildable);
    }

    // CA-02
    [Fact]
    public void Plan_EndingOnASection_SharesATNodeWithTheHeightOfTheSectionThere()
    {
        var network = new TestNetwork();
        var joined = network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 8_000, Path);
        var plan = Straight(Path, new(100_000, 80_000), new(100_000, 100_000));

        var end = Resolve(network, plan).Single().Stops[^1];

        Assert.Equal(new RoadStop(RoadStopKind.OnSection, new(100_000, 100_000), joined.Value, 4_000, false), end);
        AssertParts(network, plan, PlanPartClass.Buildable);
    }

    // CA-05
    [Theory]
    [InlineData(1_999, PlanPartClass.NotBuildable)]
    [InlineData(2_000, PlanPartClass.Buildable)]
    public void NewNode_NearAnExistingOneWithoutJoiningIt_IsBuildableOnlyFromTheMinimumSpacing(
        int distanceMm, PlanPartClass expected)
    {
        var network = new TestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(140_000, 100_000), 0, Path);
        var plan = Straight(Path, new(100_000, 100_000 - distanceMm), new(100_000, 70_000));

        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(expected, part.Class);
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.NodeSpacing));
    }

    // CA-05b, first half
    [Fact]
    public void Stroke_PassingNearANode_IsMovedOntoItAndJoinsIt()
    {
        var network = new TestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(100_000, 60_000), 0, Path);
        var node = network.FirstNode;
        var plan = Straight(Path, new(60_000, 101_500), new(140_000, 101_500));

        var section = Resolve(network, plan).Single();
        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(new RoadStop(RoadStopKind.ExistingNode, new(100_000, 100_000), node.Value, 0, true), section.Stops[1]);
        Assert.Contains(new Mm2(100_000, 100_000), section.Axis);
        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        Assert.Equal([RoadPlanReasons.JoinedNode], part.Reasons.Select(reason => reason.Code));
        Assert.Equal([(int)node.Value], part.Reasons[0].Parameters);
    }

    // CA-05b, second half
    [Fact]
    public void JunctionOnASection_NearOneOfItsNodes_IsMadeAtThatNode()
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 0, Path);
        var plan = Straight(Path, new(61_500, 80_000), new(61_500, 100_000));

        var end = Resolve(network, plan).Single().Stops[^1];
        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(new RoadStop(RoadStopKind.ExistingNode, new(60_000, 100_000), network.FirstNode.Value, 0, true), end);
        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        Assert.Equal([RoadPlanReasons.JoinedNode], part.Reasons.Select(reason => reason.Code));
    }

    // CA-05c, reuse
    [Fact]
    public void Stroke_AlongARoadWithItsAxisCloserThanTheSpacing_ReusesIt()
    {
        var network = new TestNetwork();
        var road = network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 0, Path);

        var part = Evaluate(network, Straight(Path, new(80_000, 101_900), new(120_000, 101_900))).Parts.Single();

        Assert.Equal(PlanPartClass.Adjusted, part.Class);
        Assert.Equal([RoadPlanReasons.ReusedRoad], part.Reasons.Select(reason => reason.Code));
        Assert.Equal([(int)road.Value], part.Reasons[0].Parameters);
    }

    // CA-05c, overlap, with its boundary. The stroke goes past both ends of the road: an end that touches it would
    // join it since story 069 (tool rule 11, «Unión de extremos»).
    [Theory]
    [InlineData(3_000, PlanPartClass.NotBuildable)]
    [InlineData(3_001, PlanPartClass.Buildable)]
    public void Stroke_AlongARoadFurtherAway_OverlapsItWhileTheirSurfacesTouch(int axisDistanceMm, PlanPartClass expected)
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 0, Wide);
        var plan = Straight(Wide, new(40_000, 100_000 + axisDistanceMm), new(160_000, 100_000 + axisDistanceMm));

        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(expected, part.Class);
        Assert.Equal(expected == PlanPartClass.NotBuildable, HasReason(part, RoadPlanReasons.Overlap));
    }

    // CA-18. An end that touches a road joins it since story 069 (tool rule 11, «Unión de extremos»): here it is
    // the end of the road, 2.1 m from the side of the stroke, beyond the spacing and within both half widths.
    [Fact]
    public void Section_OverlappingAnotherWithoutCommonNodes_IsNotBuildable()
    {
        var network = new TestNetwork();
        var other = network.AddSection(new(100_000, 80_000), 0, new(100_000, 97_900), 0, Wide);

        var part = Evaluate(network, Straight(Path, new(60_000, 100_000), new(140_000, 100_000))).Parts.Single();

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal([RoadPlanReasons.Overlap], part.Reasons.Select(reason => reason.Code));
        Assert.Equal([(int)other.Value], part.Reasons[0].Parameters);
    }

    // CA-05d, two nodes
    [Fact]
    public void Ring_OfTwoNodes_IsNotBuildable()
    {
        var a = new Mm2(80_000, 100_000);
        var b = new Mm2(100_000, 100_000);
        var plan = Plan(Section(Path, a, b, 0), Section(Path, b, a, 8_000));

        var parts = Evaluate(new TestNetwork(), plan).Parts;

        Assert.All(parts, part => Assert.Equal(PlanPartClass.NotBuildable, part.Class));
        Assert.All(parts, part => Assert.True(HasReason(part, RoadPlanReasons.MinRing)));
    }

    // CA-05d, two nodes with one section already built
    [Fact]
    public void Ring_OfTwoNodesWithAnExistingSection_IsNotBuildable()
    {
        var network = new TestNetwork();
        network.AddSection(new(80_000, 100_000), 0, new(100_000, 100_000), 0, Path);
        var start = new StrokePoint(new(80_000, 100_000), new(AnchorKind.Node, network.FirstNode.Value));
        var end = new StrokePoint(new(100_000, 100_000), new(AnchorKind.Node, network.FirstNode.Value + 1));
        var plan = Plan(new RoadPlanSection(new Stroke([start, end], [new Primitive(8_000)]), Path));

        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal([RoadPlanReasons.MinRing], part.Reasons.Select(reason => reason.Code));
    }

    // CA-05d, two nodes on a section the plan splits: the section, once split, joins them already.
    [Theory]
    [InlineData("double crossing")]
    [InlineData("two anchored ends")]
    [InlineData("node and anchored end")]
    public void Ring_OfTwoNodesOnASectionThePlanSplits_IsNotBuildable(string shape)
    {
        var network = new TestNetwork();
        var split = network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 0, Path);
        var onSplit = new Anchor(AnchorKind.Segment, split.Value);
        var plan = shape switch
        {
            "double crossing" => Plan(new RoadPlanSection(
                new Stroke(
                    [new(new(75_000, 105_000)), new(new(85_000, 95_000)), new(new(115_000, 95_000)), new(new(125_000, 105_000))],
                    [default(Primitive), default(Primitive), default(Primitive)]),
                Path)),
            "two anchored ends" => Plan(new RoadPlanSection(
                new Stroke([new(new(80_000, 100_000), onSplit), new(new(120_000, 100_000), onSplit)], [new Primitive(8_000)]),
                Path)),
            _ => Plan(new RoadPlanSection(
                new Stroke(
                    [new(new(60_000, 100_000), new(AnchorKind.Node, network.FirstNode.Value)), new(new(100_000, 100_000), onSplit)],
                    [new Primitive(8_000)]),
                Path)),
        };

        var parts = Evaluate(network, plan).Parts.Single();

        Assert.Equal(PlanPartClass.NotBuildable, parts.Class);
        Assert.True(HasReason(parts, RoadPlanReasons.MinRing));
    }

    // CA-02 on a diagonal section: the stroke ends a millimetre past the axis, and the T is still one node.
    [Fact]
    public void Plan_EndingJustPastADiagonalSection_SharesASingleTNode()
    {
        var network = new TestNetwork();
        var joined = network.AddSection(new(60_000, 60_000), 0, new(140_000, 140_000), 0, Path);
        var end = new StrokePoint(new(100_000, 100_001), new(AnchorKind.Segment, joined.Value));
        var plan = Plan(new RoadPlanSection(
            new Stroke([new StrokePoint(new(100_000, 70_000)), end], [default(Primitive)]), Path));

        var stops = Resolve(network, plan).Single().Stops;

        Assert.Equal([RoadStopKind.NewNode, RoadStopKind.OnSection], stops.Select(stop => stop.Kind));
        AssertParts(network, plan, PlanPartClass.Buildable);
    }

    // CA-H057-3 with the review of 057 (M1): on a fixed grade C→A→B→F that ends where it first passed, a plan
    // joining it at (105;100) takes the height the split gives there, by the walked length of 50 m, not the 10 m
    // to where its end is first passed.
    [Fact]
    public void Plan_EndingOnAFixedGradeThatEndsWhereItFirstPassed_TakesTheHeightOfTheWalkedLength()
    {
        var network = new TestNetwork();
        Mm2[] axis = [new(80_000, 100_000), new(100_000, 100_000), new(110_000, 100_000), new(90_000, 100_000)];
        var joined = network.AddSection(axis, 0, 5_000, Path);
        var end = new StrokePoint(new(105_000, 100_000), new(AnchorKind.Segment, joined.Value));
        var plan = Plan(new RoadPlanSection(
            new Stroke([new StrokePoint(new(105_000, 80_000)), end], [default(Primitive)]), Path));

        var stop = Resolve(network, plan).Single().Stops[^1];

        Assert.Equal(new RoadStop(RoadStopKind.OnSection, new(105_000, 100_000), joined.Value, 2_500, false), stop);
    }

    // CA-05d, three nodes
    [Fact]
    public void Ring_OfThreeNodes_IsBuildable()
    {
        var a = new Mm2(80_000, 100_000);
        var b = new Mm2(100_000, 100_000);
        var c = new Mm2(90_000, 85_000);
        var plan = Plan(Section(Path, a, b, 0), Section(Path, b, c, 0), Section(Path, c, a, 0));

        var parts = Evaluate(new TestNetwork(), plan).Parts;

        Assert.Equal(3, parts.Count);
        Assert.All(parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
    }

    // The manifest: the same result from the preview and from the handler.
    [Fact]
    public void Evaluate_OnTwoReadersOfTheSameNetwork_GivesTheSameFingerprint()
    {
        var network = new TestNetwork();
        network.AddSection(new(60_000, 100_000), 0, new(140_000, 100_000), 0, Wide);
        network.AddSection(new(100_000, 100_000), 0, new(100_000, 60_000), 0, Path);
        var plan = Plan(
            Section(Path, new(60_000, 120_000), new(101_000, 60_000), 0),
            Section(Path, new(101_000, 60_000), new(130_000, 101_000), 0));

        var first = Evaluate(network, plan).Fingerprint();
        var second = Evaluate(network.Copy(), plan).Fingerprint();

        Assert.True(first.Matches(second));
    }

    // CA-H066-1: a stroke that crosses itself makes a node there, passed twice, and its loop is a ring.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Stroke_CrossingItself_PassesTwiceThroughANodeThere(bool isClosed)
    {
        Mm2[] alpha = [new(0, 0), new(40_000, 20_000), new(40_000, 0), new(0, 20_000)];
        var plan = Plan(Polyline(Width, isClosed ? [.. alpha, new(0, 0)] : alpha));
        var crossing = new Mm2(20_000, 10_000);

        var stops = Resolve(new TestNetwork(), plan).Single().Stops;
        var parts = Evaluate(new TestNetwork(), plan).Parts;

        Assert.Equal([new(0, 0), crossing, crossing, isClosed ? new(0, 0) : new(0, 20_000)], stops.Select(stop => stop.Position));
        Assert.All(stops, stop => Assert.Equal(RoadStopKind.NewNode, stop.Kind));
        Assert.Equal(stops[1].Identity, stops[2].Identity);
        Assert.Contains(parts, part => part.Class == PlanPartClass.NotBuildable && HasReason(part, RoadPlanReasons.MinRing));
    }

    // CA-H066-2: a crossing just on a vertex comes from both of its chords and is still one node.
    [Fact]
    public void Crossing_JustOnAVertex_IsASingleNode()
    {
        var vertex = new Mm2(20_000, 0);
        var plan = Plan(
            Polyline(Width, new(0, 0), vertex, new(20_000, 20_000)),
            Polyline(Width, new(10_000, -10_000), new(30_000, 10_000)));

        var topology = Resolve(new TestNetwork(), plan);

        Assert.Equal([new(0, 0), vertex, new(20_000, 20_000)], topology[0].Stops.Select(stop => stop.Position));
        Assert.Equal([new(10_000, -10_000), vertex, new(30_000, 10_000)], topology[1].Stops.Select(stop => stop.Position));
    }

    // CA-H066-3: a stroke near itself, a bend and a closed square make no node of their own.
    [Theory]
    [InlineData("U")]
    [InlineData("bend")]
    [InlineData("closed square")]
    public void Stroke_NotCrossingItself_MakesNoNodeOfItsOwn(string shape)
    {
        Mm2[] points = shape switch
        {
            "U" => [new(0, 0), new(20_000, 0), new(20_000, 3_000), new(0, 3_000)],
            "bend" => [new(0, 0), new(20_000, 0), new(20_000, 20_000)],
            _ => [new(0, 0), new(30_000, 0), new(30_000, 30_000), new(0, 30_000), new(0, 0)],
        };

        var stops = Resolve(new TestNetwork(), Plan(Polyline(Width, points))).Single().Stops;

        Assert.Equal([points[0], points[^1]], stops.Select(stop => stop.Position));
    }

    // CA-H066-3, guard of N4: the same existing node from its crossing and from the foot of its projection is one stop.
    [Fact]
    public void ExistingNode_FoundAtTwoDistancesOfOneChord_IsASingleStop()
    {
        Assert.Equal(2_000, Rules.MinNodeSpacingMm);
        var network = new TestNetwork();
        network.AddSection(new(0, 0), 0, new(20_000, 0), 0, Width);

        var stops = Resolve(network, Plan(Polyline(Width, new(-9_000, -10_000), new(11_000, 10_000)))).Single().Stops;

        Assert.Equal([RoadStopKind.NewNode, RoadStopKind.ExistingNode, RoadStopKind.NewNode], stops.Select(stop => stop.Kind));
        Assert.Equal(network.FirstNode.Value, stops[1].EntityId);
    }

    // CA-H066-4: the crossings of a stroke with another one and with itself are all kept.
    [Fact]
    public void Stroke_CrossingItselfAndAnother_KeepsEveryPass()
    {
        var (below, crossing, above) = (new Mm2(10_000, 5_000), new Mm2(20_000, 10_000), new Mm2(10_000, 15_000));
        var plan = Plan(
            Polyline(Width, new(0, 0), new(40_000, 20_000), new(40_000, 0), new(0, 20_000)),
            Polyline(Width, new(10_000, -10_000), new(10_000, 30_000)));

        var topology = Resolve(new TestNetwork(), plan);

        Assert.Equal(
            [new(0, 0), below, crossing, crossing, above, new(0, 20_000)], topology[0].Stops.Select(stop => stop.Position));
        Assert.Equal([new(10_000, -10_000), below, above, new(10_000, 30_000)], topology[1].Stops.Select(stop => stop.Position));
    }

    private static ImmutableArray<RoadSectionTopology> Resolve(TestNetwork network, RoadPlan plan) =>
        RoadPlanTopology.Resolve(plan, network, Rules);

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

    private static RoadPlan Straight(int widthMm, Mm2 start, Mm2 end) => Plan(Section(widthMm, start, end, 0));

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Section(int widthMm, Mm2 start, Mm2 end, int sagittaMm) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(sagittaMm)]), widthMm);

    private static RoadPlanSection Polyline(int widthMm, params Mm2[] points) =>
        new(new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]), widthMm);

    private sealed class TestWorld(IRoadNetworkReader roads) : IWorldReaders
    {
        public IRoadNetworkReader Roads => roads;

        public TheGrass.Simulation.World.Terrain.ITerrainReader Terrain => TestTerrain.Flat;

        public IRoadEarthworksReader Earthworks { get; } = new TestEarthworks();
    }

    // Stands for the readers of the state or of a capture, over a real network.
    private sealed class TestNetwork : IRoadNetworkReader
    {
        private const int Chunks = 4;
        private const int ChunkSideMm = 64_000;

        private readonly List<(Mm2 Start, int StartHeight, Mm2 End, int EndHeight, int Width)> _added = [];
        private readonly RoadNetwork _network = new(Chunks, Chunks, ChunkSideMm);
        private readonly RoadId _road;

        public TestNetwork() => _road = _network.AddRoad();

        public RoadNodeId FirstNode { get; } = new(1);

        public RoadSectionId AddSection(Mm2 start, int startHeight, Mm2 end, int endHeight, int widthMm)
        {
            _added.Add((start, startHeight, end, endHeight, widthMm));
            return AddSection([start, end], startHeight, endHeight, widthMm);
        }

        // A section straight between each two points; not copied by Copy.
        public RoadSectionId AddSection(Mm2[] points, int startHeight, int endHeight, int widthMm)
        {
            var startNode = _network.AddNode(points[0], startHeight);
            var endNode = _network.AddNode(points[^1], endHeight);
            var stroke = new Stroke([.. points.Select(point => new StrokePoint(point))], new Primitive[points.Length - 1]);
            var id = _network.AddSection(new(_road, startNode, endNode, 0, widthMm, RoadPlanMode.Straight, RoadProfileMode.FixedGrade, stroke));

            // A plan may only cut a road whose works are over (D78).
            _network.Transition(id, RoadSectionState.UnderConstruction);
            _network.Transition(id, RoadSectionState.Built);
            return id;
        }

        public TestNetwork Copy()
        {
            var copy = new TestNetwork();
            foreach (var (start, startHeight, end, endHeight, width) in _added)
            {
                copy.AddSection(start, startHeight, end, endHeight, width);
            }

            return copy;
        }

        public RoadNode Node(RoadNodeId id) => _network.Node(id);

        public RoadSection Section(RoadSectionId id) => _network.Section(id);

        public ReadOnlyMemory<Mm2> Axis(RoadSectionId id)
        {
            var stroke = _network.Section(id).Stroke;
            var axis = new List<Mm2> { stroke.Points[0].Position };
            for (var i = 0; i < stroke.Primitives.Length; i++)
            {
                var (start, end, sagitta) = (stroke.Points[i].Position, stroke.Points[i + 1].Position, stroke.Primitives[i].SagittaMm);
                var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
                ArcSampling.WriteVertices(start, end, sagitta, vertices);
                axis.AddRange(vertices.Skip(1));
            }

            return axis.ToArray();
        }

        // All of them, which the contract allows; the order is the only promise kept.
        public IReadOnlyList<RoadSectionId> SectionsNear(Mm2 min, Mm2 max) => _network.SectionIds;
    }
}
