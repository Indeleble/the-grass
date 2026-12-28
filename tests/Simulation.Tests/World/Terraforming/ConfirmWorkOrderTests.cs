using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Confirming a work order and whether it can be built (terraforming, rules 11 and 16).
public class ConfirmWorkOrderTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Metre = Elevation.UnitsPerMetre;
    private const byte Silt = 0;
    private const long AnyStep = 3;
    private const string Mod = "example.mod";
    private const string Validation = "validation";

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // CA-17a
    [Fact]
    public void Confirm_TheBatterAloneTouchesABuilding_IsRejected()
    {
        var game = new Game(building: Cell(21, 20));

        var outcome = game.Confirm(Cut(20, 20));

        AssertRejected(WorkOrderRejections.BuildingInFootprint, outcome);
        Assert.Equal(0, game.Orders.Count);
    }

    [Fact]
    public void Confirm_ABuildingJustOutsideTheFootprint_IsAccepted()
    {
        var game = new Game(building: Cell(23, 20));

        Assert.True(game.Confirm(Cut(20, 20)).Applied);
    }

    // CA-18: the two footprints share cell (21, 20) by their batters alone.
    [Fact]
    public void Confirm_SharingACellWithAnUnfinishedOrder_IsRejected()
    {
        var game = new Game();
        Assert.True(game.Confirm(Cut(20, 20)).Applied);

        AssertRejected(WorkOrderRejections.OverlapsWorkOrder, game.Confirm(Cut(22, 20)));
        Assert.Equal(1, game.Orders.Count);
    }

    [Fact]
    public void Confirm_TouchingAnUnfinishedOrderWithoutSharingACell_IsAccepted()
    {
        var game = new Game();
        Assert.True(game.Confirm(Cut(20, 20)).Applied);

        Assert.True(game.Confirm(Cut(23, 20)).Applied);
    }

    [Fact]
    public void Confirm_OverAFinishedOrder_IsAccepted()
    {
        var game = new Game();
        var first = game.Confirm(Cut(20, 20));

        game.Finish(new WorkOrderId(first.ResultValue));

        Assert.True(game.Confirm(Cut(20, 20)).Applied);
    }

    // CA-61
    [Fact]
    public void TryGetUnfinishedAt_AnswersForTheWholeFootprintUntilTheOrderEnds()
    {
        var game = new Game();
        var id = new WorkOrderId(game.Confirm(Cut(20, 20)).ResultValue);

        Assert.True(game.Orders.TryGetUnfinishedAt(Cell(21, 20), out var found));
        Assert.Equal(id, found);
        Assert.False(game.Orders.TryGetUnfinishedAt(Cell(23, 20), out _));

        game.Finish(id);

        Assert.False(game.Orders.TryGetUnfinishedAt(Cell(20, 20), out _));
    }

    [Fact]
    public void TryGetUnfinishedAt_ACancelledOrder_AnswersNothing()
    {
        var game = new Game();
        var id = new WorkOrderId(game.Confirm(Cut(20, 20)).ResultValue);

        Assert.True(game.Orders.TryMove(id, WorkOrderState.Cancelled));

        Assert.False(game.Orders.TryGetUnfinishedAt(Cell(20, 20), out _));
    }

    // CA-30b
    [Theory]
    [InlineData(1, 2, 3)]
    [InlineData(1, 3, 2)]
    [InlineData(2, 1, 3)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 1, 2)]
    [InlineData(3, 2, 1)]
    public void Confirm_InAnyOrderOfArrival_GivesIdsInSequenceAndTheSameHash(int first, int second, int third)
    {
        var expected = new Game();
        expected.ArriveWithSequences(1, 2, 3);
        var game = new Game();

        var tickets = game.ArriveWithSequences(first, second, third);

        foreach (var ticket in tickets)
        {
            Assert.True(game.Queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.Equal(ticket.Sequence, outcome.ResultValue);
        }

        Assert.Equal(expected.Hash(), game.Hash());
    }

    // CA-30d
    [Theory]
    [InlineData(20, 22)]
    [InlineData(22, 20)]
    public void Confirm_TwoOverlappingInOneStep_TheFirstSequenceWins(int firstX, int secondX)
    {
        var game = new Game();
        var alone = new Game();
        alone.Confirm(Cut(firstX, 20));
        var sink = game.Queue.SinkForSystem(Validation);
        var first = sink.Emit(new ConfirmWorkOrderCommand(Cut(firstX, 20)));
        var second = sink.Emit(new ConfirmWorkOrderCommand(Cut(secondX, 20)));

        game.Queue.ApplyPending(AnyStep);

        Assert.True(game.OutcomeOf(first).Applied);
        AssertRejected(WorkOrderRejections.OverlapsWorkOrder, game.OutcomeOf(second));
        Assert.Equal(alone.Hash(), game.Hash());
    }

    // CA-30c
    [Fact]
    public void Confirm_FromAModAndFromThePlayer_GivesTheSameResultAndReason()
    {
        var player = new Game(building: Cell(41, 40));
        var mod = new Game(building: Cell(41, 40));

        var byPlayer = new[] { player.Confirm(Cut(20, 20)), player.Confirm(Cut(40, 40)) };
        var byMod = new[] { mod.ConfirmFromMod(Cut(20, 20)), mod.ConfirmFromMod(Cut(40, 40)) };

        Assert.Equal(
            byPlayer.Select(outcome => (outcome.Applied, outcome.Reason, outcome.ResultValue)),
            byMod.Select(outcome => (outcome.Applied, outcome.Reason, outcome.ResultValue)));
        AssertRejected(WorkOrderRejections.BuildingInFootprint, byMod[1]);
        Assert.Equal(player.Hash(), mod.Hash());
    }

    // CA-29e
    [Theory]
    [InlineData(20)]
    [InlineData(21)]
    public void Confirm_ChangingACellOfAFaceWithAChannel_IsRejectedUntilItIsRemoved(int x)
    {
        var game = new Game();
        var face = Shape.EastFace(Cell(20, 20));
        game.Edit(TerrainEdit.ChannelPlacement(
            new[] { new FaceChannelRow(face, WidthCm: 40, BedUnits: 3_000, LengthMm: 2_000, 0, IsConduit: false) }));

        AssertRejected(WorkOrderRejections.HydraulicWork, game.Confirm(Cut(x, 20)));
        Assert.Equal(0, game.Orders.Count);

        game.Edit(TerrainEdit.ChannelRemoval(new[] { face }));

        Assert.True(game.Confirm(Cut(x, 20)).Applied);
    }

    // CA-93a: nothing the validation reads holds depths of water, so the water of the day cannot change its
    // answer. The forecast only says how many stockpiles will be made, which changes hours and never validity.
    [Fact]
    public void Validation_ReadsNothingOfTheWater()
    {
        var read = typeof(WorkOrderValidation).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single().GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ToArray();

        Assert.Equal(
            [typeof(ITerrainReader), typeof(IReadOnlyList<Substrate>), typeof(TerraformingParameters),
                typeof(IWorkOrderSites), typeof(ISurplusForecast), typeof(IStoreSites)],
            read);
    }

    // One cell of 4 m² cut 1 m is 4 m³ at 2 h/m³, and its eight batter cells are cut too.
    [Fact]
    public void Evaluate_ACut_CostsTheExcavationOfAreaAndBatters()
    {
        var game = new Game();

        var evaluation = game.Evaluate(Cut(20, 20));

        var expected = TargetSurface
            .Of(game.Terrain, Game.Substrates, TerraformingSamples.Parameters.MaxBatterWidthM, Cut(20, 20).AsSpan())
            .Cells.Sum(cell => (long)(cell.Current.Units - cell.Target.Units) * 400);
        Assert.Equal(new Duration(expected * 36 / 5), evaluation.Work);
        Assert.Equal(evaluation.Footprint, game.Evaluate(Cut(20, 20)).Footprint);
    }

    [Fact]
    public void Evaluate_AFill_CostsTheFillRate()
    {
        var game = new Game();

        var evaluation = game.Evaluate([new TargetCell(Cell(20, 20), new Elevation(Ground + Metre))]);

        Assert.All(evaluation.Segments, segment => Assert.Equal(SegmentTask.Fill, segment.Task));
        Assert.True(evaluation.Work.Milliseconds >= 4 * 3_600_000);
    }

    [Fact]
    public void Confirm_CreatesTheOrderWithTheSegmentsOfTheEvaluation()
    {
        var game = new Game();
        var evaluation = game.Evaluate(Cut(20, 20));

        var id = new WorkOrderId(game.Confirm(Cut(20, 20)).ResultValue);

        Assert.NotEmpty(evaluation.Segments);
        Assert.Equal(evaluation.Segments.Count, game.Orders.Segments.Of(id).Length);
        Assert.Equal(evaluation.Work, game.Orders.WorkOf(id));
    }

    [Fact]
    public void Confirm_ACellOffTheMap_IsRejected()
    {
        var game = new Game();

        var outcome = game.Confirm([new TargetCell(new CellIndex(Side * Side), new Elevation(Ground))]);

        AssertRejected(WorkOrderRejections.NotOnMap, outcome);
    }

    [Fact]
    public void Confirm_ABatterThatDoesNotLand_IsRejected()
    {
        var game = new Game();

        var outcome = game.Confirm([new TargetCell(Cell(32, 32), new Elevation(Ground - (40 * Metre)))]);

        AssertRejected(WorkOrderRejections.BatterDoesNotLand, outcome);
    }

    [Fact]
    public void Confirm_ASurfaceTooSteepInsideTheArea_IsRejected()
    {
        var game = new Game();

        var outcome = game.Confirm(
        [
            new TargetCell(Cell(20, 20), new Elevation(Ground - (3 * Metre))),
            new TargetCell(Cell(21, 20), new Elevation(Ground)),
            new TargetCell(Cell(20, 21), new Elevation(Ground)),
        ]);

        AssertRejected(WorkOrderRejections.SlopeTooSteep, outcome);
    }

    [Fact]
    public void CheckShape_ARepeatedOrEmptyArea_IsMalformed()
    {
        var game = new Game();
        var sink = game.Queue.SinkForSystem(Validation);
        var repeated = Cut(20, 20).AddRange(Cut(20, 20));

        Assert.Throws<ArgumentException>(() => sink.Emit(new ConfirmWorkOrderCommand(repeated)));
        Assert.Throws<ArgumentException>(() => sink.Emit(new ConfirmWorkOrderCommand([])));
    }

    [Fact]
    public void Register_DeclaresTerraformingConfirm()
    {
        var types = new CommandTypeRegistry();

        ConfirmWorkOrder.Register(types);

        var declaration = types.Get("terraforming.confirm").Declaration;
        Assert.Equal(9, declaration.Version);
        Assert.Equal(ApplyStage.General, declaration.Stage);
        Assert.Equal([CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod], declaration.Origins);
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheArea()
    {
        var command = new ConfirmWorkOrderCommand(
            [new TargetCell(Cell(3, 4), new Elevation(-5)), new TargetCell(Cell(1, 1), new Elevation(Ground))]);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Area, read.Area);
    }

    [Fact]
    public void Codec_ANegativeCell_IsInvalidData()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(1);
        writer.WriteCount(1);
        writer.Write(-1);
        writer.Write(0);

        Assert.Throws<InvalidDataException>(
            () => Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // One cell dug a metre: its batters take the eight cells around it.
    private static ImmutableArray<TargetCell> Cut(int x, int z) =>
        [new TargetCell(Cell(x, z), new Elevation(Ground - Metre))];

    private static void AssertRejected(ReasonCode reason, CommandOutcome outcome)
    {
        Assert.False(outcome.Applied);
        Assert.Equal(reason, outcome.Reason);
    }

    // A flat valley of silt, the queue and the handler.
    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;

        public Game(CellIndex? building = null)
        {
            var occupancy = new byte[Side * Side];
            if (building is { } cell)
            {
                occupancy[cell.Value] = (byte)CellOccupancy.NoBuilding;
            }

            Terrain = Flat(occupancy);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, RoomForTheEarth());
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            Queue = new CommandQueue(types, new EmitterTable([Validation], [Mod]));
            Queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
        }

        // A stockpile out of the way takes what is cut, so the work here is only that of the ground.
        private StockpileSurplus RoomForTheEarth()
        {
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var id = stockpiles.Add([new CellIndex((Side * Side) - 1)], new StorageSites(resources).Create());
            stockpiles.MarkPrepared(id);
            return SurplusDoubles.Surplus(Terrain, Orders, stockpiles, ["silt"], Substrates, Side);
        }

        public static IReadOnlyList<Substrate> Substrates { get; } =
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

        public CommandQueue Queue { get; }

        public WorkOrderEvaluation Evaluate(ImmutableArray<TargetCell> area) => _validation.Evaluate(area.AsSpan());

        public CommandOutcome Confirm(ImmutableArray<TargetCell> area) =>
            Send(Queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(area)));

        public CommandOutcome ConfirmFromMod(ImmutableArray<TargetCell> area) =>
            Send(Queue.SinkForMod(Mod).Emit(new ConfirmWorkOrderCommand(area)));

        public CommandOutcome OutcomeOf(CommandTicket ticket)
        {
            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        // Three orders apart from each other; the one of sequence n is always the same.
        public CommandTicket[] ArriveWithSequences(params int[] sequences)
        {
            var emitter = new EmitterTable([Validation], [Mod]).OfSystem(Validation);
            var tickets = sequences
                .Select(sequence => new CommandTicket(CommandOrigin.System, emitter, sequence))
                .ToArray();
            foreach (var ticket in tickets)
            {
                var command = new ConfirmWorkOrderCommand(Cut((int)ticket.Sequence * 10, 20));
                Queue.Enqueue(ticket, ticket.Sequence, in command);
            }

            Queue.ApplyPending(AnyStep);
            return tickets;
        }

        public void Edit(TerrainEdit edit)
        {
            var editor = new TerrainEditor(Terrain);
            Assert.True(editor.CanApply(edit, out _));
            editor.Apply(edit);
        }

        public void Finish(WorkOrderId id)
        {
            Assert.True(Orders.TryMove(id, WorkOrderState.Started));
            foreach (var segment in Orders.Segments.Of(id).ToArray())
            {
                Assert.True(Orders.TryMove(segment, SegmentState.InProgress));
                Assert.True(Orders.TryMove(segment, SegmentState.Finished));
            }

            Assert.True(Orders.TryMove(id, WorkOrderState.Finished));
        }

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            Queue.ApplyPending(AnyStep);
            return OutcomeOf(ticket);
        }

        private static TerrainGrid Flat(byte[] occupancy)
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - (2 * Metre)).ToArray(),
                Occupancy = occupancy,
            });
        }
    }
}
