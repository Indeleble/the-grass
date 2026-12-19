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
    private const byte Wood = 1;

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

    // CA-94b: the batter cuts the side of the silt, wherever it is and whichever way the wall faces.
    [Theory]
    [InlineData(1, StepDirection.East)]
    [InlineData(1, StepDirection.West)]
    [InlineData(-1, StepDirection.East)]
    [InlineData(-1, StepDirection.West)]
    public void Evaluate_AWall_CutsTheHigherSideAsItIsWhenAsked(int higher, StepDirection facing)
    {
        var game = new Game(higher: higher, facing: facing);
        var wall = game.FinishedWall();

        var evaluation = game.Demolition(wall);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        var cut = evaluation.Segments.Where(segment => segment.Task == SegmentTask.Cut)
            .SelectMany(segment => segment.Cells)
            .Select(cell => Shape.CellAt(cell.Cell))
            .Where(cell => cell.Z == Middle)
            .Select(cell => (cell.X - WallX) * higher)
            .Order();
        Assert.Equal([1, 2], cut);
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
        game.FillLowSide();

        var evaluation = game.Demolition(wall);

        Assert.Equal(ReasonCode.None, evaluation.Reason);
        Assert.All(evaluation.Segments, segment => Assert.Equal(SegmentTask.Demolition, segment.Task));
        Assert.Equal(Column(WallX), evaluation.Footprint);
    }

    [Fact]
    public void Run_AConfirmedDemolition_DigsTheBatterIntoAStockpile()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        var order = game.ConfirmedDemolition(wall);
        game.RunValidationMode();

        Assert.True(game.Stockpiled("earth") > 0);
        Assert.True(game.Terrain.Surface(Cell(WallX + 1, Middle)).Units < Crown);
        Assert.True(game.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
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
        game.FillLowSide();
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

    // H1 (r353): a wall raised without reserving took no material, so taking it down returns none.
    [Theory]
    [InlineData(Stone, "stone")]
    [InlineData(Wood, "wood")]
    public void Run_ADemolitionOfAWallBuiltWithoutReservation_StockpilesNothing(byte material, string resource)
    {
        var game = new Game(length: 5, material: material);
        var wall = game.FinishedWall();
        game.FillLowSide();

        var order = game.ConfirmedDemolition(wall);
        game.RunValidationMode();

        Assert.False(game.Orders.Walls.TryGet(wall, out _));
        Assert.True(game.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.Equal(0, game.Stockpiled(resource));
    }

    // Conservation: building and demolishing again never leaves more stone than the colony put in.
    [Fact]
    public void Run_RepeatedCyclesOfReservedWalls_NeverIncreaseTheStone()
    {
        var game = new Game(length: 5);
        var store = game.ColonyStorage("stone", 20_000_000);
        for (var cycle = 0; cycle < 2; cycle++)
        {
            var wall = game.FinishedWall(reserving: true);
            game.FillLowSide();
            game.ConfirmedDemolition(wall);
            game.RunValidationMode();
        }

        Assert.Equal(20_000_000, game.FreeAt(store));
        Assert.Equal(0, game.Stockpiled("stone"));
    }

    // D74: the trench stays, only the rise of the wall goes.
    [Fact]
    public void Run_ADemolition_LeavesTheGroundOfTheWallCellsWithoutTheirRise()
    {
        var game = new Game();
        var wall = game.FinishedWall();

        game.ConfirmedDemolition(wall);
        game.RunValidationMode();

        Assert.All(Column(WallX), cell =>
        {
            Assert.Equal(Ground, game.Terrain.Surface(cell).Units);
            Assert.Equal(Ground, game.Terrain.Effective(cell).Units);
        });
    }

    [Fact]
    public void Run_SomeSections_LeavesTheWallWithTheOthers()
    {
        var game = new Game();
        var wall = game.FinishedWall();
        game.FillLowSide();

        game.ConfirmedDemolition(wall, Cell(WallX, Middle), Cell(WallX, Middle + 1));
        game.RunValidationMode();

        Assert.True(game.Orders.Walls.TryGet(wall, out var left));
        Assert.Equal(
            Column(WallX).Except([Cell(WallX, Middle), Cell(WallX, Middle + 1)]),
            left.Sections.Select(section => section.Cell));
        Assert.Equal(Ground, game.Terrain.Effective(Cell(WallX, Middle)).Units);
        Assert.Equal(Crown, game.Terrain.Effective(Cell(WallX, Middle - 1)).Units);
    }

    [Fact]
    public void Run_TheLastSections_TakesTheWallAway()
    {
        var game = new Game(length: 2);
        var wall = game.FinishedWall();
        game.FillLowSide();

        game.ConfirmedDemolition(wall, Cell(WallX, FirstZ));
        game.RunValidationMode();
        game.ConfirmedDemolition(wall, Cell(WallX, FirstZ + 1));
        game.RunValidationMode();

        Assert.False(game.Orders.Walls.TryGet(wall, out _));
    }

    // D81 with D94: the batter of the sections that go would cut under the base of the others, higher up.
    [Theory]
    [InlineData(4, 2)]
    [InlineData(0, 1)]
    [InlineData(1, 8)]
    public void Submit_SomeSectionsThatWouldUndermineTheOthers_IsRejectedAndChangesNothing(int first, int count)
    {
        var game = new Game(raised: [.. Column(WallX).Except(Column(WallX)[first..(first + count)])]);
        var wall = game.FinishedWall();

        var outcome = game.TryDemolish(wall, Column(WallX)[first..(first + count)]);

        Assert.False(outcome.Applied);
        Assert.Equal(WorkOrderRejections.WallWithoutSupport, outcome.Reason);
        Assert.True(game.Orders.Walls.TryGet(wall, out var left));
        Assert.Equal(Column(WallX), left.Sections.Select(section => section.Cell));
        Assert.Equal(Crown, game.Terrain.Surface(Cell(WallX + 1, Middle)).Units);
        game.RunValidationMode();
        Assert.Equal(0, game.Stockpiled("earth"));
    }

    // D75: what is left of the wall still holds.
    [Fact]
    public void Evaluate_ACutBesideASectionLeftStanding_IsRejected()
    {
        var game = new Game();
        var wall = game.FinishedWall();
        game.FillLowSide();
        game.ConfirmedDemolition(wall, Cell(WallX, Middle), Cell(WallX, Middle + 1));
        game.RunValidationMode();

        var evaluation = game.Order(new TargetCell(Cell(WallX + 1, Middle - 2), new Elevation(Ground - Metre)));

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
    }

    [Fact]
    public void Evaluate_AWallBesideAnotherOfItsOrder_KeepsTheSupportOfTheOther()
    {
        var game = new Game(length: 5, raised: [Cell(WallX, FirstZ - 1)]);
        var walls = game.FinishedWallAndNeighbour();

        var evaluation = game.Demolition(walls[0]);

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
    }

    // CA-05b: what the wall had reserved stays where it is, free again, and none of it enters twice.
    [Fact]
    public void Run_AWallWithItsStoneReserved_FreesItAndStockpilesNoMore()
    {
        var game = new Game(length: 5);
        var store = game.ColonyStorage("stone", 20_000_000);
        var wall = game.FinishedWall(reserving: true);
        Assert.Equal(12_500_000, game.FreeAt(store));

        game.ConfirmedDemolition(wall);
        game.RunValidationMode();

        Assert.Equal(20_000_000, game.FreeAt(store));
        Assert.Equal(0, game.Stockpiled("stone"));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Column(int x, int length = Length) =>
        [.. Enumerable.Range(FirstZ, length).Select(z => Cell(x, z))];

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;
        private readonly WallDemolition _demolition;
        private readonly CommandQueue _queue;
        private readonly ValidationModeExecutor _executor;
        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly StorageSites _storage;
        private readonly int _length;
        private readonly byte _material;
        private readonly StepDirection _facing;
        private long _step;

        public Game(
            CellIndex? building = null,
            int hill = 0,
            int length = Length,
            byte material = Stone,
            int higher = 1,
            StepDirection facing = StepDirection.East,
            CellIndex[]? raised = null)
        {
            (_length, _material, _facing) = (length, material, facing);
            Terrain = TerrainOf(building, hill, higher, raised ?? []);
            _storage = new StorageSites(_resources);
            Stockpiles = SurplusDoubles.Empty(_resources);
            var surplus = SurplusDoubles.Surplus(Terrain, Orders, Stockpiles, ["silt"], Substrates, Side);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            _demolition = new WallDemolition(_validation);
            var reservations = new EarthReservations(
                Stockpiles,
                new StockpilePlacement(Terrain, new NoObstacles(), Orders, Stockpiles),
                new ExcavatedMaterials(
                    SurplusDoubles.Catalogue, Substrates, ["silt"], new SurplusDoubles.FixedSoil()),
                TerraformingSamples.Parameters);
            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ConfirmWorkOrder.Register(types);
            DemolishWall.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["terraforming"], []));
            _queue.RegisterHandler(new ReserveEarthHandler(Terrain, Orders, reservations, _storage));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
            _queue.RegisterHandler(new DemolishWallHandler(_demolition, Orders));
            _queue.RegisterHandler(new ApplySegmentHandler(
                Terrain, new TerrainEditor(Terrain), Orders, surplus, _storage,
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
            [], [new WallLine([.. Column(WallX, _length)], _facing, _material)]))).ResultValue);

        public WallId FinishedWall(bool reserving = false)
        {
            var order = ConfirmedOrder();
            if (reserving)
            {
                Applied(_queue.SinkForSystem("terraforming").Emit(
                    new ReserveEarthCommand([.. Orders.Segments.Of(order)])));
            }

            RunValidationMode();
            return Orders.Walls.Of(order)[0];
        }

        // A second wall of the same order goes on north of the first cell.
        public IReadOnlyList<WallId> FinishedWallAndNeighbour()
        {
            var order = new WorkOrderId(Applied(_queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(
                [],
                [
                    new WallLine([.. Column(WallX, _length)], StepDirection.East, _material),
                    new WallLine([Cell(WallX, FirstZ - 1)], StepDirection.East, _material),
                ]))).ResultValue);
            RunValidationMode();
            return [.. Orders.Walls.Of(order)];
        }

        public void FillLowSide()
        {
            foreach (var cell in Column(WallX - 1, _length))
            {
                ApplyOneCell(SegmentTask.Fill, cell, Crown);
            }
        }

        public WorkOrderEvaluation Order(params TargetCell[] area) => _validation.Evaluate(area);

        public WorkOrderEvaluation Demolition(WallId wall, params CellIndex[] cells) =>
            _demolition.Evaluate(wall, [.. cells]);

        public WorkOrderId ConfirmedDemolition(WallId wall, params CellIndex[] cells) =>
            new(Applied(_queue.PlayerInbox.Submit(new DemolishWallCommand(wall, [.. cells]))).ResultValue);

        /// <summary>A storage of the colony that is not a stockpile.</summary>
        public SiteId ColonyStorage(string resource, long quantity)
        {
            var site = _storage.Create();
            _storage.Enter(site, Lot.Create(SurplusDoubles.Catalogue, resource, quantity));
            return site;
        }

        public long FreeAt(SiteId site) =>
            _resources.Sites.LotsOf(site).Sum(lot => _storage.FreeAt(site, lot.Variant));

        public long Stockpiled(string resource)
        {
            var id = SurplusDoubles.Catalogue.IdOf(resource);
            return Stockpiles.Ids
                .Select(stockpile =>
                {
                    Assert.True(Stockpiles.TryGet(stockpile, out var found));
                    return found.Site;
                })
                .SelectMany(site => _resources.Sites.LotsOf(site))
                .Where(lot => lot.Variant.ResourceId == id)
                .Sum(lot => lot.Quantity);
        }

        public CommandOutcome TryDemolish(WallId wall, params CellIndex[] cells) =>
            Send(_queue.PlayerInbox.Submit(new DemolishWallCommand(wall, [.. cells])));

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

        // The silt stands east of the wall, or west of it. The hill starts past the cell beside the wall, so
        // that the wall itself is the same. Raised cells stand a metre over the rest.
        private static TerrainGrid TerrainOf(CellIndex? building, int hill, int higher, CellIndex[] raised)
        {
            var surface = Enumerable.Range(0, Side * Side)
                .Select(at => ((at % Side) - WallX) * higher)
                .Select(side => side <= 0 ? Ground : side == 1 ? Crown : Crown + hill)
                .ToArray();
            foreach (var high in raised)
            {
                surface[high.Value] = Ground + Metre;
            }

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
