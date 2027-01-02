using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Two roads meeting at a node: inside it their orders count for both (terraforming, rule 9; roads, rule 6).
public class SharedNodeTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int Depth = 2 * Metre;
    private const byte Stone = 0;
    private const long Node = 7;
    private const long OtherNode = 8;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly RoadGroupId Road = new(1);
    private static readonly RoadGroupId OtherRoad = new(2);

    // Every cell the two strips and their batters may share, and none of them.
    private static readonly ImmutableArray<CellIndex> Around = Rectangle(18, 31, 14, 26);
    private static readonly ImmutableArray<CellIndex> Elsewhere = Rectangle(40, 45, 40, 45);

    // CA-78, inside the node.
    [Fact]
    public void Evaluate_OrdersOfTwoRoadsSharingCellsInsideTheirNode_DoNotOverlap()
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, -Depth), nodes: At(Node, Around));

        var other = game.Roads.Evaluate(OtherRoad, Strip(25, -Depth).AsSpan(), nodes: At(Node, Around));

        Assert.Equal(ReasonCode.None, other.Reason);
        Assert.Contains(Cell(24, 20), other.Footprint);
    }

    // CA-H121-1: the platform a road lays at a node the other one already ended at is of the node for both, whichever of
    // them is asked.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Evaluate_ACellOfTheirNodeForOnlyOneOfTheRoads_DoesNotOverlap(bool isFirstAround, bool isSecondAround)
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, -Depth), nodes: At(Node, isFirstAround ? Around : Elsewhere));

        var other = game.Roads.Evaluate(
            OtherRoad, Strip(25, -Depth).AsSpan(), nodes: At(Node, isSecondAround ? Around : Elsewhere));

        Assert.Equal(ReasonCode.None, other.Reason);
    }

    // CA-78, outside it: the cells are not of the node or the node is another one.
    [Theory]
    [InlineData(Node, false, Node, false)]
    [InlineData(Node, true, OtherNode, true)]
    public void Evaluate_OrdersOfTwoRoadsSharingCellsOutsideASharedNode_Overlap(
        long first, bool isFirstAround, long second, bool isSecondAround)
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, -Depth), nodes: At(first, isFirstAround ? Around : Elsewhere));

        var other = game.Roads.Evaluate(
            OtherRoad, Strip(25, -Depth).AsSpan(), nodes: At(second, isSecondAround ? Around : Elsewhere));

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, other.Reason);
    }

    // An order of no road is never at a node.
    [Fact]
    public void Evaluate_AnOrderOfNoRoadSharingCellsOfANode_Overlaps()
    {
        var game = new Game();
        game.Roads.Create(Road, Strip(20, -Depth), nodes: At(Node, Around));

        var other = game.Validation.Evaluate(Strip(25, -Depth).AsSpan());

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, other.Reason);
    }

    // Roads, rule 6: a shared cell of a node is of the order with the lower id.
    [Fact]
    public void Create_BattersSharedInsideANode_AreLeftToTheEarlierOrder()
    {
        var game = new Game();
        var first = game.Roads.Create(Road, Strip(20, -Depth), nodes: At(Node, Around));

        var second = game.Roads.Create(OtherRoad, Strip(25, -Depth), nodes: At(Node, Around));

        Assert.Contains(Cell(24, 20), game.CellsOf(first));
        Assert.DoesNotContain(Cell(24, 20), game.CellsOf(second));
    }

    // Story caminos 046: the roads at the two ends of a footbridge share no works. Each order makes all of its own, so that
    // it does not change with the other one, and says which of them that one may do first.
    [Fact]
    public void Evaluate_AnOrderOnlyBesideThoseOfANode_MakesItsOwnBanksAndDoesNotOverlap()
    {
        var game = new Game();
        ImmutableArray<RoadNodeCells> beside = [new RoadNodeCells(Node, Around) { IsOnlyBeside = true }];
        var alone = game.Roads.Evaluate(OtherRoad, Strip(25, -Depth).AsSpan(), nodes: beside);
        game.Roads.Create(Road, Strip(20, -Depth), nodes: At(Node, Elsewhere));

        var other = game.Roads.Evaluate(OtherRoad, Strip(25, -Depth).AsSpan(), nodes: beside);

        Assert.Equal(ReasonCode.None, other.Reason);
        Assert.Equal(alone.Work, other.Work);
        Assert.Contains(other.Segments, segment => segment.Cells.Any(cell => cell.Cell == Cell(24, 20)));
        Assert.InRange(other.WorkBeside.Milliseconds, 1, other.Work.Milliseconds);
        Assert.Equal(default, game.Roads.Evaluate(OtherRoad, Strip(40, -Depth).AsSpan()).WorkBeside);
    }

    // CA-78 and CA-67 of roads: neither takes the support of a wall of the other inside the node.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Evaluate_ACutThatUnderminesAWallOfAnotherRoadInsideTheNode_IsBuildable(bool isWallOlder)
    {
        var game = new Game(Stepped);
        var wallRoad = isWallOlder ? Road : OtherRoad;
        var cutRoad = isWallOlder ? OtherRoad : Road;
        game.BuiltWall(wallRoad, At(Node, Around));

        var cut = game.Roads.Evaluate(cutRoad, CutBesideTheWall().AsSpan(), nodes: At(Node, Around));

        Assert.Equal(ReasonCode.None, cut.Reason);
    }

    // CA-78 and CA-67b of roads: outside the node the wall blocks.
    [Theory]
    [InlineData(Node, false)]
    [InlineData(OtherNode, true)]
    public void Evaluate_ACutThatUnderminesAWallOfAnotherRoadOutsideTheNode_LosesItsSupport(
        long node, bool isAround)
    {
        var game = new Game(Stepped);
        game.BuiltWall(Road, At(Node, isAround ? Around : Elsewhere), isOrderFinished: true);

        var cut = game.Roads.Evaluate(
            OtherRoad, CutBesideTheWall().AsSpan(), nodes: At(node, isAround ? Around : Elsewhere));

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, cut.Reason);
    }

    // The walls stay exempt once their order is over.
    [Fact]
    public void Evaluate_ACutUnderAWallOfAFinishedOrderInsideTheNode_IsBuildable()
    {
        var game = new Game(Stepped);
        game.BuiltWall(Road, At(Node, Around), isOrderFinished: true);

        var cut = game.Roads.Evaluate(OtherRoad, CutBesideTheWall().AsSpan(), nodes: At(Node, Around));

        Assert.Equal(ReasonCode.None, cut.Reason);
    }

    // Terraforming, rule 9: the walls of the same road do not block it either.
    [Fact]
    public void Evaluate_ACutThatUnderminesAWallOfItsOwnRoad_IsBuildable()
    {
        var game = new Game(Stepped);
        game.BuiltWall(Road, default, isOrderFinished: true);

        var cut = game.Roads.Evaluate(Road, CutBesideTheWall().AsSpan());

        Assert.Equal(ReasonCode.None, cut.Reason);
    }

    [Fact]
    public void Hash_HoldsTheNodesOfTheOrder()
    {
        static ulong Play(long node)
        {
            var game = new Game();
            game.Roads.Create(Road, Strip(20, -Depth), nodes: At(node, Around));
            var writer = new CanonicalWriter();
            game.Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        Assert.Equal(Play(Node), Play(Node));
        Assert.NotEqual(Play(Node), Play(OtherNode));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static ImmutableArray<CellIndex> Rectangle(int fromX, int toX, int fromZ, int toZ) =>
    [
        .. Enumerable.Range(fromZ, toZ - fromZ + 1)
            .SelectMany(z => Enumerable.Range(fromX, toX - fromX + 1).Select(x => Cell(x, z))),
    ];

    private static ImmutableArray<RoadNodeCells> At(long node, ImmutableArray<CellIndex> cells) =>
        [new RoadNodeCells(node, cells)];

    // Five cells in a row, all at the same level: the grade of a segment of road.
    private static ImmutableArray<TargetCell> Strip(int x, int rise) =>
        [.. Enumerable.Range(0, 5).Select(i => new TargetCell(Cell(x + i, 20), new Elevation(Ground + rise)))];

    // 2 m higher east of x = 30, where the wall runs.
    private static int Stepped(int x, int z) => x > 30 ? Ground + (2 * Metre) : Ground;

    // A metre under the base of the wall, beside its low side.
    private static ImmutableArray<TargetCell> CutBesideTheWall() =>
        [new TargetCell(Cell(29, 20), new Elevation(Ground - Metre))];

    private sealed class Game
    {
        private static readonly IReadOnlyList<Substrate> Substrates =
        [
            new()
            {
                Type = SubstrateType.Soil,
                InfiltrationMmPerDay = new Ratio(1, 1),
                RetentionMmPerM = new Ratio(1, 1),
                PercolationMmPerDay = new Ratio(1, 1),
                LateralMmPerDay = new Ratio(1, 1),
                FieldCapacityPct = new Ratio(1, 1),
                MaxBatterAngleDeg = 25,
            },
        ];

        public Game()
            : this((_, _) => Ground)
        {
        }

        public Game(System.Func<int, int, int> level)
        {
            var surface = Enumerable.Range(0, Side * Side).Select(i => level(i % Side, i / Side)).ToArray();
            var terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat((byte)0, Side * Side).ToArray(),
                BottomTop = surface.Select(units => units - (5 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            var surplus = SurplusDoubles.Surplus(
                terrain,
                Orders,
                SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)),
                ["silt"],
                Substrates,
                Side);
            Validation = new WorkOrderValidation(
                terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            Roads = new RoadWorkOrders(
                Validation, Orders, SurplusDoubles.CancelHandler(terrain, Orders, ["silt"], Substrates));
        }

        public WorkOrders Orders { get; } = new();

        public WorkOrderValidation Validation { get; }

        public RoadWorkOrders Roads { get; }

        public CellIndex[] CellsOf(WorkOrderId order) =>
            [.. Orders.Segments.Of(order).ToArray()
                .SelectMany(id => Orders.Segments.CellsOf(id).ToArray())
                .Select(cell => cell.Cell)];

        // An order of the road with its wall already built: a stone wall on x = 30 holding the east.
        public void BuiltWall(
            RoadGroupId group, ImmutableArray<RoadNodeCells> nodes, bool isOrderFinished = false)
        {
            var line = new WallLine([.. Enumerable.Range(18, 5).Select(z => Cell(30, z))], StepDirection.East, Stone);
            var evaluation = Validation.Evaluate([], [line]);
            Assert.Equal(ReasonCode.None, evaluation.Reason);
            var order = Orders.Create(
                [.. evaluation.Segments], [.. evaluation.Footprint], [.. evaluation.Walls], group);
            Orders.JoinNodes(order, nodes);
            foreach (var id in Orders.Segments.Of(order).ToArray())
            {
                Assert.True(Orders.TryMove(id, SegmentState.InProgress));
                Assert.True(Orders.TryMove(id, SegmentState.Finished));
            }

            if (isOrderFinished)
            {
                Assert.True(Orders.TryMove(order, WorkOrderState.Started));
                Assert.True(Orders.TryMove(order, WorkOrderState.Finished));
            }
        }
    }
}
