using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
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

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static TargetCell Target(int x, int z, int units) => new(Cell(x, z), new Elevation(units));

    private static ImmutableArray<CellIndex> Footprint(params CellIndex[] cells) => [.. cells.OrderBy(cell => cell.Value)];

    private sealed class World
    {
        private readonly Orders _orders = new();
        private RoadId _road;
        private long _nextOrder;

        public World() => Footprints = new RoadFootprints(Network, _orders, TestTerrain.Of((_, _) => GroundUnits));

        public RoadNetwork Network { get; } = new(4, 4, 64_000);

        public RoadFootprints Footprints { get; }

        public RoadSectionId Add(
            int fromX, int toX, ImmutableArray<CellIndex> footprint, TargetCell[] levels, bool sameRoad = false, bool withOrder = true)
        {
            var (start, end) = (new Mm2(fromX, (Row * 2_000) + 2_000), new Mm2(toX, (Row * 2_000) + 2_000));
            if (!sameRoad || _road == default)
            {
                _road = Network.AddRoad();
            }

            var id = Network.AddSection(new(
                _road, Network.AddNode(start, 0), Network.AddNode(end, 0), 0, RoadWidthMm, RoadPlanMode.Straight,
                RoadProfileMode.FollowTerrain, new Stroke([new(start), new(end)], [default(Primitive)])));
            if (withOrder)
            {
                var order = new WorkOrderId(++_nextOrder);
                _orders.Footprints[order] = new RoadWorkOrderFootprint(footprint, [.. levels]);
                Network.RememberWorkOrder(id, order);
            }

            return id;
        }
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
