using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story caminos 010b-2: the network as a reader, the order of each section and the readers of the state.
public sealed class RoadNetworkReaderTests
{
    private const int Chunks = 4;
    private const int ChunkSideMm = 64_000;
    private const int Width = 4_000;

    [Fact]
    public void Axis_OfAnArc_IsSampledFromTheStartNodeToTheEndNode()
    {
        var network = Network(out var road);
        var (start, end) = (new Mm2(10_000, 10_000), new Mm2(50_000, 10_000));
        var section = Add(network, road, start, end, sagittaMm: 5_000);

        var axis = ((IRoadNetworkReader)network).Axis(section).ToArray();

        var expected = new Mm2[ArcSampling.ChordCount(start, end, 5_000) + 1];
        ArcSampling.WriteVertices(start, end, 5_000, expected);
        Assert.True(expected.Length > 2);
        Assert.Equal(expected, axis);
    }

    [Fact]
    public void Axis_AfterAnEarlierSectionIsRemoved_IsStillItsOwn()
    {
        var network = Network(out var road);
        var first = Add(network, road, new(10_000, 10_000), new(20_000, 10_000));
        var second = Add(network, road, new(10_000, 30_000), new(20_000, 30_000));

        network.RemoveSection(first);

        Assert.Equal([new Mm2(10_000, 30_000), new Mm2(20_000, 30_000)], network.Axis(second).ToArray());
    }

    [Fact]
    public void SectionsNear_ABoxOverSeveralChunks_GivesEachSectionOnceInAscendingOrder()
    {
        var network = Network(out var road);
        var east = Add(network, road, new(70_000, 10_000), new(120_000, 10_000));
        var across = Add(network, road, new(10_000, 20_000), new(200_000, 20_000));
        var west = Add(network, road, new(10_000, 30_000), new(20_000, 30_000));

        var near = network.SectionsNear(new(0, 0), new(130_000, 40_000));

        Assert.Equal([east, across, west], near);
    }

    [Fact]
    public void SectionsNear_ABoxAwayFromEveryChunkOfASection_LeavesItOut()
    {
        var network = Network(out var road);
        Add(network, road, new(10_000, 10_000), new(20_000, 10_000));

        Assert.Empty(network.SectionsNear(new(200_000, 200_000), new(210_000, 210_000)));
    }

    // A chunk includes its borders, and a box may reach beyond the map.
    [Theory]
    [InlineData(64_000, 0, 64_000, 1_000)]
    [InlineData(-50_000, -50_000, 500_000, 500_000)]
    public void SectionsNear_ABoxThatTouchesTheAxis_GivesTheSection(int minX, int minZ, int maxX, int maxZ)
    {
        var network = Network(out var road);
        var section = Add(network, road, new(64_000, 0), new(64_000, 10_000));

        Assert.Equal([section], network.SectionsNear(new(minX, minZ), new(maxX, maxZ)));
    }

    [Fact]
    public void SectionsNear_ASectionInAFinalState_LeavesItOut()
    {
        var network = Network(out var road);
        var cancelled = Add(network, road, new(10_000, 10_000), new(20_000, 10_000));
        var live = Add(network, road, new(10_000, 30_000), new(20_000, 30_000));

        network.Transition(cancelled, RoadSectionState.Cancelled);

        Assert.Equal([live], network.SectionsNear(new(0, 0), new(60_000, 60_000)));
    }

    [Fact]
    public void WorkOrderOf_ANewSection_IsNone()
    {
        var network = Network(out var road);
        var section = Add(network, road, new(10_000, 10_000), new(20_000, 10_000));

        Assert.Null(network.WorkOrderOf(section));
    }

    [Fact]
    public void RememberWorkOrder_IsKeptPerSectionAndWritten()
    {
        var network = Network(out var road);
        var first = Add(network, road, new(10_000, 10_000), new(20_000, 10_000));
        var second = Add(network, road, new(10_000, 30_000), new(20_000, 30_000));
        var before = Export(network);

        network.RememberWorkOrder(second, new WorkOrderId(7));
        var withSeven = Export(network);
        network.RememberWorkOrder(second, new WorkOrderId(8));

        Assert.Null(network.WorkOrderOf(first));
        Assert.Equal(new WorkOrderId(8), network.WorkOrderOf(second));
        Assert.NotEqual(before, withSeven);
        Assert.NotEqual(withSeven, Export(network));
    }

    [Fact]
    public void RemoveSection_ForgetsItsWorkOrder()
    {
        var network = Network(out var road);
        var first = Add(network, road, new(10_000, 10_000), new(20_000, 10_000));
        var second = Add(network, road, new(10_000, 30_000), new(20_000, 30_000));
        network.RememberWorkOrder(first, new WorkOrderId(7));

        network.RemoveSection(first);

        Assert.Null(network.WorkOrderOf(second));
        Assert.Throws<InvalidOperationException>(() => network.WorkOrderOf(first));
    }

    [Fact]
    public void WorkOrderPort_IsAlsoAnEarthworksReader()
    {
        Assert.True(typeof(IRoadEarthworksReader).IsAssignableFrom(typeof(IRoadWorkOrders)));
    }

    // A plan that crosses a road, so that the evaluator reads the network, the terrain and the earthworks.
    [Fact]
    public void Evaluate_OverTheReadersOfTheState_GivesWhatItGivesOverTestReaders()
    {
        var (start, end) = (new Mm2(80_000, 100_000), new Mm2(120_000, 100_000));
        var network = Network(out var road);
        var existing = Add(network, road, start, end);
        network.Transition(existing, RoadSectionState.UnderConstruction);
        network.Transition(existing, RoadSectionState.Built);
        var testNetwork = new RoadTestNetwork();
        testNetwork.AddSection(start, 0, end, 0, Width, RoadProfileMode.FollowTerrain);
        var (askedOfState, askedOfDoubles) = (new TestEarthworks(5_000), new TestEarthworks(5_000));
        var plan = new RoadPlan(
        [
            new(new Stroke([new(new(100_000, 80_000)), new(new(100_000, 120_000))], [default(Primitive)]), Width),
        ]);

        var fromState = Evaluate(plan, new RoadStateReaders(network, TestTerrain.Flat, askedOfState));
        var fromDoubles = Evaluate(plan, new RoadTestWorld(testNetwork, TestTerrain.Flat, askedOfDoubles));

        Assert.NotEmpty(fromState.Costs);
        Assert.Equal(fromDoubles.Fingerprint(), fromState.Fingerprint());

        // The platform of the junction shows that the existing road was read.
        // One piece on each side of the crossed road.
        Assert.Equal(2, askedOfState.Asked.Count);
        Assert.All(askedOfState.Asked, asked => Assert.NotEmpty(asked.Platforms));
        Assert.Equal(
            askedOfDoubles.Asked.SelectMany(asked => asked.Strip), askedOfState.Asked.SelectMany(asked => asked.Strip));
    }

    private static PlanEvaluation Evaluate(RoadPlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new RoadPlanEvaluator(RoadRulesOfData.Rules).Evaluate(plan, world, evaluation);
        return evaluation;
    }

    private static RoadNetwork Network(out RoadId road)
    {
        var network = new RoadNetwork(Chunks, Chunks, ChunkSideMm);
        road = network.AddRoad();
        return network;
    }

    private static RoadSectionId Add(RoadNetwork network, RoadId road, Mm2 start, Mm2 end, int sagittaMm = 0)
    {
        var from = network.AddNode(start, 0);
        var to = network.AddNode(end, 0);
        var stroke = new Stroke([new(start), new(end)], [new Primitive(sagittaMm)]);

        return network.AddSection(
            new(road, from, to, 0, Width, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain, stroke));
    }

    private static byte[] Export(RoadNetwork network)
    {
        var writer = new CanonicalWriter();
        network.WriteState(writer, new OneRoadType());
        return writer.WrittenBytes.ToArray();
    }

    private sealed class OneRoadType : IContentTable<int>
    {
        public int Count => 1;

        public bool Contains(int id) => id == 0;

        public int IdOf(string textId) => 0;

        public int Get(int id) => id;

        public string TextIdOf(int id) => "dirt_road";

        public string OriginOf(int id) => "base";
    }
}
