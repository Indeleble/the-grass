using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 074, previa r785: how far a group of joined ends reaches.
public sealed class RoadPlanEndGroupLimitTests
{
    private static readonly RoadPlanRules Rules = RoadRulesOfData.Rules;

    // Both ends of the street reach for a branch, and the branches reach for each other: only the branches meet.
    [Fact]
    public void Ends_OfOneSection_NeverShareAStop()
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(107_800, 100_000), 4_000),
            Straight(new(103_700, 99_000), new(95_000, 88_000), 4_000),
            Straight(new(104_100, 99_000), new(113_000, 88_000), 4_000));

        var topology = Resolve(plan);

        Assert.Equal(
            (new Mm2(100_000, 100_000), new Mm2(107_800, 100_000)),
            (topology[0].Stops[0].Position, topology[0].Stops[^1].Position));
        Mm2 foot = new(103_700, 100_000);
        Assert.Equal((foot, foot), (topology[1].Stops[0].Position, topology[2].Stops[0].Position));
    }

    [Fact]
    public void Ends_OfAShortSection_NeverShareAStop()
    {
        var plan = Plan(
            Straight(new(100_000, 100_000), new(102_200, 100_000)),
            Straight(new(100_900, 99_300), new(92_000, 88_000)),
            Straight(new(101_300, 99_300), new(110_000, 88_000)));

        var topology = Resolve(plan);

        Assert.NotEqual(topology[0].Stops[0].Identity, topology[0].Stops[^1].Identity);
    }

    [Fact]
    public void Section_LeftWithoutLength_IsNotBuildable()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(90_000, 100_000), 0, new(100_000, 100_000), 0, 1_500, RoadProfileMode.FixedGrade);
        var road = Assert.Single(network.SectionsNear(new(99_000, 99_000), new(101_000, 101_000)));
        var node = new Anchor(AnchorKind.Node, network.Section(road).End.Value);
        var stroke = new Stroke(
            [new StrokePoint(new(100_000, 100_000), node), new StrokePoint(new(100_000, 100_100), node)], [new Primitive(0)]);
        var plan = Plan(new RoadPlanSection(stroke, 1_500));

        var evaluation = Evaluate(plan, network);

        var part = Assert.Single(evaluation.Parts);
        Assert.NotEqual(PlanPartClass.Buildable, part.Class);
        Assert.Contains(RoadPlanReasons.MinRing, part.Reasons.Select(reason => reason.Code));
    }

    // The foot of the stem on the street is dropped with the end of the street in its group: the street keeps its
    // end and the stem comes to it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_WhoseFootIsOnTheSectionOfOneOfThem_ShareTheDrawnPointOfThatOne(bool isReversed)
    {
        var street = Straight(new(100_000, 100_000), new(120_000, 100_000), 3_000);
        var stem = Straight(new(117_900, 101_500), new(117_900, 120_000), 3_000);
        var plan = isReversed ? Plan(stem, street) : Plan(street, stem);
        var (streetAt, stemAt) = isReversed ? (1, 0) : (0, 1);

        var topology = Resolve(plan);

        Mm2 end = new(120_000, 100_000);
        Assert.Equal((end, end), (topology[streetAt].Stops[^1].Position, topology[stemAt].Stops[0].Position));
    }

    // An L corner where both strokes run half a metre past: their crossing is the shared node.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_ThatCrossJustBeforeTheyStop_AreOneNode(bool isReversed)
    {
        var east = Straight(new(90_000, 100_000), new(100_500, 100_000));
        var north = Straight(new(100_000, 99_500), new(100_000, 110_000));
        var plan = isReversed ? Plan(north, east) : Plan(east, north);

        var topology = Resolve(plan);

        Assert.All(topology, section => Assert.Equal(2, section.Stops.Length));
        AssertBuildable(plan, new RoadTestNetwork());
    }

    [Fact]
    public void Ends_ThatCrossJustBeforeAStopOfTheNetwork_AreThatNode()
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(101_000, 90_000), 0, new(101_000, 112_000), 0, 1_500, RoadProfileMode.FixedGrade);
        var plan = Plan(
            Straight(new(90_000, 100_000), new(100_500, 100_000)),
            Straight(new(100_000, 99_500), new(100_000, 88_000 + 24_000)));

        var topology = RoadPlanTopology.Resolve(plan, network, Rules);

        Assert.All(topology, section => Assert.Equal(2, section.Stops.Length));
    }

    // An X by hand over one street, without the magnet: the two feet are one node.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_TouchingTheSameRoadNearEachOther_ShareItsFirstFoot(bool isReversed)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(120_000, 100_000), 0, 1_500, RoadProfileMode.FixedGrade);
        var above = Straight(new(110_000, 100_600), new(110_000, 110_000));
        var below = Straight(new(110_800, 99_500), new(110_800, 90_000));
        var plan = isReversed ? Plan(below, above) : Plan(above, below);

        var topology = RoadPlanTopology.Resolve(plan, network, Rules);

        Assert.Equal(topology[0].Stops[0], topology[1].Stops[0]);
        Assert.Equal(new Mm2(isReversed ? 110_800 : 110_000, 100_000), topology[0].Stops[0].Position);
        AssertBuildable(plan, network);
    }

    // Previa r785, finding 6: two ends 1.3 m apart, one reaching for the other, whose feet on the street are further
    // than that from the other end. The one reached for keeps its foot and the other comes to it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ends_ThatJoinDirectlyOverASectionOfThePlan_ShareTheFootOfTheOneReachedFor(bool isReversed)
    {
        var street = Straight(new(100_000, 100_000), new(120_000, 100_000));
        var west = Straight(new(110_000, 101_400), new(100_000, 110_000));
        var east = Straight(new(111_300, 101_300), new(120_000, 110_000));
        var plan = isReversed ? Plan(street, east, west) : Plan(street, west, east);

        var topology = Resolve(plan);

        Mm2 foot = new(111_300, 100_000);
        Assert.Equal((foot, foot), (topology[1].Stops[0].Position, topology[2].Stops[0].Position));
        Assert.Equal(topology[1].Stops[0].Identity, topology[0].Stops[1].Identity);
        AssertBuildable(plan, new RoadTestNetwork());
    }

    // The same two ends over the street already built: neither reaches for the other, so the first of the plan wins.
    [Theory]
    [InlineData(false, 110_000)]
    [InlineData(true, 111_300)]
    public void Ends_ThatJoinDirectlyOverABuiltRoad_ShareItsFirstFoot(bool isReversed, int sharedX)
    {
        var network = new RoadTestNetwork();
        network.AddSection(new(100_000, 100_000), 0, new(120_000, 100_000), 0, 1_500, RoadProfileMode.FixedGrade);
        var west = Straight(new(110_000, 101_400), new(100_000, 110_000));
        var east = Straight(new(111_300, 101_300), new(120_000, 110_000));
        var plan = isReversed ? Plan(east, west) : Plan(west, east);

        var topology = RoadPlanTopology.Resolve(plan, network, Rules);

        Assert.Equal(topology[0].Stops[0], topology[1].Stops[0]);
        Assert.Equal(new Mm2(sharedX, 100_000), topology[0].Stops[0].Position);
        AssertBuildable(plan, network);
    }

    private static ImmutableArray<RoadSectionTopology> Resolve(RoadPlan plan) =>
        RoadPlanTopology.Resolve(plan, new RoadTestNetwork(), Rules);

    private static void AssertBuildable(RoadPlan plan, RoadTestNetwork network)
    {
        Assert.All(Evaluate(plan, network).Parts, part => Assert.True(
            part.Class == PlanPartClass.Buildable, string.Join(", ", part.Reasons.Select(reason => reason.Code))));
    }

    private static PlanEvaluation Evaluate(RoadPlan plan, RoadTestNetwork network)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(Rules).Evaluate(plan, new RoadTestWorld(network, TestTerrain.Flat), evaluation);
        return evaluation;
    }

    private static RoadPlan Plan(params RoadPlanSection[] sections) => new([.. sections]);

    private static RoadPlanSection Straight(Mm2 start, Mm2 end, int widthMm = 1_500) =>
        new(new Stroke([new StrokePoint(start), new StrokePoint(end)], [new Primitive(0)]), widthMm);
}
