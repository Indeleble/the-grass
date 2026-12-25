using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 074: the ends of a plan that join each other share one stop (tool rule 11,
// «Unión de extremos»; ADR-0016 D10).
public sealed class RoadPlanEndGroupTests
{
    private const int Path = 1_500;

    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    // CA-H074-1: an X over a new oblique street of the plan, both strokes from the foot the magnet gives.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Cross_OverAnObliqueSectionOfThePlan_SharesOneStopOnIt(bool isReversed)
    {
        Mm2[] oblique = [new(101_000, 101_000), new(131_000, 108_000)];
        // A foot the rounding leaves off the axis, as the ones that failed: its own foot is another point.
        AxisPoint OnStreet(Mm2 point) =>
            AxisQueries.ClosestPointOnAxis(point, [new AxisCandidate(0, oblique)], int.MaxValue)!.Value;
        var above = Enumerable.Range(115_000, 1_000).Select(x => new Mm2(x, 110_000))
            .First(point => OnStreet(OnStreet(point).Position).SquaredDistanceMm2 > 0);
        var foot = OnStreet(above).Position;
        Mm2 below = new((2 * foot.X) - above.X, (2 * foot.Z) - above.Z);
        RoadPlanSection[] sections = [Straight(oblique[0], oblique[1]), Straight(foot, above), Straight(foot, below)];
        var plan = Plan(isReversed ? [sections[2], sections[1], sections[0]] : sections);
        var (streetAt, firstAt, secondAt) = isReversed ? (2, 1, 0) : (0, 1, 2);

        var topology = Resolve(plan);

        Assert.Equal(3, topology[streetAt].Stops.Length);
        var shared = topology[streetAt].Stops[1].Identity;
        Assert.Equal((shared, shared), (topology[firstAt].Stops[0].Identity, topology[secondAt].Stops[0].Identity));
        AssertBuildable(plan);
    }

    // CA-H074-2 and CA-H074-3: two ends 1 m apart share one stop, the drawn point of the first of the plan.
    [Theory]
    [InlineData(false, 100_000)]
    [InlineData(true, 101_000)]
    public void Ends_CloserThanTheirWidthsWithoutTheMagnet_ShareTheDrawnPointOfTheFirst(bool isReversed, int sharedX)
    {
        var left = Straight(new(100_000, 100_000), new(90_000, 100_000));
        var right = Straight(new(101_000, 100_000), new(111_000, 100_000));
        var plan = isReversed ? Plan(right, left) : Plan(left, right);

        var topology = Resolve(plan);

        var shared = new RoadStop(RoadStopKind.NewNode, new(sharedX, 100_000), 0, null, false);
        Assert.Equal((shared, shared), (topology[0].Stops[0], topology[1].Stops[0]));
        AssertBuildable(plan);
    }

    // CA-H074-3 and CA-H074-4: an end joins the end of a section which in turn touches a third one. The foot on the
    // third is further from it than their join distance, so it keeps its drawn point, whatever the order.
    [Theory]
    [InlineData(0, 1, 2)]
    [InlineData(1, 0, 2)]
    [InlineData(2, 1, 0)]
    [InlineData(1, 2, 0)]
    public void Ends_JoinedToAnEndThatTouchesAThirdSection_AreNotDraggedToItsFoot(int streetAt, int stemAt, int branchAt)
    {
        var sections = new RoadPlanSection[3];
        sections[streetAt] = Straight(new(100_000, 100_000), new(120_000, 100_000));
        sections[stemAt] = Straight(new(110_000, 100_500), new(110_000, 110_000));
        sections[branchAt] = Straight(new(109_000, 101_600), new(100_000, 110_000));
        var plan = Plan(sections);

        var topology = Resolve(plan);

        var shared = new RoadStop(RoadStopKind.NewNode, new(110_000, 100_000), 0, null, false);
        Assert.Equal(shared, topology[stemAt].Stops[0]);
        Assert.Equal(new Mm2(109_000, 101_600), topology[branchAt].Stops[0].Position);
        Assert.Equal(3, topology[streetAt].Stops.Length);
        Assert.Equal(shared.Identity, topology[streetAt].Stops[1].Identity);
    }

    // An end that reaches the network only through another, further than their join distance, stays where drawn.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_JoinedToAnEndOnTheNetwork_AreNotDraggedToItsStop(bool isReversed)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(140_000, 100_000), 0, Path, RoadProfileMode.FixedGrade);
        var stem = Straight(new(110_000, 101_000), new(110_000, 110_000));
        var branch = Straight(new(109_100, 101_900), new(100_000, 110_000));
        var plan = isReversed ? Plan(branch, stem) : Plan(stem, branch);

        var topology = RoadPlanTopology.Resolve(plan, network, Rules);

        var (stemAt, branchAt) = isReversed ? (1, 0) : (0, 1);
        Assert.Equal(RoadStopKind.OnSection, topology[stemAt].Stops[0].Kind);
        Assert.Equal(new Mm2(109_100, 101_900), topology[branchAt].Stops[0].Position);
    }

    // CA-H074-3: an end touched by another that it does not touch back keeps its place, in either order: the one
    // that reaches for it moves (story 069, CU-21).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void End_ReachingForTheEndOfASectionThatDoesNotReachBack_MovesToIt(bool isReversed)
    {
        var road = Straight(new(100_000, 100_000), new(120_000, 100_000));
        var joining = Straight(new(101_900, 100_500), new(101_900, 110_000));
        var plan = isReversed ? Plan(joining, road) : Plan(road, joining);
        var (roadAt, joiningAt) = isReversed ? (1, 0) : (0, 1);

        var topology = Resolve(plan);

        Assert.Equal(new Mm2(100_000, 100_000), topology[joiningAt].Stops[0].Position);
        Assert.Equal(new Mm2(100_000, 100_000), topology[roadAt].Stops[0].Position);
    }

    // CU-21: two parallel strokes whose ends touch share their start, and the junction angle rejects them; the far
    // ends, which lie along that start, stay where drawn.
    [Fact]
    public void Ends_OfTwoParallelSectionsThatTouch_ShareTheStartAndAreRejectedByTheJunctionAngle()
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(140_000, 100_000)),
            Straight(new(100_000, 101_500), new(140_000, 101_500)));

        var topology = Resolve(plan);
        var evaluation = Evaluate(plan);

        Assert.Equal(topology[0].Stops[0], topology[1].Stops[0]);
        Assert.All(evaluation.Parts, part =>
        {
            var codes = part.Reasons.Select(reason => reason.Code).ToArray();
            Assert.Contains(RoadPlanReasons.JunctionAngle, codes);
            Assert.DoesNotContain(RoadPlanReasons.Overlap, codes);
        });
    }

    // The second stroke reaches for the end of the third, which reaches for the end of the street; the second also
    // touches the street 2.8 m short of that end. The second is not dragged those 3 m: it joins the street where it
    // touches it, and the third its end.
    [Fact]
    public void Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort()
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(120_000, 100_000)),
            Straight(new(117_200, 101_300), new(117_200, 110_000)),
            Straight(new(125_000, 110_000), new(118_300, 101_100)));

        var topology = Resolve(plan);

        Mm2 end = new(120_000, 100_000);
        Assert.Equal((end, end), (topology[0].Stops[^1].Position, topology[2].Stops[^1].Position));
        Assert.Equal(new Mm2(117_200, 100_000), topology[1].Stops[0].Position);
    }

    private static ImmutableArray<RoadSectionTopology> Resolve(RoadPlan plan) =>
        RoadPlanTopology.Resolve(plan, new RoadTestNetwork(), Rules);

    private static void AssertBuildable(RoadPlan plan)
    {
        Assert.All(Evaluate(plan).Parts, part => Assert.True(
            part.Class == PlanPartClass.Buildable, string.Join(", ", part.Reasons.Select(reason => reason.Code))));
    }

    private static PlanEvaluation Evaluate(RoadPlan plan)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(new RoadTestNetwork(), TestTerrain.Flat), evaluation);
        return evaluation;
    }

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Straight(Mm2 start, Mm2 end) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(0)]), Path);
}
