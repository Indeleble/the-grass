using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 045: the magnet of the valley reads the network of the last publication the view took.</summary>
public class RoadMagnetNetworkTapTests
{
    private readonly RoadNetwork _network = new(4, 4, 32_000);
    private readonly PublisherRegistry _registry = new();
    private readonly RoadMagnetNetworkTap _tap;

    public RoadMagnetNetworkTapTests()
    {
        _network.AddNode(new Mm2(10_000, 10_000), 0);
        _registry.Register(new RoadNetworkPublisher(_network));
        _tap = new RoadMagnetNetworkTap(_registry.View);
    }

    // CA-H045-1: before the first publication there is no network.
    [Fact]
    public void BeforeAnyPublication_ThereIsNoNetwork()
    {
        Assert.Null(_tap.Network);
    }

    // CA-H045-1: the network of the publication taken, kept after it is given back.
    [Fact]
    public void TakenPublication_GivesItsNetwork_AlsoAfterItIsReleased()
    {
        _registry.Publish(ContextOf(1));

        var publication = Take(_tap);
        var network = publication.Shared<PublishedRoadNetwork>()[0];
        _tap.Release(publication);

        Assert.Same(network, _tap.Network);
    }

    // The tap is transparent: what the view says passes through it.
    [Fact]
    public void NothingPublished_TakesNothing()
    {
        Assert.False(_tap.TryTakeNext(out _));
        Assert.Same(_registry.View.GameState, _tap.GameState);
    }
}
