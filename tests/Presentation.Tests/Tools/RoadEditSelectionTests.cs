using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 131: what a click in Edit selects.</summary>
public class RoadEditSelectionTests
{
    private const int Path = 0;
    private const int Footbridge = 1;
    private const int WidthMm = 2_000;
    private const int RadiusMm = 500;
    private const int SpacingMm = 2_000;
    // The radius plus half the width of a section.
    private const int ReachMm = RadiusMm + (WidthMm / 2);

    private static readonly RoadSelection Nothing = new(RoadSelectionKind.None, 0);
    private static readonly RoadEditRules Rules = new(RadiusMm, SpacingMm, Footbridge);

    private readonly RoadNetwork _network = new(4, 4, 32_000);

    // CA-H131-1
    [Theory]
    [InlineData(10_300, false)]
    [InlineData(10_500, true)]
    public void ANodeWithinTheRadius_IsSelected_TheNearerOfTwo(int z, bool second)
    {
        var first = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000));
        var other = Line(_network.AddRoad(), At(10_000, 10_800), At(20_000, 10_800));

        var expected = second ? other.Start : first.Start;

        Assert.Equal(NodeOf(expected), Click(At(10_000, z)));
    }

    // CA-H131-1: at the same distance, the lower id.
    [Fact]
    public void TwoNodesAtTheSameDistance_TheLowerIdWins()
    {
        var first = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000));
        Line(_network.AddRoad(), At(10_000, 10_800), At(20_000, 10_800));

        Assert.Equal(NodeOf(first.Start), Click(At(10_000, 10_400)));
    }

    // CA-H131-1: the radius is inclusive, and a node beats the section the cursor is on.
    [Theory]
    [InlineData(RadiusMm, true)]
    [InlineData(RadiusMm + 1, false)]
    public void TheRadiusOfANode_IsInclusive(int away, bool isNode)
    {
        var road = _network.AddRoad();
        Line(road, At(10_000, 10_000), At(30_000, 10_000));
        var branch = Line(_network.AddRoad(), At(20_000, 10_000 + away), At(20_000, 20_000));

        var selected = Click(At(20_000, 10_000), rules: Rules with { MinNodeSpacingMm = 0 });

        Assert.Equal(isNode ? NodeOf(branch.Start) : RoadOf(road), selected);
    }

    // CA-H131-2
    [Theory]
    [InlineData(SpacingMm - 1, 0, true)]
    [InlineData(SpacingMm - 1, ReachMm, true)]
    [InlineData(SpacingMm, 0, false)]
    public void APointOfTheAxisCloserThanTheSpacingToANode_SelectsTheNode(int along, int aside, bool isNode)
    {
        var road = _network.AddRoad();
        var line = Line(road, At(10_000, 10_000), At(20_000, 10_000));

        var selected = Click(At(10_000 + along, 10_000 + aside));

        Assert.Equal(isNode ? NodeOf(line.Start) : RoadOf(road), selected);
    }

    // CA-H131-2: any node of the network, the nearest to the point of the axis, then the lower id.
    [Theory]
    [InlineData(1_000, 1_100, false)]
    [InlineData(1_100, 1_000, true)]
    [InlineData(1_000, 1_000, false)]
    public void ANodeOfAnotherSection_NearThePointOfTheAxis_IsSelected(int south, int north, bool second)
    {
        Line(_network.AddRoad(), At(10_000, 10_000), At(30_000, 10_000));
        var below = Line(_network.AddRoad(), At(20_000, 10_000 + south), At(20_000, 20_000));
        var above = Line(_network.AddRoad(), At(20_000, 10_000 - north), At(20_000, 2_000));

        Assert.Equal(NodeOf(second ? above.Start : below.Start), Click(At(20_000, 10_000)));
    }

    // CA-H131-3: a selected node shared by two roads selects both.
    [Theory]
    [InlineData(25_000, 10_000, 1)]
    [InlineData(20_000, 15_000, 2)]
    public void WithANodeOfATeeSelected_ASectionOfEitherRoad_IsSelected(int x, int z, int which)
    {
        var tee = Tee();

        var selected = Click(At(x, z), NodeOf(tee.East.Start));

        Assert.Equal(SectionOf(which == 1 ? tee.East : tee.Stem), selected);
    }

    // CA-H131-3: the road, or one of its sections.
    [Fact]
    public void WithARoadOrOneOfItsSectionsSelected_AnotherOfItsSections_IsSelected()
    {
        var tee = Tee();

        Assert.Equal(SectionOf(tee.East), Click(At(25_000, 10_000), RoadOf(tee.Road)));
        Assert.Equal(SectionOf(tee.East), Click(At(25_000, 10_000), SectionOf(tee.West)));
    }

    // CA-H131-3: also a footbridge of the road.
    [Fact]
    public void AFootbridgeOfTheSelectedRoad_IsSelectedAsASection()
    {
        var road = _network.AddRoad();
        var deck = Line(road, At(10_000, 10_000), At(20_000, 10_000), Footbridge);
        Line(road, At(10_000, 20_000), At(20_000, 20_000));

        Assert.Equal(SectionOf(deck), Click(At(15_000, 10_000), RoadOf(road)));
    }

    // CA-H131-3 before CA-H131-4: the selected road wins over a nearer one.
    [Fact]
    public void ASectionOfTheSelectedRoad_BeatsANearerOneOfAnotherRoad()
    {
        var road = _network.AddRoad();
        var own = Line(road, At(10_000, 10_800), At(20_000, 10_800));
        Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000));

        Assert.Equal(SectionOf(own), Click(At(15_000, 10_000), RoadOf(road)));
    }

    // CA-H131-4
    [Fact]
    public void ASectionOfARoadNotSelected_SelectsTheRoad()
    {
        var tee = Tee();
        var other = _network.AddRoad();
        Line(other, At(10_000, 30_000), At(20_000, 30_000));

        Assert.Equal(RoadOf(tee.Road), Click(At(25_000, 10_000)));
        Assert.Equal(RoadOf(other), Click(At(15_000, 30_000), RoadOf(tee.Road)));
    }

    // CA-H131-5
    [Fact]
    public void AFootbridgeOfAnotherRoad_IsSelectedAsASection()
    {
        var deck = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000), Footbridge);

        Assert.Equal(SectionOf(deck), Click(At(15_000, 10_000)));
    }

    // CA-H131-5: a road and a footbridge under the cursor give the road, even farther away.
    [Fact]
    public void ARoadBeatsAFootbridge()
    {
        var road = _network.AddRoad();
        Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000), Footbridge);
        Line(road, At(10_000, 10_800), At(20_000, 10_800));

        Assert.Equal(RoadOf(road), Click(At(15_000, 10_000)));
    }

    // CA-H131-6
    [Fact]
    public void Nothing_UnderTheCursor_ReleasesTheSelection()
    {
        var road = _network.AddRoad();
        Line(road, At(10_000, 10_000), At(20_000, 10_000));

        Assert.Equal(Nothing, Click(At(15_000, 10_000 + ReachMm + 1), RoadOf(road)));
    }

    // CA-H131-7
    [Theory]
    [InlineData(RoadSectionState.Cancelled)]
    [InlineData(RoadSectionState.Split)]
    [InlineData(RoadSectionState.Dismantled)]
    [InlineData(RoadSectionState.Replaced)]
    public void ASectionInAFinalState_AndItsNodes_AreNotSelected(RoadSectionState final)
    {
        var line = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000));
        End(line.Id, final);
        var network = Publish();

        Assert.Equal(Nothing, RoadEditSelection.Click(network, At(15_000, 10_000), Rules, Nothing));
        Assert.Equal(Nothing, RoadEditSelection.Click(network, At(10_000, 10_000), Rules, Nothing));
        Assert.Null(RoadEditSelection.SectionUnder(network, At(15_000, 10_000), RadiusMm));
    }

    // CA-H131-7: a node with another live section is still there.
    [Fact]
    public void ANodeWithALiveSection_IsStillSelected()
    {
        var tee = Tee();
        End(tee.East.Id, RoadSectionState.Cancelled);

        Assert.Equal(NodeOf(tee.East.Start), Click(At(20_000, 10_000)));
    }

    // CA-H131-8: two roads.
    [Theory]
    [InlineData(10_300, false)]
    [InlineData(10_400, false)]
    [InlineData(10_500, true)]
    public void OfTwoRoads_TheNearerAxisWins_ThenTheLowerId(int z, bool second)
    {
        var (first, other) = (_network.AddRoad(), _network.AddRoad());
        Line(first, At(10_000, 10_000), At(20_000, 10_000));
        Line(other, At(10_000, 10_800), At(20_000, 10_800));

        Assert.Equal(RoadOf(second ? other : first), Click(At(15_000, z)));
    }

    // CA-H131-8: two sections of the selected road.
    [Theory]
    [InlineData(10_400, false)]
    [InlineData(10_500, true)]
    public void OfTwoSectionsOfTheSelectedRoad_TheNearerAxisWins_ThenTheLowerId(int z, bool second)
    {
        var road = _network.AddRoad();
        var first = Line(road, At(10_000, 10_000), At(20_000, 10_000));
        var other = Line(road, At(10_000, 10_800), At(20_000, 10_800));

        Assert.Equal(SectionOf(second ? other : first), Click(At(15_000, z), RoadOf(road)));
    }

    // CA-H131-9
    [Fact]
    public void OnAShortSection_TheClickGivesANode_AndPointingGivesTheSection()
    {
        var line = Line(_network.AddRoad(), At(10_000, 10_000), At(13_000, 10_000));
        var network = Publish();

        var clicked = RoadEditSelection.Click(network, At(11_500, 10_000), Rules, Nothing);

        Assert.Equal(NodeOf(line.Start), clicked);
        Assert.Equal(line.Id.Value, RoadEditSelection.SectionUnder(network, At(11_500, 10_000), RadiusMm));
    }

    // CA-H131-9: within the radius plus half the width of the section.
    [Theory]
    [InlineData(ReachMm, true)]
    [InlineData(ReachMm + 1, false)]
    public void PointingAtASection_ReachesHalfItsWidthBeyondTheRadius(int aside, bool found)
    {
        var line = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000));

        var under = RoadEditSelection.SectionUnder(Publish(), At(15_000, 10_000 + aside), RadiusMm);

        Assert.Equal(found ? line.Id.Value : null, under);
    }

    // CA-H131-9: the nearer axis, footbridge or not.
    [Fact]
    public void PointingBetweenARoadAndAFootbridge_GivesTheNearer()
    {
        var deck = Line(_network.AddRoad(), At(10_000, 10_000), At(20_000, 10_000), Footbridge);
        Line(_network.AddRoad(), At(10_000, 10_800), At(20_000, 10_800));

        Assert.Equal(deck.Id.Value, RoadEditSelection.SectionUnder(Publish(), At(15_000, 10_100), RadiusMm));
    }

    private static Mm2 At(int x, int z) => new(x, z);

    private static RoadSelection NodeOf(RoadNodeId node) => new(RoadSelectionKind.Node, node.Value);

    private static RoadSelection SectionOf(Drawn drawn) => new(RoadSelectionKind.Section, drawn.Id.Value);

    private static RoadSelection RoadOf(RoadId road) => new(RoadSelectionKind.Road, road.Value);

    private RoadSelection Click(Mm2 ground, RoadSelection current = default, RoadEditRules? rules = null) =>
        RoadEditSelection.Click(Publish(), ground, rules ?? Rules, current);

    // A road of two sections from west to east, and another one that leaves its middle node to the south.
    private (RoadId Road, Drawn West, Drawn East, Drawn Stem) Tee()
    {
        var road = _network.AddRoad();
        var west = Line(road, At(10_000, 10_000), At(20_000, 10_000));
        var east = Line(road, west.End, At(20_000, 10_000), _network.AddNode(At(30_000, 10_000), 0), At(30_000, 10_000));
        var stem = Line(
            _network.AddRoad(), west.End, At(20_000, 10_000),
            _network.AddNode(At(20_000, 20_000), 0), At(20_000, 20_000));
        return (road, west, east, stem);
    }

    private Drawn Line(RoadId road, Mm2 from, Mm2 to, int type = Path) =>
        Line(road, _network.AddNode(from, 0), from, _network.AddNode(to, 0), to, type);

    private Drawn Line(RoadId road, RoadNodeId start, Mm2 from, RoadNodeId end, Mm2 to, int type = Path)
    {
        var stroke = new Stroke([new StrokePoint(from), new StrokePoint(to)], [default]);
        var id = _network.AddSection(new RoadSectionDraft(
            road, start, end, type, WidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
        return new(id, start, end);
    }

    private void End(RoadSectionId id, RoadSectionState final)
    {
        if (final is RoadSectionState.Dismantled or RoadSectionState.Replaced)
        {
            _network.Transition(id, RoadSectionState.UnderConstruction);
            _network.Transition(id, RoadSectionState.Built);
            _network.Transition(
                id,
                final == RoadSectionState.Dismantled ? RoadSectionState.Dismantling : RoadSectionState.BeingReplaced);
        }

        _network.Transition(id, final);
    }

    private PublishedRoadNetwork Publish()
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(_network));
        registry.Publish(ContextOf(1));
        return Take(registry.View).Shared<PublishedRoadNetwork>()[0];
    }

    private readonly record struct Drawn(RoadSectionId Id, RoadNodeId Start, RoadNodeId End);
}
