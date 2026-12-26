using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

/// <summary>Story montaje-019a-2: the roads as terraforming reads them, from the network and the order of each section.
/// </summary>
public sealed class RoadFootprintsTests
{
    private const int Side = 128;
    private const int Row = 49;
    private const int GroundUnits = 700;
    private const int RoadWidthMm = 4_000;
    private const int Deck = 1;

    // CA-MON019a2-4
    [Fact]
    public void At_ACellOfTheFootprintOfALiveSectionWithAnOrder_GivesItWithItsGroupStatusStripGradeAndNodes()
    {
        var world = new World();
        var id = world.Add(40_000, 80_000, Footprint(Cell(30, Row - 2), Cell(30, Row), Cell(30, Row + 1)), [Target(30, Row, 50)]);

        var found = Assert.Single(world.Footprints.At(Cell(30, Row)));

        var section = world.Network.Section(id);
        Assert.Equal(id.Value, found.SegmentId);
        Assert.Equal(new RoadGroupId(section.Road.Value), found.Group);
        Assert.Equal(RoadSegmentStatus.NotStarted, found.Status);
        Assert.Equal([Cell(30, Row - 2), Cell(30, Row), Cell(30, Row + 1)], found.Footprint);
        Assert.Contains(Cell(30, Row), found.Strip);
        Assert.Contains(Cell(30, Row + 1), found.Strip);
        Assert.DoesNotContain(Cell(30, Row - 2), found.Strip);
        Assert.Equal([section.Start.Value, section.End.Value], found.Nodes);
    }

    // CA-MON019a2-4: the strip of the section is in ascending order of cell, as the order of the cells of a strip is.
    [Fact]
    public void At_TheStripIsInAscendingOrderOfCell()
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);

        var found = Assert.Single(world.Footprints.At(Cell(30, Row)));

        Assert.Equal(found.Strip.OrderBy(cell => cell.Value), found.Strip);
        Assert.Equal(found.Strip, found.PlannedGrade.Select(grade => grade.Cell));
    }

    // CA-MON019a2-4: the level an order gives a cell is the one it will end at.
    [Fact]
    public void At_TheGradeOfACellTheOrderChanges_IsItsTarget()
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);

        var found = Assert.Single(world.Footprints.At(Cell(30, Row)));

        Assert.Equal(new Elevation(50), Assert.Single(found.PlannedGrade, grade => grade.Cell == Cell(30, Row)).Target);
    }

    // CA-MON019a2-4: a cell of the strip the order leaves as it is takes the surface of the cell.
    [Fact]
    public void At_TheGradeOfACellTheOrderDoesNotChange_IsTheSurface()
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);

        var found = Assert.Single(world.Footprints.At(Cell(30, Row)));

        var untouched = Assert.Single(found.PlannedGrade, grade => grade.Cell == Cell(30, Row + 1));
        Assert.Equal(new Elevation(GroundUnits), untouched.Target);
    }

    // CA-MON019a2-4 [PREGUNTA: aplicada la recomendada]: a cell another section of the road plans is shared with the
    // one of the lowest id that does.
    [Fact]
    public void At_ACellOnlyAnotherSectionOfTheRoadPlans_TakesItsTarget()
    {
        var world = new World();
        var first = world.Add(40_000, 60_000, Footprint(Cell(29, Row)), [Target(28, Row, 40)]);
        var second = world.Add(60_000, 80_000, Footprint(Cell(29, Row)), [Target(29, Row, 60)], sameRoad: true);

        var found = world.Footprints.At(Cell(29, Row));

        Assert.Equal([first.Value, second.Value], found.Select(segment => segment.SegmentId));
        var shared = Assert.Single(found[0].PlannedGrade, grade => grade.Cell == Cell(29, Row));
        Assert.Equal(new Elevation(60), shared.Target);
    }

    // CA-MON019a2-4
    [Fact]
    public void At_ACellOutsideEveryFootprint_GivesNothing()
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);

        Assert.Empty(world.Footprints.At(Cell(30, Row + 10)));
    }

    // CA-MON019a2-4
    [Fact]
    public void At_ASectionInAFinalState_DoesNotAppear()
    {
        var world = new World();
        var id = world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);
        world.Network.Transition(id, RoadSectionState.Cancelled);

        Assert.Empty(world.Footprints.At(Cell(30, Row)));
    }

    // CA-MON019a2-4
    [Fact]
    public void At_ASectionWithoutAnOrder_DoesNotAppear()
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [], withOrder: false);

        Assert.Empty(world.Footprints.At(Cell(30, Row)));
    }

    // CA-MON019a2-4: by ascending id, whatever the road each belongs to.
    [Fact]
    public void At_SectionsOfTwoRoadsOnTheSameCell_ComeByAscendingId()
    {
        var world = new World();
        var first = world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);
        var second = world.Add(50_000, 70_000, Footprint(Cell(30, Row)), [Target(30, Row, 70)]);

        var found = world.Footprints.At(Cell(30, Row));

        Assert.Equal([first.Value, second.Value], found.Select(segment => segment.SegmentId));
        Assert.NotEqual(found[0].Group, found[1].Group);
    }

    // CA-MON019a2-4 [PREGUNTA: aplicada la recomendada]: a blocked section keeps what it was, a cut one is built, and
    // one being taken apart is under works on a built road.
    [Theory]
    [InlineData(new[] { RoadSectionState.UnderConstruction }, RoadSegmentStatus.UnderConstruction)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built }, RoadSegmentStatus.Built)]
    [InlineData(new[] { RoadSectionState.Blocked }, RoadSegmentStatus.NotStarted)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Blocked }, RoadSegmentStatus.UnderConstruction)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Cut }, RoadSegmentStatus.Built)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.BeingReplaced }, RoadSegmentStatus.Replacing)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Dismantling }, RoadSegmentStatus.Replacing)]
    public void At_TheStatusFollowsTheStateOfTheSection(RoadSectionState[] path, RoadSegmentStatus expected)
    {
        var world = new World();
        var id = world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);
        foreach (var state in path)
        {
            world.Network.Transition(id, state);
        }

        Assert.Equal(expected, Assert.Single(world.Footprints.At(Cell(30, Row))).Status);
    }

    // CA-H146-1: a section that has begun its works is seen without any order, over its strip.
    [Theory]
    [InlineData(new[] { RoadSectionState.UnderConstruction }, RoadSegmentStatus.UnderConstruction)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built }, RoadSegmentStatus.Built)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Cut }, RoadSegmentStatus.Built)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.BeingReplaced }, RoadSegmentStatus.Replacing)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Dismantling }, RoadSegmentStatus.Replacing)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Blocked }, RoadSegmentStatus.UnderConstruction)]
    public void At_ABegunSectionWithoutAnOrder_GivesItsStripAsFootprintAndStrip(
        RoadSectionState[] path, RoadSegmentStatus expected)
    {
        var world = new World();
        var id = world.Add(40_000, 80_000, Footprint(), [], withOrder: false, path: path);

        var found = Assert.Single(world.Footprints.At(Cell(30, Row)));

        var section = world.Network.Section(id);
        Assert.Equal(id.Value, found.SegmentId);
        Assert.Equal(new RoadGroupId(section.Road.Value), found.Group);
        Assert.Equal(expected, found.Status);
        Assert.Contains(Cell(30, Row + 1), found.Strip);
        Assert.Equal(found.Strip, found.Footprint);
        Assert.Equal(found.Strip, found.PlannedGrade.Select(grade => grade.Cell));
        Assert.Equal([section.Start.Value, section.End.Value], found.Nodes);
    }

    // CA-H146-2: the level of each cell is the one another section of the road plans, else the ground.
    [Fact]
    public void At_TheGradeOfABegunSectionWithoutAnOrder_IsTheOneOfItsRoadElseTheGround()
    {
        var world = new World();
        var bare = world.Add(40_000, 60_000, Footprint(), [], withOrder: false, path: [RoadSectionState.UnderConstruction]);
        world.Add(60_000, 80_000, Footprint(Cell(29, Row)), [Target(29, Row, 60)], sameRoad: true);
        world.Add(70_000, 80_000, Footprint(Cell(29, Row)), [Target(29, Row, 90)], sameRoad: true);

        var found = world.Footprints.At(Cell(29, Row)).Single(segment => segment.SegmentId == bare.Value);

        Assert.Equal(new Elevation(60), Assert.Single(found.PlannedGrade, grade => grade.Cell == Cell(29, Row)).Target);
        Assert.Equal(
            new Elevation(GroundUnits), Assert.Single(found.PlannedGrade, grade => grade.Cell == Cell(25, Row)).Target);
    }

    // CA-H146-3
    [Theory]
    [InlineData(new RoadSectionState[0])]
    [InlineData(new[] { RoadSectionState.Blocked })]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Cancelled })]
    public void At_ASectionWithoutAnOrderNotBegunOrEnded_DoesNotAppear(RoadSectionState[] path)
    {
        var world = new World();
        world.Add(40_000, 80_000, Footprint(), [], withOrder: false, path: path);

        Assert.Empty(world.Footprints.At(Cell(30, Row)));
    }

    // CA-H146-3: a section that was split is in a final state.
    [Fact]
    public void At_ASplitSection_DoesNotAppear()
    {
        var world = new World();
        var id = world.Add(
            40_000, 80_000, Footprint(), [], withOrder: false,
            path: [RoadSectionState.UnderConstruction, RoadSectionState.Built]);
        var section = world.Network.Section(id);
        var middle = world.Network.AddNode(new Mm2(60_000, (Row * 2_000) + 2_000), 0);
        var parts = world.Network.Split(id, [
            World.Draft(section.Road, section.Start, middle, 40_000, 60_000),
            World.Draft(section.Road, middle, section.End, 60_000, 80_000),
        ]);

        var found = world.Footprints.At(Cell(24, Row));

        Assert.Equal([parts[0].Value], found.Select(segment => segment.SegmentId));
    }

    // CA-H146-6: a footbridge takes no ground below its deck; the road passing under it does.
    [Fact]
    public void At_AFootbridgeWithoutAnOrder_DoesNotAppearAndTheRoadBelowItDoes()
    {
        var world = new World();
        RoadSectionState[] built = [RoadSectionState.UnderConstruction, RoadSectionState.Built];
        var road = world.Add(40_000, 80_000, Footprint(), [], withOrder: false, path: built);
        world.Add(40_000, 80_000, Footprint(), [], withOrder: false, path: built, typeId: Deck);

        var found = world.Footprints.At(Cell(30, Row));

        Assert.Equal([road.Value], found.Select(segment => segment.SegmentId));
    }

    // CA-H146-7: the strips of the sections without an order are worked out once per revision of the network.
    [Fact]
    public void At_TheStripsWithoutAnOrder_AreWorkedOutOncePerRevision()
    {
        var terrain = new CountingTerrain(TestTerrain.Of((_, _) => GroundUnits));
        var world = new World(terrain);
        RoadSectionState[] begun = [RoadSectionState.UnderConstruction];
        var first = world.Add(40_000, 60_000, Footprint(), [], withOrder: false, path: begun);
        world.Add(70_000, 80_000, Footprint(), [], withOrder: false, path: begun);

        world.Footprints.At(Cell(25, Row + 10));
        Assert.Equal(2, terrain.ShapeReads);
        world.Footprints.At(Cell(25, Row));
        world.Footprints.At(Cell(25, Row + 10));
        Assert.Equal(2, terrain.ShapeReads);

        world.Network.Transition(first, RoadSectionState.Built);
        world.Footprints.At(Cell(25, Row));
        Assert.Equal(4, terrain.ShapeReads);
        world.Footprints.At(Cell(36, Row));
        world.Footprints.At(Cell(25, Row + 10));
        Assert.Equal(4, terrain.ShapeReads);
    }

    // CA-H146-8
    [Theory]
    [InlineData(true, 30, Row, true)]
    [InlineData(true, 30, Row - 2, true)]
    [InlineData(true, 30, Row + 10, false)]
    [InlineData(false, 30, Row, true)]
    [InlineData(false, 30, Row - 2, false)]
    public void IsRoad_SaysWhetherAtGivesAnySegment(bool withOrder, int x, int z, bool expected)
    {
        var world = new World();
        world.Add(
            40_000, 80_000, Footprint(Cell(30, Row - 2), Cell(30, Row)), [], withOrder: withOrder,
            path: [RoadSectionState.UnderConstruction]);

        Assert.Equal(expected, IsRoad(world.Footprints, Cell(x, z)));
        Assert.Equal(expected, world.Footprints.At(Cell(x, z)).Count > 0);
    }

    // CA-H146-8: nothing is described to answer, so the strip of a section with an order is not worked out, also
    // through the port terraforming is mounted with.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IsRoad_OnASectionWithAnOrder_DoesNotWorkOutItsStrip(bool deferred)
    {
        var terrain = new CountingTerrain(TestTerrain.Of((_, _) => GroundUnits));
        var world = new World(terrain);
        world.Add(40_000, 80_000, Footprint(Cell(30, Row)), [Target(30, Row, 50)]);

        var isRoad = deferred
            ? IsRoad(new DeferredRoadFootprints(world.Footprints), Cell(30, Row))
            : IsRoad(world.Footprints, Cell(30, Row));

        Assert.True(isRoad);
        Assert.Equal(0, terrain.ShapeReads);
    }

    // Through the port, which is where the question is.
    private static bool IsRoad<T>(T footprints, CellIndex cell)
        where T : IRoadFootprintReader => footprints.IsRoad(cell);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static TargetCell Target(int x, int z, int units) => new(Cell(x, z), new Elevation(units));

    private static ImmutableArray<CellIndex> Footprint(params CellIndex[] cells) => [.. cells.OrderBy(cell => cell.Value)];

    private sealed class World
    {
        private readonly Orders _orders = new();
        private RoadId _road;
        private long _nextOrder;

        public World(ITerrainReader? terrain = null)
        {
            var data = RoadRulesOfData.Rules;
            var rules = new RoadPlanRules(
                data.MaxRoadWidthMm, data.JunctionShape, data.JunctionLimits, data.Elevation, data.Types,
                data.SurfaceWorkPerM2)
            {
                Footbridge = new(Deck, MaxPierHeightMm: 8_000, MaxPierSpacingMm: 3_000, MinClearanceMm: 2_000, default!),
            };
            Footprints = new RoadFootprints(
                Network, _orders, terrain ?? TestTerrain.Of((_, _) => GroundUnits), rules);
        }

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        public RoadFootprints Footprints { get; }

        public RoadSectionId Add(
            int fromX, int toX, ImmutableArray<CellIndex> footprint, TargetCell[] levels, bool sameRoad = false,
            bool withOrder = true, RoadSectionState[]? path = null, int typeId = 0)
        {
            var (start, end) = (At(fromX), At(toX));
            if (!sameRoad || _road == default)
            {
                _road = Network.AddRoad();
            }

            var id = Network.AddSection(
                Draft(_road, Network.AddNode(start, 0), Network.AddNode(end, 0), fromX, toX, typeId));
            if (withOrder)
            {
                var order = new WorkOrderId(++_nextOrder);
                _orders.Footprints[order] = new RoadWorkOrderFootprint(footprint, [.. levels]);
                Network.RememberWorkOrder(id, order);
            }

            foreach (var state in path ?? [])
            {
                Network.Transition(id, state);
            }

            return id;
        }

        public static RoadSectionDraft Draft(
            RoadId road, RoadNodeId startNode, RoadNodeId endNode, int fromX, int toX, int typeId = 0) => new(
            road, startNode, endNode, typeId, RoadWidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(At(fromX)), new(At(toX))], [default(Primitive)]));

        private static Mm2 At(int x) => new(x, (Row * 2_000) + 2_000);
    }

    private sealed class CountingTerrain(ITerrainReader terrain) : ITerrainReader
    {
        public int ShapeReads { get; private set; }

        public GridShape Shape
        {
            get
            {
                ShapeReads++;
                return terrain.Shape;
            }
        }

        public Elevation Surface(CellIndex cell) => terrain.Surface(cell);

        public CellOccupancy Occupancy(CellIndex cell) => throw new NotSupportedException();

        public Elevation Effective(CellIndex cell) => throw new NotSupportedException();

        public bool TryGetChannel(FaceIndex face, out FaceChannelRow channel) => throw new NotSupportedException();

        public bool IsColumnLocked(CellIndex cell) => throw new NotSupportedException();

        public ChunkRows<FaceChannelRow> Channels(TerrainChunk chunk) => throw new NotSupportedException();

        public ChunkRows<ObstacleRiseRow> ObstacleRises(TerrainChunk chunk) => throw new NotSupportedException();

        public StrataColumnView Column(CellIndex cell) => throw new NotSupportedException();

        public ReadOnlySpan<FootprintOwner> EntitiesIn(TerrainChunk chunk) => throw new NotSupportedException();

        public long ChunkVersion(TerrainChunk chunk, TerrainLayerGroup group) => throw new NotSupportedException();

        public ChunkRows<FillStratumRow> FillStrata(TerrainChunk chunk) => throw new NotSupportedException();

        public void CopyChunk<T>(TerrainChunk chunk, DenseLayer<T> layer, Span<T> destination)
            where T : unmanaged => throw new NotSupportedException();
    }

    private sealed class Orders : IRoadWorkOrderReader
    {
        public IRoadEarthworksReader InPlaceOf(ImmutableArray<WorkOrderId> replaced) => throw new NotSupportedException();

        public Dictionary<WorkOrderId, RoadWorkOrderFootprint> Footprints { get; } = [];

        public bool TryGetState(WorkOrderId order, out WorkOrderState state)
        {
            state = WorkOrderState.ConfirmedNotStarted;
            return Footprints.ContainsKey(order);
        }

        public bool TryGetFootprint(WorkOrderId order, [NotNullWhen(true)] out RoadWorkOrderFootprint? footprint) =>
            Footprints.TryGetValue(order, out footprint);

        public RoadOrderRequest AskedOf(WorkOrderId order, IReadOnlyCollection<CellIndex> strip) =>
            throw new NotSupportedException();

        public ReasonCode RejectionToReplace(IReadOnlyList<RoadOrderRequest> requests) =>
            throw new NotSupportedException();
    }
}
