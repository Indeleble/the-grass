using System.Linq;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.View;

// Story caminos 038: the footbridges on screen are made again only when the network or the ground under them changes.
public class FootbridgeSightTests
{
    private const int Dirt = 0;
    private const int Deck = 1;
    private const int Metre = 10_000;

    private static readonly FootbridgeShape Shape = new(150, 200);

    private readonly FootbridgeSight _sight = new(Deck, Shape, _ => 0);

    [Fact]
    public void TakeDrawing_BeforeAnyNetwork_HasNothingToDraw() => Assert.Null(_sight.TakeDrawing(null));

    [Fact]
    public void TakeDrawing_ANewNetwork_IsDrawnOnce()
    {
        var network = Publish(Network(Deck));

        var drawing = _sight.TakeDrawing(network);

        Assert.Single(Assert.NotNull(drawing));
        Assert.Null(_sight.TakeDrawing(network));
    }

    // A footbridge that is gone has to be taken off the screen.
    [Fact]
    public void TakeDrawing_ANetworkLeftWithNoFootbridge_DrawsNone()
    {
        _sight.TakeDrawing(Publish(Network(Deck)));

        var drawing = _sight.TakeDrawing(Publish(Network(Dirt)));

        Assert.Empty(Assert.NotNull(drawing));
    }

    [Fact]
    public void TakeDrawing_WithNoFootbridgeType_DrawsNone()
    {
        var sight = new FootbridgeSight(null, Shape, _ => 0);

        Assert.Empty(Assert.NotNull(sight.TakeDrawing(Publish(Network(Dirt)))));
    }

    [Fact]
    public void TakeDrawing_AfterTheReliefChanges_DrawsTheSameNetworkAgain()
    {
        var network = Publish(Network(Deck));
        _sight.TakeDrawing(network);

        _sight.OnChunkApplied(TerrainViewLayers.Relief, 0);

        Assert.Single(Assert.NotNull(_sight.TakeDrawing(network)));
        Assert.Null(_sight.TakeDrawing(network));
    }

    [Fact]
    public void TakeDrawing_AfterAnotherLayerChanges_KeepsWhatIsDrawn()
    {
        var network = Publish(Network(Deck));
        _sight.TakeDrawing(network);

        _sight.OnChunkApplied(TerrainViewLayers.Substrate, 0);

        Assert.Null(_sight.TakeDrawing(network));
    }

    // The mesh of far or sloping ground passes under the sampled height: the foot goes a little into it.
    [Fact]
    public void TakeDrawing_APillar_SinksItsFootIntoTheGround()
    {
        var road = Network(Deck);
        road.RememberPiers(road.SectionIds[0], [new(30_000, new(13_000, 20_000), default)]);

        var mesh = Assert.Single(Assert.NotNull(_sight.TakeDrawing(Publish(road))));

        Assert.Equal(-0.25f, mesh.Vertices.Min(vertex => vertex.Y), 0.001f);
    }

    private static RoadNetwork Network(int type)
    {
        var network = new RoadNetwork(4, 4, 64_000);
        Mm2[] axis = [new(10_000, 20_000), new(19_000, 20_000)];
        var id = network.AddSection(new(
            network.AddRoad(), network.AddNode(axis[0], 2 * Metre), network.AddNode(axis[1], 2 * Metre), type, 3_000,
            RoadPlanMode.Straight, RoadProfileMode.FixedGrade,
            new Stroke([.. axis.Select(point => new StrokePoint(point))], new Primitive[1])));
        network.Transition(id, RoadSectionState.UnderConstruction);
        network.Transition(id, RoadSectionState.Built);

        return network;
    }

    private static PublishedRoadNetwork Publish(RoadNetwork network)
    {
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(network));
        registry.Publish(default(StepContext) with { Step = 1 });
        Assert.True(registry.View.TryTakeNext(out var publication));

        return Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
    }
}
