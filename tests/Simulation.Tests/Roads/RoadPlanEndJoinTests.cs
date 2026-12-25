using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 069: an end whose surface touches another road joins it at its foot on the axis
// (tool rule 11, «Unión de extremos»; ADR-0016 D10, note of 2026-12-21; pruebas.md CU-21).
public sealed class RoadPlanEndJoinTests
{
    private const int Path = 1_500;
    private const int Stored = 2_000;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;
    private static readonly Mm2 Foot = new(110_000, 100_000);

    // CA-H069-1: an end half a metre off a road of the network is a T at its foot.
    [Fact]
    public void End_TouchingARoadOfTheNetwork_IsATOnItsFoot()
    {
        var network = Network(Path);
        var plan = Plan(Straight(new(110_000, 100_500), new(110_000, 110_000)));

        var start = Resolve(network, plan).Single().Stops[0];

        Assert.Equal(new RoadStop(RoadStopKind.OnSection, Foot, SectionOf(network).Value, 0, false), start);
        AssertNoneOf(Evaluate(network, plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // CA-H069-2: two sections of the plan, one ending half a metre off the other, share a new node at the foot,
    // whatever their order.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void End_TouchingASectionOfThePlan_SharesANewNodeAtItsFoot(bool isReversed)
    {
        var road = Straight(new(100_000, 100_000), new(120_000, 100_000));
        var joining = Straight(new(110_000, 100_500), new(110_000, 110_000));
        var plan = isReversed ? Plan(joining, road) : Plan(road, joining);
        var (roadAt, joiningAt) = isReversed ? (1, 0) : (0, 1);

        var topology = Resolve(new RoadTestNetwork(), plan);

        var shared = new RoadStop(RoadStopKind.NewNode, Foot, 0, null, false);
        Assert.Equal(shared, topology[joiningAt].Stops[0]);
        Assert.Equal([new(100_000, 100_000), Foot, new(120_000, 100_000)], topology[roadAt].Stops.Select(stop => stop.Position));
        Assert.Equal(shared.Identity, topology[roadAt].Stops[1].Identity);
        AssertNoneOf(Evaluate(new RoadTestNetwork(), plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // CA-H069-2b (previa r563 of 043): the same on an oblique section of the plan, from the foot the magnet gives.
    [Fact]
    public void End_OnTheFootOfAnObliqueSectionOfThePlan_SharesANewNodeThere()
    {
        Mm2[] oblique = [new(1_000, 1_000), new(31_000, 8_000)];
        var foot = AxisQueries.ClosestPointOnAxis(new(15_000, 10_000), [new AxisCandidate(0, oblique)], int.MaxValue)!.Value.Position;
        var plan = Plan(Straight(oblique[0], oblique[1]), Straight(foot, new(15_000, 10_000)));

        var topology = Resolve(new RoadTestNetwork(), plan);

        Assert.Equal(RoadStopKind.NewNode, topology[1].Stops[0].Kind);
        Assert.Equal(3, topology[0].Stops.Length);
        Assert.Equal(topology[1].Stops[0].Identity, topology[0].Stops[1].Identity);
        AssertNoneOf(Evaluate(new RoadTestNetwork(), plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // CA-H069-3 (complex_branch): a stroke that crosses a road and ends 0.66 m past it makes a single junction.
    [Theory]
    [InlineData("network", 0)]
    [InlineData("plan", 0)]
    [InlineData("plan", 3_000)]
    public void End_JustPastTheCrossingOfARoad_IsThatSingleJunction(string where, int sagittaMm)
    {
        var road = Section(new(100_000, 100_000), new(120_000, 100_000), sagittaMm);
        var network = where == "network" ? Network(Path) : new RoadTestNetwork();
        var crossing = Straight(new(110_000, 110_000), new(110_000, 99_340 - sagittaMm));
        var plan = where == "network" ? Plan(crossing) : Plan(road, crossing);

        var topology = Resolve(network, plan);
        var stops = topology[^1].Stops;

        Assert.Equal(2, stops.Length);
        if (where == "network")
        {
            Assert.Equal(RoadStopKind.OnSection, stops[1].Kind);
        }
        else
        {
            Assert.Equal(3, topology[0].Stops.Length);
            Assert.Equal(stops[1].Identity, topology[0].Stops[1].Identity);
        }

        AssertNoneOf(Evaluate(network, plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // CA-H069-4 and CU-21: the surfaces touch while 4·d² ≤ (w₁ + w₂)², with the stored width of the road; the
    // equality joins. Beyond it the end is free and, touching nothing, buildable.
    [Theory]
    [InlineData(1_749, true)]
    [InlineData(1_750, true)]
    [InlineData(1_751, false)]
    public void End_NearARoadOfTheNetwork_JoinsItWhileTheirSurfacesTouch(int distanceMm, bool joins)
    {
        var network = Network(Stored);
        var plan = Plan(Straight(new(110_000, 100_000 + distanceMm), new(110_000, 115_000)));

        var start = Resolve(network, plan).Single().Stops[0];
        var evaluation = Evaluate(network, plan);

        Assert.Equal(joins ? RoadStopKind.OnSection : RoadStopKind.NewNode, start.Kind);
        Assert.Equal(joins ? Foot : new(110_000, 100_000 + distanceMm), start.Position);
        Assert.All(evaluation.Parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
    }

    // CA-H069-4 between two sections of the plan.
    [Theory]
    [InlineData(1_500, true)]
    [InlineData(1_501, false)]
    public void End_NearASectionOfThePlan_JoinsItWhileTheirSurfacesTouch(int distanceMm, bool joins)
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(120_000, 100_000)),
            Straight(new(110_000, 100_000 + distanceMm), new(110_000, 115_000)));

        var topology = Resolve(new RoadTestNetwork(), plan);

        Assert.Equal(joins ? 3 : 2, topology[0].Stops.Length);
        Assert.Equal(joins ? Foot : new(110_000, 100_000 + distanceMm), topology[1].Stops[0].Position);
        Assert.All(Evaluate(new RoadTestNetwork(), plan).Parts, part => Assert.Equal(PlanPartClass.Buildable, part.Class));
    }

    // CU-21, decision of the user (2026-12-21): an end that touches with its foot 1.9 m from a node joins that
    // node, though the end itself is 2.36 m from it, as one exactly on the axis does: no jump between 0 and 1 mm.
    [Theory]
    [InlineData(1_400)]
    [InlineData(1)]
    [InlineData(0)]
    public void End_TouchingWithItsFootNearANode_JoinsTheNode(int distanceMm)
    {
        var network = Network(Stored);
        var plan = Plan(Straight(new(101_900, 100_000 + distanceMm), new(101_900, 115_000)));

        var start = Resolve(network, plan).Single().Stops[0];

        Assert.Equal((RoadStopKind.ExistingNode, new Mm2(100_000, 100_000), true), (start.Kind, start.Position, start.IsJoinedNearby));
        Assert.All(Evaluate(network, plan).Parts, part => Assert.Equal(PlanPartClass.Adjusted, part.Class));
    }

    // CU-21, decision of the user (2026-12-21): the same with the foot 1.9 m from the end of a section of the plan,
    // which both share as a node.
    [Fact]
    public void End_TouchingWithItsFootNearTheEndOfASectionOfThePlan_SharesThatEnd()
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(120_000, 100_000)),
            Straight(new(101_900, 100_500), new(101_900, 110_000)));

        var topology = Resolve(new RoadTestNetwork(), plan);

        Assert.Equal(2, topology[0].Stops.Length);
        Assert.Equal(topology[0].Stops[0].Identity, topology[1].Stops[0].Identity);
        AssertNoneOf(Evaluate(new RoadTestNetwork(), plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // previa r567 m4: the shared end of the other section is where that section puts it, not where it was drawn,
    // when it joins the network: anchored by the magnet (a), exactly on its axis (b) or touching it (c). Whatever
    // the order of the two sections.
    [Theory]
    [InlineData("magnet", false)]
    [InlineData("magnet", true)]
    [InlineData("on_axis", false)]
    [InlineData("touching", false)]
    [InlineData("touching", true)]
    public void End_TouchingWithItsFootNearAnEndOfThePlanOnTheNetwork_SharesThatEnd(string how, bool isReversed)
    {
        var network = Network(Path);
        var joined = how switch
        {
            "magnet" => new StrokePoint(Foot, new Anchor(AnchorKind.Segment, SectionOf(network).Value)),
            "on_axis" => new StrokePoint(Foot),
            _ => new StrokePoint(new(110_000, 100_500)),
        };
        var other = new RoadPlanSection(new Stroke([joined, new StrokePoint(new(110_000, 120_000))], [new Primitive(0)]), Path);
        var joining = Straight(new(120_000, 110_000), new(110_500, 101_800));
        var plan = isReversed ? Plan(joining, other) : Plan(other, joining);
        var (otherAt, joiningAt) = isReversed ? (1, 0) : (0, 1);

        var topology = Resolve(network, plan);

        var shared = new RoadStop(RoadStopKind.OnSection, Foot, SectionOf(network).Value, 0, false);
        Assert.Equal((shared, shared), (topology[otherAt].Stops[0], topology[joiningAt].Stops[^1]));
        AssertNoneOf(Evaluate(network, plan), RoadPlanReasons.Overlap, RoadPlanReasons.NodeSpacing);
    }

    // Decision 2: an end touching a road of the network and, closer, a section of the plan joins the network.
    [Fact]
    public void End_TouchingTheNetworkAndThePlan_JoinsTheNetwork()
    {
        var network = Network(Path);
        var plan = Plan(
            Straight(new(111_000, 120_000), new(111_000, 80_000)),
            Straight(new(110_500, 101_000), new(90_000, 110_000)));

        var start = Resolve(network, plan)[1].Stops[0];

        Assert.Equal((RoadStopKind.OnSection, SectionOf(network).Value, new Mm2(110_500, 100_000)), (start.Kind, start.EntityId, start.Position));
    }

    // Decision 2, as story 074 left it: between two sections of the plan at the same distance, what is drawn decides,
    // not which was drawn first.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void End_BetweenTwoSectionsOfThePlanAtTheSameDistance_JoinsTheSameOneInEitherOrder(bool isReversed)
    {
        var below = Straight(new(100_000, 100_000), new(120_000, 100_000));
        var above = Straight(new(100_000, 102_000), new(120_000, 102_000));
        var joining = Straight(new(110_000, 101_000), new(110_000, 90_000));
        var plan = isReversed ? Plan(above, below, joining) : Plan(below, above, joining);

        var start = Resolve(new RoadTestNetwork(), plan)[2].Stops[0];

        Assert.Equal(new Mm2(110_000, 100_000), start.Position);
    }

    // previa r567 M1: a single chord from a curved road to the same road, a shortcut across its arc, is not laid
    // on it: both ends join it, and neither is left inside its surface as an overlap.
    [Theory]
    [InlineData("network")]
    [InlineData("plan")]
    public void Stroke_AcrossTheArcOfACurvedRoad_JoinsItAtBothEnds(string where)
    {
        var arc = Section(new(100_000, 100_000), new(140_000, 100_000), 10_000);
        var network = new RoadTestNetwork();
        if (where == "network")
        {
            network.AddSection(new(100_000, 100_000), 0, new(140_000, 100_000), 0, Path, RoadProfileMode.FixedGrade, 10_000);
        }

        var axis = RoadPlanTopology.SampleAxis(arc.Stroke);
        var first = VertexClosestTo(axis, 110_000) with { Z = VertexClosestTo(axis, 110_000).Z + 1_000 };
        var last = VertexClosestTo(axis, 130_000) with { Z = VertexClosestTo(axis, 130_000).Z + 1_000 };
        var plan = where == "network" ? Plan(Straight(first, last)) : Plan(arc, Straight(first, last));

        var stops = Resolve(network, plan)[^1].Stops;

        Assert.NotEqual(first, stops[0].Position);
        Assert.NotEqual(last, stops[^1].Position);
        var evaluation = Evaluate(network, plan);
        AssertNoneOf(evaluation, RoadPlanReasons.Overlap);
        Assert.Contains(evaluation.Parts, part => part.Reasons.Any(reason => reason.Code == RoadPlanReasons.MinRing));
    }

    private static Mm2 VertexClosestTo(Mm2[] axis, int x) => axis.MinBy(vertex => System.Math.Abs(vertex.X - x));

    // CU-21: an end that touches arriving at 10° to the road joins it and is rejected by the junction angle,
    // not as an overlap.
    [Fact]
    public void End_TouchingAtAGrazingAngle_IsRejectedByTheJunctionAngle()
    {
        var network = Network(Stored);
        var plan = Plan(Straight(new(100_304, 104_873), new(120_000, 101_400)));

        var end = Resolve(network, plan).Single().Stops[^1];
        var part = Evaluate(network, plan).Parts.Single();

        Assert.Equal(RoadStopKind.OnSection, end.Kind);
        Assert.Contains(part.Reasons, reason => reason.Code == RoadPlanReasons.JunctionAngle);
        Assert.DoesNotContain(part.Reasons, reason => reason.Code == RoadPlanReasons.Overlap);
    }

    // CU-21: a straight stroke along a road, with both ends touching it, is not laid on the road: its start joins
    // and the junction angle rejects it, not as an overlap. On the network, beyond the spacing (2 m), where a
    // closer one reuses the road (caminos CA-05c).
    [Theory]
    [InlineData("network", 3_000, 2_500)]
    [InlineData("plan", Path, 1_400)]
    public void Stroke_AlongARoadWithBothEndsTouchingIt_IsRejectedByTheJunctionAngle(string where, int widthMm, int offsetMm)
    {
        var network = where == "network" ? Network(widthMm) : new RoadTestNetwork();
        var along = Section(new(110_000, 100_000 + offsetMm), new(130_000, 100_000 + offsetMm), 0, widthMm);
        var plan = where == "network" ? Plan(along) : Plan(Straight(new(100_000, 100_000), new(140_000, 100_000)), along);

        var parts = Evaluate(network, plan).Parts;

        Assert.Equal(PlanPartClass.NotBuildable, parts[^1].Class);
        Assert.Contains(parts[^1].Reasons, reason => reason.Code == RoadPlanReasons.JunctionAngle);
        AssertNoneOf(Evaluate(network, plan), RoadPlanReasons.Overlap, RoadPlanReasons.ReusedRoad);
    }

    // A road (100;100) → (140;100) m of the network, with the given stored width.
    private static RoadTestNetwork Network(int widthMm)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(140_000, 100_000), 0, widthMm, RoadProfileMode.FixedGrade);
        return network;
    }

    private static RoadSectionId SectionOf(RoadTestNetwork network) => network.SectionsNear(default, default).Single();

    private static ImmutableArray<RoadSectionTopology> Resolve(RoadTestNetwork network, RoadPlan plan) =>
        RoadPlanTopology.Resolve(plan, network, Rules);

    private static PlanEvaluation Evaluate(RoadTestNetwork network, RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(network, TestTerrain.Flat), evaluation);
        return evaluation;
    }

    private static void AssertNoneOf(PlanEvaluation evaluation, params string[] codes) =>
        Assert.All(evaluation.Parts, part => Assert.DoesNotContain(part.Reasons, reason => codes.Contains(reason.Code)));

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Straight(Mm2 start, Mm2 end) => Section(start, end, 0);

    private static RoadPlanSection Section(Mm2 start, Mm2 end, int sagittaMm, int widthMm = Path) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(sagittaMm)]), widthMm);
}
