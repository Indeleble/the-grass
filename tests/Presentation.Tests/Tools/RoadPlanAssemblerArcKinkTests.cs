using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 051b, CA-H051-7: in a stroke with arcs, each run of straight parts is rounded as a straight stroke, and
/// the arcs do not move.
/// </summary>
public class RoadPlanAssemblerArcKinkTests
{
    private static readonly Anchor NodeSeven = new(AnchorKind.Node, 7);
    private static readonly Anchor SegmentNine = new(AnchorKind.Segment, 9);
    private static readonly PlanSpan Arc = new(new Primitive(2_929));

    private readonly RoadPlanAssembler _assembler = new(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt);

    private static PlanSpan Line => default;

    [Fact]
    public void AKinkBeforeAnArc_IsRounded_AndTheArcStaysWhereItWas()
    {
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), new(20_000, 20_000), new(30_000, 30_000)],
            [NodeSeven, default, default, SegmentNine],
            [Line, Line, Arc]);

        var assembled = _assembler.Assemble([stroke]);

        var sections = assembled.Plan.Sections;
        Assert.Equal([false, true, false, true], sections.Select(IsArc));
        Assert.Equal([[false], [true], [false], [false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
        Assert.Equal([0, 16_999, 20_000, 20_000], assembled.SectionStarts.Select(start => start.X));
        AssertPlacedArc(sections[3], new(20_000, 20_000), new(30_000, 30_000), Arc);
        Assert.Equal(NodeSeven, sections[0].Stroke.Points[0].Anchor);
        Assert.Equal(SegmentNine, sections[3].Stroke.Points[^1].Anchor);
        Assert.All(assembled.PlanModes, mode => Assert.Equal(RoadPlanMode.Curve, mode));
    }

    [Fact]
    public void TheRunsOnBothSidesOfAnArc_AreRoundedEach_AndAnAdjustedArcStaysAdjusted()
    {
        var adjusted = Arc with { IsAdjusted = true };
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), new(20_000, 20_000), new(30_000, 30_000), new(50_000, 30_000), new(50_000, 50_000)],
            new Anchor[6],
            [Line, Line, adjusted, Line, Line]);

        var assembled = _assembler.Assemble([stroke]);

        var sections = assembled.Plan.Sections;
        Assert.Equal([false, true, false, true, false, true, false], sections.Select(IsArc));
        Assert.Equal(
            [false, true, false, true, false, true, false], assembled.AdjustedParts.Select(parts => Assert.Single(parts)));
        AssertPlacedArc(sections[3], new(20_000, 20_000), new(30_000, 30_000), adjusted);
    }

    // Rule 11, "Quiebro enganchado": the road goes through the node, as in a straight stroke.
    [Fact]
    public void AnEngagedKinkInAStrokeWithArcs_IsNotRounded_AndKeepsItsAnchor()
    {
        var corner = new Mm2(20_000, 0);
        var stroke = new PlanStroke(
            [new(0, 0), corner, new(20_000, 20_000), new(30_000, 30_000)],
            [default, NodeSeven, default, default],
            [Line, Line, Arc]);

        var sections = _assembler.Assemble([stroke]).Plan.Sections;

        Assert.Equal([false, false, true], sections.Select(IsArc));
        Assert.Equal(new StrokePoint(corner, NodeSeven), sections[0].Stroke.Points[^1]);
        Assert.Equal(new StrokePoint(corner, NodeSeven), sections[1].Stroke.Points[0]);
    }

    [Fact]
    public void AKinkOnAPointOfAnotherStroke_IsNotRoundedInAStrokeWithArcs()
    {
        var corner = new Mm2(20_000, 0);
        var other = new PlanStroke([corner, new(40_000, 0)]);
        var stroke = new PlanStroke(
            [new(0, 0), corner, new(20_000, 20_000), new(30_000, 30_000)], new Anchor[4], [Line, Line, Arc]);

        var sections = _assembler.Assemble([other, stroke]).Plan.Sections;

        Assert.Equal([false, false, false, true], sections.Select(IsArc));
        Assert.Equal(corner, sections[1].Stroke.Points[^1].Position);
    }

    // The leg between the kink and the arc: with the reach of the fillet (3 001 mm) the fillet takes all of it; a
    // millimetre less and the kink has no room, so it stays as drawn (and the evaluator rejects it).
    [Theory]
    [InlineData(3_001, true)]
    [InlineData(3_000, false)]
    public void AKinkNextToAnArc_IsRoundedOnlyWithRoomOnTheLegToIt(int legMm, bool isRounded)
    {
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), new(20_000, legMm), new(30_000, legMm + 10_000)], new Anchor[4], [Line, Line, Arc]);

        var sections = _assembler.Assemble([stroke]).Plan.Sections;

        // Line, fillet and placed arc; or the two lines in one section, with the kink in it, and the placed arc.
        Assert.Equal(isRounded ? 3 : 2, sections.Length);
        Assert.Equal(isRounded ? 1 : 2, sections[0].Stroke.Primitives.Length);
        AssertPlacedArc(sections[^1], new(20_000, legMm), new(30_000, legMm + 10_000), Arc);
    }

    // Rule 11, "mandan los clics": the click between a line and an arc keeps its node when the fillet ends next to it.
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, -1)]
    [InlineData(true, -1)]
    public void TheClickBetweenALineAndAnArc_KeepsItsNode_WhenAFilletEndsNextToIt(bool isReversed, int turn)
    {
        Mm2 Turned(int x, int z) => new(turn * x, turn * z);
        Mm2[] clicks = [Turned(0, 0), Turned(20_000, 0), Turned(20_000, 4_000), Turned(30_000, 14_000)];
        var stroke = new PlanStroke(clicks, new Anchor[4], [Line, Line, Arc]);

        var sections = _assembler.Assemble([isReversed ? stroke.Reversed() : stroke]).Plan.Sections;

        // The run up to where the fillet starts; the fillet and what is left of the line, up to the click; the arc.
        Mm2[] nodes = [Turned(0, 0), Turned(16_999, 0), Turned(20_000, 4_000), Turned(30_000, 14_000)];
        Assert.Equal(isReversed ? nodes.Reverse() : nodes, NodesOf(sections));
    }

    [Fact]
    public void TheClickBetweenALineAndAnArc_JoinsTheNodeItIsEngagedTo()
    {
        var network = new RoadNetwork(4, 4, 32_000);
        var width = new PieceRules().Types[0].MinWidthMm;
        var (at, west) = (new Mm2(20_000, 4_000), new Mm2(10_000, 4_000));
        var road = network.AddRoad();
        var far = network.AddNode(west, 0);
        var corner = network.AddNode(at, 0);
        network.AddSection(new RoadSectionDraft(
            road, far, corner, 0, width, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new StrokePoint(west), new StrokePoint(at)], [default])));
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), at, new(30_000, 14_000)],
            [default, default, new Anchor(AnchorKind.Node, corner.Value), default],
            [Line, Line, Arc]);

        var topology = RoadPlanTopology.Resolve(_assembler.Assemble([stroke]).Plan, network, new PieceRules());

        Assert.Equal(3, topology.Length);
        Assert.Equal((RoadStopKind.ExistingNode, corner.Value), (topology[1].Stops[^1].Kind, topology[1].Stops[^1].EntityId));
        Assert.Equal((RoadStopKind.ExistingNode, corner.Value), (topology[2].Stops[0].Kind, topology[2].Stops[0].EntityId));
    }

    [Fact]
    public void TheClickBetweenALineAndAnArc_OnAPointOfAnotherStroke_IsANode()
    {
        var at = new Mm2(20_000, 4_000);
        var other = new PlanStroke([at, new(0, 4_000)]);
        var stroke = new PlanStroke([new(0, 0), new(20_000, 0), at, new(30_000, 14_000)], new Anchor[4], [Line, Line, Arc]);

        var sections = _assembler.Assemble([other, stroke]).Plan.Sections;

        Assert.Equal([new(0, 0), new(16_999, 0), at, new(30_000, 14_000)], NodesOf(sections.Skip(1)));
    }

    private static Mm2[] NodesOf(IEnumerable<RoadPlanSection> sections) =>
        [sections.First().Stroke.Points[0].Position, .. sections.Select(section => section.Stroke.Points[^1].Position)];

    private static bool IsArc(RoadPlanSection section) =>
        section.Stroke.Primitives.ToArray().Any(primitive => primitive.SagittaMm != 0);

    private static void AssertPlacedArc(RoadPlanSection section, Mm2 start, Mm2 end, PlanSpan span)
    {
        Assert.Equal((start, end), (section.Stroke.Points[0].Position, section.Stroke.Points[^1].Position));
        Assert.Equal(span.Primitive, Assert.Single(section.Stroke.Primitives.ToArray()));
    }
}
