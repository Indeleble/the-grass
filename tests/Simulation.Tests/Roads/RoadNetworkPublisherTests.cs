using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story herramientas-de-trazado 013a: the road network as an immutable object of the publication.
public sealed class RoadNetworkPublisherTests
{
    private const int Chunks = 4;
    private const int ChunkSideMm = 64_000;
    private const int Width = 4_000;

    private static readonly Mm2 West = new(10_000, 100_000);
    private static readonly Mm2 Centre = new(100_000, 100_000);
    private static readonly Mm2 East = new(200_000, 100_000);
    private static readonly Mm2 South = new(100_000, 220_000);

    private readonly RoadNetwork _network = new(Chunks, Chunks, ChunkSideMm);
    private readonly PublisherRegistry _registry = new();
    private readonly RoadNodeId _west, _centre, _east, _south;
    private readonly RoadId _mainRoad, _branch;
    private readonly RoadSectionId _westSection, _eastSection, _branchSection;
    private long _step;

    // Two roads and a junction of three sections at the centre; the branch is an arc.
    public RoadNetworkPublisherTests()
    {
        _registry.Register(new RoadNetworkPublisher(_network));
        (_mainRoad, _branch) = (_network.AddRoad(), _network.AddRoad());
        _west = _network.AddNode(West, 10);
        _centre = _network.AddNode(Centre, 20);
        _east = _network.AddNode(East, 30);
        _south = _network.AddNode(South, 40);
        _westSection = Add(_mainRoad, (_west, West), (_centre, Centre));
        _eastSection = Add(_mainRoad, (_centre, Centre), (_east, East));
        _branchSection = _network.AddSection(new(
            _branch, _centre, _south, 3, 2_500, RoadPlanMode.Curve, RoadProfileMode.FixedGrade,
            new Stroke([new(Centre), new(South)], [new Primitive(5_000)])));
    }

    [Fact]
    public void Publish_SharesTheNodesInAscendingOrder()
    {
        var published = Publish();

        Assert.Equal(
            [
                new(_west.Value, West, 10),
                new(_centre.Value, Centre, 20),
                new(_east.Value, East, 30),
                new(_south.Value, South, 40),
            ],
            published.Nodes);
    }

    [Fact]
    public void Publish_SharesTheSectionsWithTheirRoadNodesWidthAndModes()
    {
        var published = Publish();

        Assert.Equal(
            [_westSection.Value, _eastSection.Value, _branchSection.Value],
            published.Sections.Select(section => section.Id));
        Assert.Equal(
            new(
                _branchSection.Value, _branch.Value, _centre.Value, _south.Value, 3, 2_500,
                PublishedRoadPlanMode.Curve, PublishedRoadProfileMode.FixedGrade,
                PublishedRoadSectionState.ConfirmedNotStarted, false, false),
            published.Section(_branchSection.Value));
    }

    [Fact]
    public void Publish_SharesTheSampledAxisInMillimetres()
    {
        var published = Publish();

        var expected = new Mm2[ArcSampling.ChordCount(Centre, South, 5_000) + 1];
        ArcSampling.WriteVertices(Centre, South, 5_000, expected);
        Assert.Equal(expected, published.Axis(_branchSection.Value).ToArray());
    }

    [Fact]
    public void StateOf_EveryStateOfASection_HasItsOwnPublishedValue()
    {
        var states = Enum.GetValues<RoadSectionState>();

        Assert.Equal(
            states.Select(state => state.ToString()),
            states.Select(state => RoadNetworkPublisher.StateOf(state).ToString()));
        Assert.Equal(states.Length, Enum.GetValues<PublishedRoadSectionState>().Length);
    }

    [Theory]
    [InlineData(typeof(RoadPlanMode), typeof(PublishedRoadPlanMode))]
    [InlineData(typeof(RoadProfileMode), typeof(PublishedRoadProfileMode))]
    public void PublishedModes_HaveTheNamesAndValuesOfTheModesOfTheState(Type ofState, Type published)
    {
        Assert.Equal(Enum.GetNames(ofState), Enum.GetNames(published));
        Assert.Equal(Enum.GetValuesAsUnderlyingType(ofState), Enum.GetValuesAsUnderlyingType(published));
    }

    [Fact]
    public void Publish_SharesTheStateAndWhetherTheWorksHaveStarted()
    {
        _network.Transition(_westSection, RoadSectionState.UnderConstruction);
        _network.Transition(_westSection, RoadSectionState.Blocked);

        var published = Publish();

        var started = published.Section(_westSection.Value);
        Assert.Equal((PublishedRoadSectionState.Blocked, true), (started.State, started.HasStarted));
        var waiting = published.Section(_eastSection.Value);
        Assert.Equal((PublishedRoadSectionState.ConfirmedNotStarted, false), (waiting.State, waiting.HasStarted));
    }

    [Fact]
    public void Publish_SharesTheTypeOfEachSection()
    {
        var published = Publish();

        Assert.Equal([0, 0, 3], published.Sections.Select(section => section.TypeId));
    }

    [Fact]
    public void Queries_GiveWhatTheReaderOfTheStateGives()
    {
        _network.Transition(_eastSection, RoadSectionState.Cancelled);
        var reader = _network;

        var published = Publish();

        foreach (var node in published.Nodes)
        {
            var expected = reader.Node(new(node.Id));
            Assert.Equal((expected.Position, expected.HeightTenthMm), (node.Position, node.HeightTenthMm));
            Assert.Equal(node, published.Node(node.Id));
        }

        foreach (var id in _network.SectionIds)
        {
            var expected = reader.Section(id);
            var section = published.Section(id.Value);
            Assert.Equal(
                (expected.Road.Value, expected.Start.Value, expected.End.Value, expected.TypeId, expected.WidthMm),
                (section.Road, section.Start, section.End, section.TypeId, section.WidthMm));
            Assert.Equal(expected.Condition.State.ToString(), section.State.ToString());
            Assert.Equal(reader.Axis(id).ToArray(), published.Axis(id.Value).ToArray());
        }
    }

    // Boxes on chunk borders, inside one chunk, over several and beyond the map.
    [Theory]
    [InlineData(0, 0, 256_000, 256_000)]
    [InlineData(-50_000, -50_000, 500_000, 500_000)]
    [InlineData(0, 70_000, 40_000, 110_000)]
    [InlineData(128_000, 64_000, 128_000, 128_000)]
    [InlineData(70_000, 200_000, 120_000, 250_000)]
    [InlineData(200_000, 0, 250_000, 30_000)]
    public void SectionsNear_GivesWhatTheReaderOfTheStateGivesInTheSameOrder(int minX, int minZ, int maxX, int maxZ)
    {
        _network.Transition(_westSection, RoadSectionState.Cancelled);
        var (min, max) = (new Mm2(minX, minZ), new Mm2(maxX, maxZ));

        var published = Publish();

        Assert.Equal(_network.SectionsNear(min, max).Select(id => id.Value), published.SectionsNear(min, max));
    }

    [Fact]
    public void Queries_ForAnIdThatIsNotPublished_Throw()
    {
        var published = Publish();

        Assert.Throws<InvalidOperationException>(() => published.Node(999));
        Assert.Throws<InvalidOperationException>(() => published.Section(999));
        Assert.Throws<InvalidOperationException>(() => published.Axis(999));
    }

    [Fact]
    public void Publish_WithoutChanges_SharesTheSameReference()
    {
        var first = Publish();

        Assert.Same(first, Publish());
    }

    [Fact]
    public void Publish_AfterANewSection_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        var added = Add(_mainRoad, (_east, East), (_south, South));
        var second = Publish();

        Assert.NotSame(first, second);
        Assert.Equal(3, first.Sections.Count);
        Assert.Equal(added.Value, second.Sections[^1].Id);
    }

    [Fact]
    public void Publish_AfterAChangeOfState_SharesANewObjectAndThePreviousDoesNotChange()
    {
        var first = Publish();

        _network.Transition(_westSection, RoadSectionState.UnderConstruction);
        var second = Publish();

        Assert.Equal(PublishedRoadSectionState.ConfirmedNotStarted, first.Section(_westSection.Value).State);
        Assert.Equal(PublishedRoadSectionState.UnderConstruction, second.Section(_westSection.Value).State);
    }

    [Fact]
    public void Publish_AfterTheWaterCutsASection_SharesANewObject()
    {
        _network.Transition(_westSection, RoadSectionState.UnderConstruction);
        _network.Transition(_westSection, RoadSectionState.Built);
        _network.Transition(_westSection, RoadSectionState.Dismantling);
        var first = Publish();

        _network.SetWaterCut(_westSection, isCut: true);
        var second = Publish();

        Assert.False(first.Section(_westSection.Value).IsCut);
        Assert.True(second.Section(_westSection.Value).IsCut);
    }

    [Fact]
    public void Publish_AfterASectionTakesOrGivesUpItsOrder_SharesIt()
    {
        var first = Publish();

        _network.RememberWorkOrder(_westSection, new WorkOrderId(7));
        var second = Publish();
        _network.ForgetWorkOrder(_westSection);
        var third = Publish();

        Assert.Equal(
            [null, 7, null],
            new[] { first, second, third }.Select(network => network.Section(_westSection.Value).WorkOrder));
    }

    [Fact]
    public void Publish_AfterANewNode_SharesANewObject()
    {
        var first = Publish();

        var added = _network.AddNode(new(30_000, 30_000), 50);

        Assert.Equal(added.Value, Publish().Nodes[^1].Id);
        Assert.Equal(4, first.Nodes.Count);
    }

    [Fact]
    public void Publish_AfterASectionIsRemoved_SharesANewObjectWithoutIt()
    {
        Publish();

        _network.RemoveSection(_eastSection);

        Assert.Equal([_westSection.Value, _branchSection.Value], Publish().Sections.Select(section => section.Id));
    }

    [Fact]
    public void Publish_AfterALoad_SharesTheLoadedNetwork()
    {
        var types = new RoadTypes();
        var loaded = RoadNetwork.Create(Chunks, Chunks, ChunkSideMm, types, RoadRulesOfData.Rules);
        var registry = new PublisherRegistry();
        registry.Register(new RoadNetworkPublisher(loaded));
        Assert.Empty(PublishOn(registry).Sections);

        loaded.ImportState(new CanonicalReader(Export(_network)), 2, new TypesLoadContext(types));
        loaded.RebuildDerived(new TypesLoadContext(types));
        var published = PublishOn(registry);

        Assert.Equal(3, published.Sections.Count);
        Assert.Equal(_network.Axis(_branchSection).ToArray(), published.Axis(_branchSection.Value).ToArray());
    }

    [Fact]
    public void Publish_DoesNotChangeTheStateThatIsHashedAndSaved()
    {
        var before = Export(_network);

        Publish();
        Publish();

        Assert.Equal(before, Export(_network));
    }

    [Fact]
    public void ThePublishedNetwork_IsNotSaved()
    {
        Assert.False(typeof(ISavableState).IsAssignableFrom(typeof(PublishedRoadNetwork)));
        Assert.False(typeof(ISavableState).IsAssignableFrom(typeof(RoadNetworkPublisher)));
    }

    [Fact]
    public void Constructor_WithoutANetwork_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new RoadNetworkPublisher(null!));

    private static byte[] Export(RoadNetwork network)
    {
        var writer = new CanonicalWriter();
        network.WriteState(writer, new RoadTypes());

        return writer.WrittenBytes.ToArray();
    }

    private RoadSectionId Add(RoadId road, (RoadNodeId Id, Mm2 At) start, (RoadNodeId Id, Mm2 At) end) =>
        _network.AddSection(new(
            road, start.Id, end.Id, 0, Width, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(start.At), new(end.At)], [default(Primitive)])));

    private PublishedRoadNetwork Publish() => PublishOn(_registry);

    private PublishedRoadNetwork PublishOn(PublisherRegistry registry)
    {
        var context = default(StepContext) with { Step = ++_step };
        registry.Publish(in context);
        Assert.True(registry.View.TryTakeNext(out var publication));
        var published = Assert.Single(publication.Shared<PublishedRoadNetwork>().ToArray());
        registry.View.Release(publication);

        return published;
    }

    private sealed class TypesLoadContext(RoadTypes types) : ILoadContext
    {
        public ContentIdResolver Resolver { get; } = ResolverOf(types);

        public SaveHeader Header => throw new NotSupportedException("This test gives no header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            Resolver.Resolve("roads.network", table, savedTextIds);

        private static ContentIdResolver ResolverOf(RoadTypes types)
        {
            var resolver = new ContentIdResolver(new ContentAliasTable([]));
            resolver.Register("road_types", types);

            return resolver;
        }
    }

    private sealed class RoadTypes : IContentTable<int>
    {
        public int Count => 4;

        public bool Contains(int id) => id is >= 0 and < 4;

        public int IdOf(string textId) => textId[^1] - '0';

        public int Get(int id) => id;

        public string TextIdOf(int id) => $"road_{id}";

        public string OriginOf(int id) => "base";
    }
}
