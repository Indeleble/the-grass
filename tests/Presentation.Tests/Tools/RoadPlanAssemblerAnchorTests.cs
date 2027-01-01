using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>
/// Story tools 043, CA-H043-5b: a middle point of a straight stroke engaged to a node or a section splits the rounding
/// of the kinks (rule 11, "Quiebro enganchado"): the road goes through the node, and each side is rounded apart.
/// </summary>
public class RoadPlanAssemblerAnchorTests
{
    private static readonly Mm2 Corner = new(10_000, 0);

    private readonly RoadNetwork _network = new(4, 4, 32_000);
    private readonly RoadPlanAssembler _assembler = new(new PieceRules().Types[0].MinWidthMm, 0, TestStrokeLimits.Dirt);

    // CA-H043-5b: a kink of 90° engaged to a node is a corner of the road, not an arc beside it.
    [Fact]
    public void RightAngleEngagedToANode_TheNodeIsTheCornerOfBothSides()
    {
        var node = new Anchor(AnchorKind.Node, 7);
        var stroke = Stroke((new Mm2(0, 0), default), (Corner, node), (new Mm2(10_000, 10_000), default));

        var sections = _assembler.Assemble([stroke]).Plan.Sections;

        Assert.Equal(2, sections.Length);
        Assert.Equal([new StrokePoint(new Mm2(0, 0)), new StrokePoint(Corner, node)], sections[0].Stroke.Points.ToArray());
        Assert.Equal([new StrokePoint(Corner, node), new StrokePoint(new Mm2(10_000, 10_000))], sections[1].Stroke.Points.ToArray());
        Assert.All(sections, section => Assert.Equal([0], section.Stroke.Primitives.ToArray().Select(p => p.SagittaMm)));
    }

    // CA-H043-5b: each side keeps rounding its own kinks with the minimum radius.
    [Fact]
    public void KinksOnBothSidesOfTheNode_AreRoundedEachOnItsSide()
    {
        var node = new Anchor(AnchorKind.Segment, 3);
        var stroke = Stroke(
            (new Mm2(0, 0), default), (new Mm2(20_000, 0), default), (new Mm2(20_000, 20_000), node),
            (new Mm2(40_000, 20_000), default), (new Mm2(40_000, 40_000), default));

        var assembled = _assembler.Assemble([stroke]);

        // Each side is a line, an arc and a line, each in its section (story 079).
        Assert.Equal([0, 1, 0, 0, 1, 0], assembled.Plan.Sections.Select(
            section => Assert.Single(section.Stroke.Primitives.ToArray()).SagittaMm != 0 ? 1 : 0));
        Assert.Equal(new StrokePoint(new Mm2(20_000, 20_000), node), assembled.Plan.Sections[2].Stroke.Points[^1]);
        Assert.Equal(new StrokePoint(new Mm2(20_000, 20_000), node), assembled.Plan.Sections[3].Stroke.Points[0]);
        Assert.Equal((new Mm2(0, 0), new Mm2(20_000, 20_000)), (assembled.SectionStarts[0], assembled.SectionStarts[3]));
        Assert.Equal(Enumerable.Repeat(RoadPlanMode.Straight, 6), assembled.PlanModes);
        Assert.Equal([[false], [true], [false], [false], [true], [false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
    }

    // CA-H043-5b: without an anchor in the middle, the kink is still rounded (CA-H039-5), with a node at each end of
    // its arc (story 079).
    [Fact]
    public void RightAngleWithoutAnchor_IsRounded()
    {
        var stroke = Stroke((new Mm2(0, 0), default), (Corner, default), (new Mm2(10_000, 10_000), default));

        var sections = _assembler.Assemble([stroke]).Plan.Sections;

        Assert.Equal(3, sections.Length);
        Assert.NotEqual(0, Assert.Single(sections[1].Stroke.Primitives.ToArray()).SagittaMm);
    }

    // CA-H043-5b, CU-04: the evaluator joins both sides to the node the stroke was engaged to.
    [Fact]
    public void RightAngleEngagedToANode_BothSidesJoinTheNode()
    {
        var road = _network.AddRoad();
        var (north, at) = (new Mm2(10_000, 40_000), new Mm2(10_000, 20_000));
        var far = _network.AddNode(north, 0);
        var corner = _network.AddNode(at, 0);
        _network.AddSection(new RoadSectionDraft(
            road, far, corner, 0, new PieceRules().Types[0].MinWidthMm, RoadPlanMode.Straight,
            RoadProfileMode.FollowTerrain, new Stroke([new StrokePoint(north), new StrokePoint(at)], [default])));
        var node = new Anchor(AnchorKind.Node, corner.Value);
        var stroke = Stroke((new Mm2(0, 20_000), default), (at, node), (new Mm2(10_000, 10_000), default));

        var plan = _assembler.Assemble([stroke]).Plan;
        var topology = RoadPlanTopology.Resolve(plan, _network, new PieceRules());

        Assert.Equal(2, topology.Length);
        Assert.Equal((RoadStopKind.ExistingNode, corner.Value), (topology[0].Stops[^1].Kind, topology[0].Stops[^1].EntityId));
        Assert.Equal((RoadStopKind.ExistingNode, corner.Value), (topology[1].Stops[0].Kind, topology[1].Stops[0].EntityId));
    }

    // CA-H043-5c: a kink on a point of another stroke of the plan splits the rounding too: the road goes through it.
    [Fact]
    public void KinkOnAPointOfAnotherStroke_ThePointIsTheCornerOfBothSides()
    {
        var other = Stroke((Corner, default), (new Mm2(30_000, 0), default));
        var stroke = Stroke((new Mm2(0, 10_000), default), (Corner, default), (new Mm2(10_000, -10_000), default));

        var sections = _assembler.Assemble([other, stroke]).Plan.Sections;

        Assert.Equal(3, sections.Length);
        Assert.Equal([new StrokePoint(new Mm2(0, 10_000)), new StrokePoint(Corner)], sections[1].Stroke.Points.ToArray());
        Assert.Equal([new StrokePoint(Corner), new StrokePoint(new Mm2(10_000, -10_000))], sections[2].Stroke.Points.ToArray());
    }

    // CA-H043-5c: the two sides and the other stroke meet at one new node there.
    [Fact]
    public void KinkOnAPointOfAnotherStroke_AllThreeJoinThere()
    {
        var other = Stroke((Corner, default), (new Mm2(30_000, 0), default));
        var stroke = Stroke((new Mm2(0, 10_000), default), (Corner, default), (new Mm2(10_000, -10_000), default));

        var topology = RoadPlanTopology.Resolve(_assembler.Assemble([other, stroke]).Plan, _network, new PieceRules());

        Assert.Equal(3, topology.Length);
        var atCorner = new[] { topology[0].Stops[0], topology[1].Stops[^1], topology[2].Stops[0] };
        Assert.All(atCorner, stop => Assert.Equal((RoadStopKind.NewNode, Corner), (stop.Kind, stop.Position)));
    }

    // CA-H043-5c: the same point within one stroke is not another stroke: the kink is rounded (CA-H039-5).
    [Fact]
    public void KinkOnlyOnItsOwnStroke_IsStillRounded()
    {
        var stroke = Stroke((new Mm2(0, 10_000), default), (Corner, default), (new Mm2(10_000, -10_000), default));
        var elsewhere = Stroke((new Mm2(50_000, 0), default), (new Mm2(60_000, 0), default));

        var sections = _assembler.Assemble([elsewhere, stroke]).Plan.Sections;

        Assert.Equal(4, sections.Length);
        Assert.NotEqual(0, Assert.Single(sections[2].Stroke.Primitives.ToArray()).SagittaMm);
    }

    private static PlanStroke Stroke(params (Mm2 Point, Anchor Anchor)[] points) => new(
        points.Select(point => point.Point), points.Select(point => point.Anchor), points.Skip(1).Select(_ => default(PlanSpan)));
}
