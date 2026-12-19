using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.World.Terraforming;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Publication;

// CA-H018b1a-3 (risk 7 of the specialist): the capture signature compares the published network and earthworks by
// reference, so the publishers must give the same object for as long as nothing they hold changes. If they gave a
// new one each step, a plan would be re-queried every step.
public sealed class SignatureStabilityTests
{
    private const int Chunks = 4;
    private const int ChunkSideMm = 64_000;
    private const int Steps = 5;

    private readonly PublisherRegistry _registry = new();
    private readonly RoadNetwork _network = new(Chunks, Chunks, ChunkSideMm);
    private long _step;

    public SignatureStabilityTests()
    {
        var resources = new ResourceState(SurplusDoubles.Catalogue);
        _registry.Register(new RoadNetworkPublisher(_network));
        _registry.Register(new EarthworksPublisher(
            new WorkOrders(new WorkOrderSaveContent(SurplusDoubles.Catalogue, ["silt"], ["stone"])),
            SurplusDoubles.Empty(resources),
            () => []));
    }

    [Fact]
    public void Publish_StepAfterStepWithNothingChanged_GivesTheSameNetworkAndTheSameEarthworks()
    {
        var (network, earthworks) = PublishOneStep();

        for (var step = 0; step < Steps; step++)
        {
            var (nextNetwork, nextEarthworks) = PublishOneStep();

            Assert.Same(network, nextNetwork);
            Assert.Same(earthworks, nextEarthworks);
        }
    }

    [Fact]
    public void Publish_AfterTheNetworkChanges_GivesANewNetworkButTheSameEarthworks()
    {
        var (network, earthworks) = PublishOneStep();

        _network.AddNode(new Mm2(10_000, 10_000), 10);
        var (nextNetwork, nextEarthworks) = PublishOneStep();

        Assert.NotSame(network, nextNetwork);
        Assert.Same(earthworks, nextEarthworks);
    }

    private (PublishedRoadNetwork Network, PublishedEarthworks Earthworks) PublishOneStep()
    {
        var context = default(StepContext) with { Step = ++_step };
        _registry.Publish(in context);
        Assert.True(_registry.View.TryTakeNext(out var publication));
        var network = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        var earthworks = Assert.Single(publication.Shared<PublishedEarthworks>().ToArray());
        _registry.View.Release(publication);

        return (network, earthworks);
    }
}
