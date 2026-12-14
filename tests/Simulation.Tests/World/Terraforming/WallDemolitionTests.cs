using System;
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

// Asking for a finished wall to be demolished (terraforming, rule 9).
public class WallDemolitionTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int Crown = Ground + (3 * Metre / 2);
    private const byte Stone = 0;

    // The wall runs north to south, holds 1.5 m of silt to its east and stands on flat ground.
    private const int WallX = 30;
    private const int FirstZ = 20;
    private const int Length = 10;
    private const int Middle = FirstZ + 4;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // CA-94b: 1.5 m at 25 degrees take 3.22 m, two cells past the face.
    [Fact]
    public void Evaluate_AWallThatHoldsAStep_CutsABatterOnTheHighSide()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        var cuts = evaluation.Segments.Where(segment => segment.Task == SegmentTask.Cut)
            .SelectMany(segment => segment.Cells)
            .ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        var row = cuts.Keys.Where(cell => Shape.CellAt(cell).Z == Middle).OrderBy(cell => cell.Value).ToArray();
        Assert.Equal([Cell(WallX + 1, Middle), Cell(WallX + 2, Middle)], row);
        Assert.InRange(cuts[row[0]], Ground + 4_661, Ground + 4_665);
        Assert.InRange(cuts[row[1]], Ground + 13_985, Ground + 13_993);
        Assert.DoesNotContain(cuts.Keys, cell => Shape.CellAt(cell).X <= WallX);
    }

    [Fact]
    public void Evaluate_AWall_OrdersTheBatterBeforeOneSegmentPerSection()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        var tasks = evaluation.Segments.Select(segment => segment.Task).ToArray();
        var cuts = tasks.TakeWhile(task => task == SegmentTask.Cut).Count();
        Assert.True(cuts > 0);
        Assert.Equal(Enumerable.Repeat(SegmentTask.Demolition, Length), tasks.Skip(cuts));
        Assert.Equal(
            Column(WallX).Select(cell => new TargetCell(cell, new Elevation(Crown))),
            evaluation.Segments.Skip(cuts).SelectMany(segment => segment.Cells));
        Assert.All(Column(WallX), cell => Assert.Contains(cell, evaluation.Footprint));
    }

    // F3: 3 m2 of stone face in each cell.
    [Fact]
    public void Evaluate_ADemolitionSegment_TakesTheWorkOfItsFace()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        var expected = SegmentWork.Of(
            TerraformingSamples.Parameters,
            new SegmentQuantities { WallsDemolished = [new WallFace("stone", 30_000)] },
            plantRemovalWork: default);
        Assert.All(
            evaluation.Segments.Where(segment => segment.Task == SegmentTask.Demolition),
            segment => Assert.Equal(expected, segment.Work));
    }

    [Fact]
    public void Apply_AWallWithTheLowSideFilledToItsCrown_HasNoBatter()
    {
        var game = new Game();
        var wall = game.FinishedWall();
        foreach (var cell in Column(WallX - 1))
        {
            game.ApplyOneCell(SegmentTask.Fill, cell, Crown);
        }

        var evaluation = game.Demolition(wall);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        Assert.All(evaluation.Segments, segment => Assert.Equal(SegmentTask.Demolition, segment.Task));
        Assert.Equal(Column(WallX), evaluation.Footprint);
    }

    [Fact]
    public void Run_AConfirmedDemolition_DigsTheBatterIntoAStockpileAndLeavesTheWall()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var order = game.ConfirmedDemolition(wall);
        game.RunValidationMode();

        Assert.True(game.Stockpiles.Ids.Sum(game.Stockpiles.ContentOf) > 0);
        Assert.True(game.Terrain.Surface(Cell(WallX + 1, Middle)).Units < Crown);
        Assert.Equal(Ground, game.Terrain.Surface(Cell(WallX, Middle)).Units);
        Assert.Equal(Crown, game.Terrain.Effective(Cell(WallX, Middle)).Units);
        Assert.True(game.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Started, state);
    }

    // CA-94b: what the batter cannot reach over makes the demolition not buildable.
    [Fact]
    public void Evaluate_ABuildingOnTheBatter_IsRejected()
    {
        var game = new Game(building: Cell(WallX + 2, Middle));
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        Assert.Equal(WorkOrderRejections.BuildingInFootprint, evaluation.Reason);
    }

    // Rule 9: a hill behind the wall takes far more than the widest batter.
    [Fact]
    public void Evaluate_ABatterThatDoesNotLand_IsRejected()
    {
        var game = new Game(hill: 100 * Metre);
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        Assert.Equal(WorkOrderRejections.BatterDoesNotLand, evaluation.Reason);
    }

    // CA-94c
    [Fact]
    public void Submit_AWallWhoseOrderIsNotFinished_IsRejected()
    {
        var game = new Game();
        var order = game.ConfirmedOrder();
        var wall = game.Orders.Walls.Of(order)[0];

        var outcome = game.TryDemolish(wall);

        Assert.False(outcome.Applied);
        Assert.Equal(DemolishWallRejections.WallOrderUnfinished, outcome.Reason);
    }

    [Fact]
    public void Submit_AWallThatDoesNotExist_IsRejected()
    {
        var game = new Game();

        var outcome = game.TryDemolish(new WallId(99));

        Assert.Equal(DemolishWallRejections.NoSuchWall, outcome.Reason);
    }

    [Fact]
    public void Submit_AWallAlreadyBeingDemolished_IsRejected()
    {
        var game = new Game();
        var wall = game.FinishedWall();
        game.ConfirmedDemolition(wall);

        var outcome = game.TryDemolish(wall);

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, outcome.Reason);
    }

    [Fact]
    public void Evaluate_ContiguousSections_DemolishesOnlyThose()
    {
        var game = new Game();
        var wall = game.FinishedWall();
        CellIndex[] asked = [Cell(WallX, Middle + 1), Cell(WallX, Middle)];

        var evaluation = game.Demolition(wall, asked);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        Assert.Equal(
            [Cell(WallX, Middle), Cell(WallX, Middle + 1)],
            evaluation.Segments.Where(segment => segment.Task == SegmentTask.Demolition)
                .SelectMany(segment => segment.Cells)
                .Select(cell => cell.Cell));
        Assert.DoesNotContain(Cell(WallX, Middle - 1), evaluation.Footprint);
    }

    [Fact]
    public void Evaluate_SectionsApart_IsRejected()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall, Cell(WallX, Middle), Cell(WallX, Middle + 2));

        Assert.Equal(DemolishWallRejections.SectionsNotContiguous, evaluation.Reason);
    }

    [Fact]
    public void Evaluate_ACellWithoutASection_IsRejected()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall, Cell(WallX + 1, Middle));

        Assert.Equal(DemolishWallRejections.NoSuchSection, evaluation.Reason);
    }

    [Fact]
    public void CheckShape_ARepeatedCell_IsRefused()
    {
        var command = new DemolishWallCommand(new WallId(1), [Cell(1, 1), Cell(1, 1)]);

        Assert.NotNull(DemolishWallCommand.CheckShape(in command));
    }

    [Fact]
    public void Codec_RoundTripsTheCommand()
    {
        var types = new CommandTypeRegistry();
        DemolishWall.Register(types);
        var codecs = new CommandCodecs(types);
        DemolishWallCodec.AddTo(codecs);
        var command = new DemolishWallCommand(new WallId(7), [Cell(3, 4), Cell(3, 5)]);
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (DemolishWallCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Wall, read.Wall);
        Assert.Equal(command.Cells, read.Cells);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Column(int x) =>
        [.. Enumerable.Range(FirstZ, Length).Select(z => Cell(x, z))];

    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;
        private readonly WallDemolition _demolition;
        private readonly CommandQueue _queue;
        private readonly ValidationModeExecutor _executor;
        private long _step;

        public Game(CellIndex? building = null, int hill = 0)
        {
            Terrain = TerrainOf(building, hill);
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            Stockpiles = SurplusDoubles.Empty(resources);
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, Stockpiles, ["silt"], Substrates, Side);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            _demolition = new WallDemolition(_validation);
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            DemolishWall.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["terraforming"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
            _queue.RegisterHandler(new DemolishWallHandler(_demolition, Orders));
            _queue.RegisterHandler(new ApplySegmentHandler(
                Terrain, new TerrainEditor(Terrain), Orders, surplus, new StorageSites(resources),
                TerraformingSamples.Parameters));
            _executor = new ValidationModeExecutor(
                Orders, _queue.SinkForSystem("terraforming"), substrate: 0, hasSoil: false);
        }

        private static IReadOnlyList<Substrate> Substrates { get; } =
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

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; } = new();

        public Stockpiles Stockpiles { get; }

        public WorkOrderId ConfirmedOrder() => new(Applied(_queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(
            [], [new WallLine([.. Column(WallX)], StepDirection.East, Stone)]))).ResultValue);

        public WallId FinishedWall()
        {
            var order = ConfirmedOrder();
            RunValidationMode();
            return Orders.Walls.Of(order)[0];
        }

        public WorkOrderEvaluation Demolition(WallId wall, params CellIndex[] cells) =>
            _demolition.Evaluate(wall, [.. cells]);

        public WorkOrderId ConfirmedDemolition(WallId wall) =>
            new(Applied(_queue.PlayerInbox.Submit(new DemolishWallCommand(wall))).ResultValue);

        public CommandOutcome TryDemolish(WallId wall) =>
            Send(_queue.PlayerInbox.Submit(new DemolishWallCommand(wall)));

        public void RunValidationMode()
        {
            _executor.Run(default);
            _queue.ApplyPending(++_step);
        }

        // One segment over one cell, without going through the check of a confirmed order.
        public void ApplyOneCell(SegmentTask task, CellIndex cell, int target)
        {
            var order = Orders.Create(
                [new SegmentDefinition(task, new Duration(1), [new TargetCell(cell, new Elevation(target))])]);
            var segment = Orders.Segments.Of(order)[0];
            Applied(_queue.SinkForSystem("terraforming").Emit(new ApplySegmentCommand(segment, 0, false)));
        }

        private CommandOutcome Applied(CommandTicket ticket)
        {
            var outcome = Send(ticket);
            Assert.True(outcome.Applied);
            return outcome;
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // The hill starts past the cell the wall holds, so that the wall itself is the same.
        private static TerrainGrid TerrainOf(CellIndex? building, int hill)
        {
            var surface = Enumerable.Range(0, Side * Side)
                .Select(at => (at % Side) - WallX)
                .Select(east => east <= 0 ? Ground : east == 1 ? Crown : Crown + hill)
                .ToArray();
            var occupancy = new byte[Side * Side];
            if (building is { } cell)
            {
                occupancy[cell.Value] = (byte)CellOccupancy.NoBuilding;
            }

            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(top => top - (10 * Metre)).ToArray(),
                Occupancy = occupancy,
            });
        }
    }
}
