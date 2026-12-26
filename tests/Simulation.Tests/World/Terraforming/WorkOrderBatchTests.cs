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

// Confirming a batch of orders together (terraforming, rule 10; CA-33: no overlap and walls first).
public class WorkOrderBatchTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Metre = Elevation.UnitsPerMetre;
    private const byte Stone = 0;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    [Fact]
    public void Confirm_ABatch_CreatesAnOrderPerPartAndAnswersTheFirst()
    {
        var game = new Game();

        var outcome = game.Confirm(Cut(10, 10), Part(Cut(30, 30)), Part(Cut(50, 50)));

        Assert.True(outcome.Applied);
        Assert.Equal(3, game.Orders.Count);
        var first = new WorkOrderId(outcome.ResultValue);
        Assert.NotEqual(default, game.Orders.BatchOf(first));
        Assert.Equal(
            [game.Orders.BatchOf(first), game.Orders.BatchOf(first)],
            [game.Orders.BatchOf(new WorkOrderId(first.Value + 1)), game.Orders.BatchOf(new WorkOrderId(first.Value + 2))]);
    }

    [Fact]
    public void Confirm_AnOrderAlone_BelongsToNoBatch()
    {
        var game = new Game();

        var outcome = game.Confirm(Cut(10, 10));

        Assert.Equal(default, game.Orders.BatchOf(new WorkOrderId(outcome.ResultValue)));
    }

    // CA-33: no overlap.
    [Fact]
    public void Confirm_PartsThatShareACell_RejectsTheWholeBatch()
    {
        var game = new Game();

        var outcome = game.Confirm(Cut(20, 20), Part(Cut(22, 20)));

        Assert.False(outcome.Applied);
        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, outcome.Reason);
        Assert.Equal(0, game.Orders.Count);
    }

    // All or nothing: the first part is fine, the second stands on a building.
    [Fact]
    public void Confirm_OnePartThatCannotBeBuilt_CreatesNothing()
    {
        var game = new Game(building: Cell(31, 30));

        var outcome = game.Confirm(Cut(10, 10), Part(Cut(30, 30)));

        Assert.False(outcome.Applied);
        Assert.Equal(WorkOrderRejections.BuildingInFootprint, outcome.Reason);
        Assert.Equal(0, game.Orders.Count);
    }

    // CA-33: walls first, also those of the parts that come later.
    [Fact]
    public void ServiceOrder_AWallOfALaterPart_GoesBeforeTheCutsOfTheFirst()
    {
        var game = new Game();
        CellIndex[] line = [Cell(10, 40), Cell(11, 40), Cell(12, 40)];
        ImmutableArray<TargetCell> dug = [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))];
        var walled = new WorkOrderPart(dug, [new WallLine([.. line], StepDirection.North, Stone)]);

        Assert.True(game.Confirm(Cut(30, 20), walled).Applied);
        var served = new List<SegmentId>();
        game.Orders.AppendInServiceOrder(served);

        var tasks = served.Select(id => game.TaskOf(id)).ToList();
        Assert.Equal(Enumerable.Repeat(SegmentTask.Wall, 3), tasks.Take(3));
        Assert.DoesNotContain(SegmentTask.Wall, tasks.Skip(3));
        Assert.Contains(SegmentTask.Cut, tasks);
    }

    // The emptyings of the stores an order treads on come before its walls.
    [Fact]
    public void Create_WallsAfterAnEmptying_TiesEachSectionToItsOwnSegment()
    {
        var orders = new WorkOrders();
        var (first, second) = (Cell(10, 40), Cell(11, 40));
        ImmutableArray<TargetCell> At(CellIndex cell) => [new TargetCell(cell, new Elevation(Ground))];
        var wall = new PlannedWall(
            StepDirection.North,
            Stone,
            [first, second],
            [
                new PlannedSection(first, new Elevation(Ground), new Elevation(Ground + Metre)) { LengthMm = 2_000 },
                new PlannedSection(second, new Elevation(Ground), new Elevation(Ground + Metre)) { LengthMm = 2_000 },
            ]);

        var order = orders.Create(
            [
                new SegmentDefinition(SegmentTask.Emptying, default, At(Cell(30, 30))),
                new SegmentDefinition(SegmentTask.Wall, default, At(first)),
                new SegmentDefinition(SegmentTask.Wall, default, At(second)),
                new SegmentDefinition(SegmentTask.Cut, default, At(Cell(12, 40))),
            ],
            walls: [wall]);

        var segments = orders.Segments.Of(order).ToArray();
        Assert.True(orders.Walls.TryGet(orders.Walls.Of(order)[0], out var built));
        Assert.Equal(segments[1..3], built.Sections.Select(section => section.Segment));
    }

    // CA-H019-3a: the wall of a later part is as good as a built one.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Confirm_ACutThatUnderminesTheWallOfAnotherPart_RejectsTheWholeBatch(bool wallFirst)
    {
        var game = new Game();
        var walled = Walled();
        var undermining = Part(DugBesideTheWall());

        var outcome = wallFirst
            ? game.Confirm(walled.Area, walled.Walls, undermining)
            : game.Confirm(undermining.Area, walled);

        Assert.False(outcome.Applied);
        Assert.Equal(WorkOrderRejections.WallWithoutSupport, outcome.Reason);
        Assert.Equal(0, game.Orders.Count);
    }

    // CA-H019-3b: the wall of another part holds the fill beside it, as a built one does.
    [Fact]
    public void Evaluate_AFillBesideTheWallOfAnotherPart_IsWorkedOutAgainstThatWall()
    {
        var game = new Game();
        var walled = Walled();
        var fill = new WorkOrderPart([new TargetCell(Cell(11, 39), new Elevation(Ground + (2 * Metre)))]);

        var alone = game.Evaluate(fill);
        var inBatch = game.EvaluateBatch(walled, fill)[1];

        Assert.NotEqual(Describe(alone), Describe(inBatch));
    }

    // CA-H019-3b: the same when the fill cannot be built without that wall, as its bank would not land.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Confirm_AFillThatOnlyLandsAgainstTheWallOfAnotherPart_AppliesTheBatch(bool wallFirst)
    {
        const int Edge = 20;
        var game = new Game(dropsSouthOf: Edge);
        CellIndex[] line = [.. Enumerable.Range(25, 11).Select(x => Cell(x, Edge))];
        var walled = new WorkOrderPart(
            [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground)))],
            [new WallLine([.. line], StepDirection.North, Stone, HeightUnits: Metre)]);
        var fill = new WorkOrderPart([new TargetCell(Cell(30, Edge - 1), new Elevation(Ground + Metre))]);
        Assert.Equal(WorkOrderRejections.BatterDoesNotLand, game.Evaluate(fill).Reason);

        var outcome = wallFirst
            ? game.Confirm(walled.Area, walled.Walls, fill)
            : game.Confirm(fill.Area, walled);

        Assert.True(outcome.Applied, $"Rejected with {outcome.Reason}.");
    }

    // CA-H019-3c
    [Fact]
    public void Evaluate_TheOrderOfTheParts_DoesNotChangeWhatEachOneIs()
    {
        var game = new Game();
        var walled = Walled();
        var fill = new WorkOrderPart([new TargetCell(Cell(11, 39), new Elevation(Ground + (2 * Metre)))]);

        var forward = game.EvaluateBatch(walled, fill);
        var backward = game.EvaluateBatch(fill, walled);

        Assert.Equal(Describe(forward[0]), Describe(backward[1]));
        Assert.Equal(Describe(forward[1]), Describe(backward[0]));
    }

    // CA-H019-3d
    [Fact]
    public void Evaluate_PartsWithoutWalls_AreWhatTheyAreAlone()
    {
        var game = new Game();
        var first = Part(Cut(10, 10));
        var second = Part(Cut(30, 30));

        var inBatch = game.EvaluateBatch(first, second);

        Assert.Equal(Describe(game.Evaluate(first)), Describe(inBatch[0]));
        Assert.Equal(Describe(game.Evaluate(second)), Describe(inBatch[1]));
    }

    private static string Describe(WorkOrderEvaluation evaluation) => string.Join(
        '|',
        evaluation.Reason,
        string.Join(',', evaluation.Footprint.Select(cell => cell.Value)),
        string.Join(
            ',',
            evaluation.Segments.SelectMany(segment => segment.Cells.Select(cell => $"{cell.Cell.Value}:{cell.Target.Units}"))));

    // A wall along x at z = 40, with its ground dug a metre.
    private static WorkOrderPart Walled()
    {
        CellIndex[] line = [Cell(10, 40), Cell(11, 40), Cell(12, 40)];
        return new WorkOrderPart(
            [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))],
            [new WallLine([.. line], StepDirection.North, Stone)]);
    }

    // Two metres down, beside the end of the wall: below its base.
    private static ImmutableArray<TargetCell> DugBesideTheWall() =>
        [new TargetCell(Cell(13, 41), new Elevation(Ground - (2 * Metre)))];

    [Fact]
    public void ServiceOrder_WithoutABatch_IsByOrderAndSegment()
    {
        var game = new Game();
        CellIndex[] line = [Cell(10, 40), Cell(11, 40)];
        ImmutableArray<TargetCell> dug = [.. line.Select(cell => new TargetCell(cell, new Elevation(Ground - Metre)))];
        Assert.True(game.Confirm(Cut(30, 20)).Applied);
        Assert.True(game.Confirm(dug, walls: [new WallLine([.. line], StepDirection.North, Stone)]).Applied);

        var served = new List<SegmentId>();
        game.Orders.AppendInServiceOrder(served);

        Assert.Equal(SegmentTask.Cut, game.TaskOf(served[0]));
    }

    [Fact]
    public void Hash_TheSameOrdersInABatchOrApart_Differ()
    {
        var apart = new Game();
        apart.Confirm(Cut(10, 10));
        apart.Confirm(Cut(30, 30));
        var together = new Game();
        together.Confirm(Cut(10, 10), Part(Cut(30, 30)));

        Assert.NotEqual(apart.Hash(), together.Hash());
    }

    [Fact]
    public void CheckShape_AnEmptyPart_IsMalformed()
    {
        var command = new ConfirmWorkOrderCommand(Cut(10, 10), default, [Part([])]);

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(command));
        Assert.Null(ConfirmWorkOrderCommand.CheckShape(new ConfirmWorkOrderCommand(Cut(10, 10), default, [Part(Cut(30, 30))])));
    }

    [Fact]
    public void CheckShape_ACellRepeatedInAPart_IsMalformed()
    {
        var command = new ConfirmWorkOrderCommand(
            Cut(10, 10), default, [Part(Cut(30, 30).AddRange(Cut(30, 30)))]);

        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(command));
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheBatch()
    {
        var command = new ConfirmWorkOrderCommand(
            Cut(10, 10),
            default,
            [Part(Cut(30, 30)), new WorkOrderPart(Cut(40, 40), [new WallLine([Cell(5, 5)], StepDirection.South, Stone)])]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Area, read.Area);
        Assert.Equal(2, read.Batch.Length);
        Assert.Equal(command.Batch[0].Area, read.Batch[0].Area);
        Assert.Equal(command.Batch[1].Area, read.Batch[1].Area);
        Assert.Equal(StepDirection.South, Assert.Single(read.Batch[1].Walls).Facing);
        Assert.Equal([Cell(5, 5)], Assert.Single(read.Batch[1].Walls).Cells);
    }

    [Fact]
    public void Codec_ReadsVersionFourAsAnOrderWithoutABatch()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(4);
        writer.WriteCount(1);
        writer.Write(7);
        writer.Write(Ground);
        writer.WriteCount(0);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal([new TargetCell(new CellIndex(7), new Elevation(Ground))], read.Area);
        Assert.True(read.Batch.IsEmpty);
    }

    // CA-33: the earth and stone are shared, as in a road.
    [Fact]
    public void Balance_TheCutOfOnePartKeepsItsEarthForTheFillOfAnother()
    {
        var game = new CancelWorkOrderTests.Game();
        var (dug, raised) = TwoOrders(game);
        game.Orders.JoinBatch([dug, raised]);

        game.ExecuteCuts(dug);

        Assert.True(game.Committed(raised) > 0);
        Assert.Equal(game.Committed(dug), game.Committed(raised));
        Assert.Equal([dug, raised], game.Orders.SharingEarthWith(raised));
    }

    [Fact]
    public void Balance_WithoutABatch_EachOrderKeepsItsOwn()
    {
        var game = new CancelWorkOrderTests.Game();
        var (dug, raised) = TwoOrders(game);

        game.ExecuteCuts(dug);

        Assert.Equal(0, game.Committed(raised));
    }

    [Fact]
    public void GroupOf_ABatch_IsNeitherAnOrderNorARoad()
    {
        var game = new CancelWorkOrderTests.Game();
        var (dug, raised) = TwoOrders(game);
        game.Orders.JoinBatch([dug, raised]);

        var group = CommittedEarth.GroupOf(game.Orders, raised);

        Assert.Equal(group, CommittedEarth.GroupOf(game.Orders, dug));
        Assert.DoesNotContain(group.Value, new[] { dug.Value, raised.Value });
        Assert.NotEqual(RoadWorkOrders.CommitGroupOf(new RoadGroupId(1)), group.Value);
    }

    // CA-22
    [Fact]
    public void Cancel_AnOrderOfABatch_CancelsTheOthersAndKeepsTheFinished()
    {
        var game = new CancelWorkOrderTests.Game();
        var (first, second) = TwoOrders(game);
        var done = game.Order(Dug(20, 20));
        game.Execute(done);
        game.Orders.JoinBatch([first, second, done]);

        game.Cancel(second);

        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(first));
        Assert.Equal(WorkOrderState.Cancelled, game.StateOf(second));
        Assert.Equal(WorkOrderState.Finished, game.StateOf(done));
        Assert.All(game.Segments(first), id => Assert.Equal(SegmentState.Cancelled, game.StateOf(id)));
    }

    [Fact]
    public void Cancel_AnOrderAlone_LeavesTheOthersAsTheyWere()
    {
        var game = new CancelWorkOrderTests.Game();
        var (first, second) = TwoOrders(game);

        game.Cancel(first);

        Assert.Equal(WorkOrderState.ConfirmedNotStarted, game.StateOf(second));
    }

    // CA-16
    [Fact]
    public void BatchOf_WhenEveryOrderIsFinished_IsForgotten()
    {
        var game = new CancelWorkOrderTests.Game();
        var (first, second) = TwoOrders(game);
        game.Orders.JoinBatch([first, second]);

        game.Execute(first);
        Assert.NotEqual(default, game.Orders.BatchOf(first));
        game.Execute(second);

        Assert.Equal(default, game.Orders.BatchOf(first));
        Assert.Equal(default, game.Orders.BatchOf(second));
    }

    [Fact]
    public void BatchOf_WhenEveryOrderIsCancelled_IsForgotten()
    {
        var game = new CancelWorkOrderTests.Game();
        var (first, second) = TwoOrders(game);
        game.Orders.JoinBatch([first, second]);

        game.Cancel(first);

        Assert.Equal(default, game.Orders.BatchOf(first));
        Assert.Equal(default, game.Orders.BatchOf(second));
    }

    // An order that digs five cells two metres and another that raises two a metre, far apart.
    private static (WorkOrderId Dug, WorkOrderId Raised) TwoOrders(CancelWorkOrderTests.Game game)
    {
        var dug = game.Order(
            [.. Enumerable.Range(10, 5).Select(x => new TargetCell(Cell(x, 10), new Elevation(Ground - (2 * Metre))))]);
        var raised = game.Order(
            [.. Enumerable.Range(40, 2).Select(x => new TargetCell(Cell(x, 40), new Elevation(Ground + Metre)))]);
        return (dug, raised);
    }

    private static ImmutableArray<TargetCell> Dug(int x, int z) =>
        [new TargetCell(Cell(x, z), new Elevation(Ground - (2 * Metre)))];

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static ImmutableArray<TargetCell> Cut(int x, int z) =>
        [new TargetCell(Cell(x, z), new Elevation(Ground - Metre))];

    private static WorkOrderPart Part(ImmutableArray<TargetCell> area) => new(area);

    // A flat valley of silt, the queue and the handler.
    private sealed class Game
    {
        private readonly CommandQueue _queue;
        private readonly WorkOrderValidation _validation;

        public Game(CellIndex? building = null, int dropsSouthOf = Side)
        {
            var occupancy = new byte[Side * Side];
            if (building is { } cell)
            {
                occupancy[cell.Value] = (byte)CellOccupancy.NoBuilding;
            }

            var terrain = Flat(occupancy, dropsSouthOf);
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var id = stockpiles.Add([new CellIndex((Side * Side) - 1)], new StorageSites(resources).Create());
            stockpiles.MarkPrepared(id);
            _validation = new WorkOrderValidation(
                terrain,
                Substrates,
                TerraformingSamples.Parameters,
                Orders,
                SurplusDoubles.Surplus(terrain, Orders, stockpiles, ["silt"], Substrates, Side));
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["validation"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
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

        public WorkOrders Orders { get; } = new();

        public CommandOutcome Confirm(
            ImmutableArray<TargetCell> area, params WorkOrderPart[] batch) =>
            Send(new ConfirmWorkOrderCommand(area, default, [.. batch]));

        public CommandOutcome Confirm(ImmutableArray<TargetCell> area, ImmutableArray<WallLine> walls) =>
            Send(new ConfirmWorkOrderCommand(area, walls));

        public CommandOutcome Confirm(
            ImmutableArray<TargetCell> area, ImmutableArray<WallLine> walls, params WorkOrderPart[] batch) =>
            Send(new ConfirmWorkOrderCommand(area, walls, [.. batch]));

        public WorkOrderEvaluation Evaluate(WorkOrderPart part) => EvaluateBatch(part)[0];

        public List<WorkOrderEvaluation> EvaluateBatch(params WorkOrderPart[] parts) =>
            WorkOrderBatch.EvaluateAll(_validation, parts);

        public SegmentTask TaskOf(SegmentId id)
        {
            Assert.True(Orders.Segments.TryGet(id, out var segment));
            return segment.Task;
        }

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        private CommandOutcome Send(ConfirmWorkOrderCommand command)
        {
            var ticket = _queue.PlayerInbox.Submit(command);
            _queue.ApplyPending(1);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // Flat up to the row given; south of it the ground falls a metre a row, more than a fill bank does.
        private static TerrainGrid Flat(byte[] occupancy, int dropsSouthOf)
        {
            int[] surface =
            [
                .. Enumerable.Range(0, Side * Side)
                    .Select(cell => Ground - (Math.Max(0, (cell / Side) - dropsSouthOf) * Metre)),
            ];
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(level => level - (10 * Metre)).ToArray(),
                Occupancy = occupancy,
            });
        }
    }
}
