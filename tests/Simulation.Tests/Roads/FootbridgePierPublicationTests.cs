using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 029c-2: the pillars are read from the network, its publication and a capture alike.
public sealed class FootbridgePierPublicationTests
{
    // Not in the order of their distances: every reader gives them as the network was given them.
    private static readonly FootbridgePier[] Piers =
    [
        new(0, new Mm2(1_000, 10_000), new CellIndex(640)),
        new(890_000, new Mm2(90_000, 10_000), new CellIndex(685)),
        new(400_000, new Mm2(41_000, 10_000), new CellIndex(660)),
    ];

    private readonly RoadNetwork _network = new(4, 4, 64_000);
    private readonly PublisherRegistry _registry = new();
    private readonly RoadSectionId _footbridge;
    private readonly RoadSectionId _plain;
    private long _step;

    public FootbridgePierPublicationTests()
    {
        _registry.Register(new RoadNetworkPublisher(_network));
        _footbridge = AddStraight(10_000);
        _plain = AddStraight(20_000);
        _network.RememberPiers(_footbridge, Piers);
    }

    [Fact]
    public void PiersOf_GivesTheSameInTheSameOrderOnTheThreeReaders()
    {
        var published = Publish();
        var capture = new CaptureRoadReader(published);

        Assert.Equal(Piers, Read(_network, _footbridge));
        Assert.Equal(Piers, published.PiersOf(_footbridge.Value).ToArray());
        Assert.Equal(Piers, Read(capture, _footbridge));
    }

    [Fact]
    public void PiersOf_ASectionWithoutThem_IsEmptyOnTheThreeReaders()
    {
        var published = Publish();
        var capture = new CaptureRoadReader(published);

        Assert.Empty(Read(_network, _plain));
        Assert.Empty(published.PiersOf(_plain.Value).ToArray());
        Assert.Empty(Read(capture, _plain));
    }

    [Fact]
    public void Publish_AfterNewPiers_SharesThemAndWithoutChangesTheSameObject()
    {
        var first = Publish();
        Assert.Same(first, Publish());

        _network.RememberPiers(_plain, [Piers[1]]);
        var second = Publish();

        Assert.NotSame(first, second);
        Assert.Equal([Piers[1]], second.PiersOf(_plain.Value).ToArray());
        Assert.Empty(first.PiersOf(_plain.Value).ToArray());
    }

    // The network a build is checked against reads the pillars of the sections it already has.
    [Fact]
    public void PiersOf_TheNetworkAsABuildWillLeaveIt_KeepsThoseOfTheNetwork()
    {
        var asBuilt = new NetworkAsBuilt(
            _network, new([], new System.Collections.Generic.Dictionary<
                RoadSectionId, System.Collections.Generic.IReadOnlyList<RoadSectionDraft>>(), [Draft(30_000)]));

        Assert.Equal(Piers, Read(asBuilt, _footbridge));
        Assert.Empty(Read(asBuilt, new(_plain.Value + 1)));
    }

    // A command that lays sections again plans over the network without them, with the pillars of the others.
    [Fact]
    public void PiersOf_TheNetworkWithoutOtherSections_KeepsThem()
    {
        var again = new RoadSectionsAgain(
            _network, new FakeRoadOrders(), TestTerrain.Of((_, _) => 0), RoadRulesOfData.Rules);

        var readers = again.ReadersWithout([_network.Section(_plain)]);

        Assert.Equal(Piers, Read(readers.Roads, _footbridge));
    }

    // Through the interface, which is what a plan evaluator reads.
    private static FootbridgePier[] Read(IRoadNetworkReader reader, RoadSectionId id) => reader.PiersOf(id).ToArray();

    private RoadSectionId AddStraight(int z) => _network.AddSection(Draft(z));

    private RoadSectionDraft Draft(int z)
    {
        var (start, end) = (new Mm2(1_000, z), new Mm2(90_000, z));

        return new(
            _network.AddRoad(), _network.AddNode(start, 15), _network.AddNode(end, 25), 1, 2_000,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([new(start), new(end)], [new Primitive(0)]));
    }

    private PublishedRoadNetwork Publish()
    {
        _registry.Publish(default(StepContext) with { Step = ++_step });
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var published = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        _registry.View.Release(publication);

        return published;
    }
}
