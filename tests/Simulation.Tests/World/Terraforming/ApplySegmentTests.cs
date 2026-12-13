using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// A finished segment changes the ground (terraforming, rules 2, 3, 6 and 11).
public class ApplySegmentTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const string Double = "works";

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly string[] SubstrateIds = ["silt", "gravel"];

    // CA-01
    [Fact]
    public void Validation_AConfirmedOrder_LeavesEveryCellAtItsTargetAndFinishesIt()
    {
        var game = new Game();
        var area = Level([Cell(20, 20), Cell(21, 20), Cell(22, 20), Cell(23, 20), Cell(24, 20)], Ground - Metre);
        var order = game.Confirm(area);
        var footprint = game.Evaluate(area).Footprint;

        game.Run(2);

        Assert.All(area, cell => Assert.Equal(cell.Target, game.Terrain.Surface(cell.Cell)));
        Assert.All(footprint, cell => Assert.True(game.Terrain.Surface(cell).Units <= Ground));
        Assert.True(game.Orders.TryGetState(order, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
    }

    // CA-04
    [Fact]
    public void Validation_NeverShowsAHeightBetweenTheInitialAndTheFinalOne()
    {
        var game = new Game();
        var cell = Cell(20, 20);
        game.Confirm(Level([cell], Ground - (3 * Metre / 2)));

        var seen = new List<int>();
        for (var step = 0; step < 4; step++)
        {
            game.Run(1);
            seen.Add(game.Terrain.Surface(cell).Units);
        }

        Assert.Equal([Ground - (3 * Metre / 2)], seen.Where(units => units != Ground).Distinct());
    }

    // CA-03
    [Fact]
    public void Validation_WithoutConfirming_TheHashDoesNotChangeInAThousandSteps()
    {
        var game = new Game();
        var initial = game.Hash();
        game.Evaluate(Level([Cell(20, 20)], Ground - Metre));

        game.Run(1_000);

        Assert.Equal(initial, game.Hash());
    }

    // CA-08a: at exactly the depth of the top layer it is used up and nothing of the gravel has been taken.
    [Theory]
    [InlineData(10_000, 0)]
    [InlineData(10_100, 100)]
    public void Cut_OfSiltOverGravel_TakesGravelOnlyBelowTheTopLayer(int depth, int gravelTaken)
    {
        var game = new Game();
        var cell = Cell(20, 20);
        var gravelTop = game.Terrain.Column(cell).BottomTop.Units;

        game.Dig(cell, depth);

        var column = game.Terrain.Column(cell);
        Assert.Equal(0, column.TopLayerThickness);
        Assert.Equal(Gravel, column.BottomSubstrate);
        Assert.Equal(gravelTop - gravelTaken, column.BottomTop.Units);
    }

    // CA-08b
    [Fact]
    public void Fill_GravelAndThenSiltWithSoil_StacksThemInThatOrder()
    {
        var game = new Game(topSubstrate: Gravel);
        var cell = Cell(20, 20);

        game.Raise(cell, Metre / 2, Gravel, hasSoil: false);
        game.Raise(cell, Metre, Silt, hasSoil: true);

        var column = game.Terrain.Column(cell);
        Assert.Equal(2, column.FillCount);
        Assert.Equal((Silt, Metre, true), Stratum(column, 0));
        Assert.Equal((Gravel, Metre / 2, false), Stratum(column, 1));
        Assert.Equal(Gravel, column.BottomSubstrate);
        Assert.Equal(Ground + (3 * Metre / 2), game.Terrain.Surface(cell).Units);
    }

    // CA-08c
    [Fact]
    public void Cut_TakesTheFillBeforeTheOriginalGround()
    {
        var game = new Game();
        var cell = Cell(20, 20);
        game.Raise(cell, Metre, Gravel, hasSoil: false);
        var original = game.Terrain.Column(cell).TopLayerThickness;

        game.Dig(cell, 6_000);

        var first = game.Terrain.Column(cell);
        Assert.Equal((Gravel, 4_000, false), Stratum(first, 0));
        Assert.Equal(original, first.TopLayerThickness);

        game.Dig(cell, 6_000);

        var second = game.Terrain.Column(cell);
        Assert.Equal(0, second.FillCount);
        Assert.Equal(original - 2_000, second.TopLayerThickness);
    }

    // CA-09: whether the soil is a fertile layer is for world/soil to say; the column keeps what it reads.
    [Fact]
    public void Fill_ThinSiltWithSoil_KeepsItsSoilMarkAndAddsUpWithTheNextOne()
    {
        var game = new Game(topSubstrate: Gravel);
        var cell = Cell(20, 20);

        game.Raise(cell, Metre / 2, Silt, hasSoil: true);

        Assert.Equal((Silt, Metre / 2, true), Stratum(game.Terrain.Column(cell), 0));

        game.Raise(cell, Metre / 2, Silt, hasSoil: true);

        var column = game.Terrain.Column(cell);
        var soil = 0;
        for (var depth = 0; depth < column.FillCount && Stratum(column, depth).HasSoil; depth++)
        {
            soil += Stratum(column, depth).Thickness;
        }

        Assert.Equal(Metre, soil);
    }

    // CA-30a
    [Fact]
    public void Validation_TwiceWithTheSameCommands_GivesTheSameHash()
    {
        static ulong Play()
        {
            var game = new Game();
            game.Confirm(Level([Cell(20, 20), Cell(21, 20)], Ground - Metre));
            game.Confirm(Level([Cell(40, 40)], Ground + Metre));
            game.Run(3);
            return game.Hash();
        }

        var untouched = new Game().Hash();

        Assert.NotEqual(untouched, Play());
        Assert.Equal(Play(), Play());
    }

    // CA-77: the sequence is given in order of segment id; what changes is the order of arrival.
    [Theory]
    [InlineData(1, 2, 3)]
    [InlineData(1, 3, 2)]
    [InlineData(2, 1, 3)]
    [InlineData(2, 3, 1)]
    [InlineData(3, 1, 2)]
    [InlineData(3, 2, 1)]
    public void Apply_ThreeSegmentsOfOneStep_GoByIdWhateverTheOrderOfArrival(int first, int second, int third)
    {
        var expected = new Game();
        expected.ApplyThreeArrivingAs(1, 2, 3);
        var game = new Game();

        game.ApplyThreeArrivingAs(first, second, third);

        Assert.Equal([Cell(10, 20), Cell(20, 20), Cell(30, 20)], game.Edited);
        Assert.Equal(expected.Hash(), game.Hash());
    }

    [Fact]
    public void Validation_AppliesThePendingSegmentsByOrderAndSegment()
    {
        var game = new Game();
        game.Order(Cell(40, 40), Cell(2, 2));
        game.Order(Cell(10, 20));

        game.Run(2);

        Assert.Equal([Cell(40, 40), Cell(2, 2), Cell(10, 20)], game.Edited);
    }

    // CA-89
    [Fact]
    public void Apply_ASegmentWorkedOffInAStep_ChangesTheGroundInPhaseOneOfTheNext()
    {
        var cell = Cell(20, 20);
        var game = new Game(worksAt: 2);
        game.Confirm(Level([cell], Ground - Metre), withExecutor: false);

        game.Run(1);
        game.Run(1);

        Assert.Equal(Ground, game.Terrain.Surface(cell).Units);
        Assert.DoesNotContain(game.SeenByWater, seen => seen.Edit.Cell == cell);

        game.Run(1);

        Assert.Equal(Ground - Metre, game.Terrain.Surface(cell).Units);
        Assert.Contains((3L, new BedElevationEdit(cell, new Elevation(Ground - Metre))), game.SeenByWater);
    }

    [Fact]
    public void Apply_ASegmentAlreadyFinished_IsRejected()
    {
        var game = new Game();
        game.Dig(Cell(20, 20), Metre);

        var outcome = game.Apply(game.LastSegment, Silt, hasSoil: false);

        Assert.False(outcome.Applied);
        Assert.Equal(SegmentRejections.NotPending, outcome.Reason);
        Assert.Equal(Ground - Metre, game.Terrain.Surface(Cell(20, 20)).Units);
    }

    [Fact]
    public void Apply_ASegmentThatDoesNotExist_IsRejected()
    {
        var game = new Game();

        var outcome = game.Apply(new SegmentId(99), Silt, hasSoil: false);

        Assert.Equal(SegmentRejections.NotPending, outcome.Reason);
    }

    [Fact]
    public void Apply_WithACellTheTerrainRefuses_ChangesNothing()
    {
        var game = new Game();
        var order = game.Orders.Create(
        [
            new SegmentDefinition(
                SegmentTask.Cut, new Duration(1), Level([Cell(20, 20), Cell(21, 20)], Ground - Metre)),
        ]);
        game.Edit(TerrainEdit.ChannelPlacement(new[]
        {
            new FaceChannelRow(Shape.EastFace(Cell(21, 20)), 40, BedUnits: 3_000, LengthMm: 2_000, 0, false),
        }));
        var before = game.Hash();

        var outcome = game.Apply(game.Orders.Segments.Of(order)[0], Silt, hasSoil: false);

        Assert.Equal(TerrainEditReasons.CellBlocked, outcome.Reason);
        Assert.Equal(before, game.Hash());
    }

    [Fact]
    public void Apply_ACellAlreadyAtItsTargetOrPastIt_IsLeftAlone()
    {
        var game = new Game();
        game.Dig(Cell(20, 20), 2 * Metre);
        var order = game.Orders.Create(
        [
            new SegmentDefinition(
                SegmentTask.Cut, new Duration(1), Level([Cell(20, 20), Cell(21, 20)], Ground - Metre)),
        ]);

        var outcome = game.Apply(game.Orders.Segments.Of(order)[0], Silt, hasSoil: false);

        Assert.True(outcome.Applied);
        Assert.Equal(Ground - (2 * Metre), game.Terrain.Surface(Cell(20, 20)).Units);
        Assert.Equal(Ground - Metre, game.Terrain.Surface(Cell(21, 20)).Units);
    }

    [Fact]
    public void Register_DeclaresApplySegmentInTheTerrainStage()
    {
        var types = new CommandTypeRegistry();

        ApplySegment.Register(types);

        var declaration = types.Get("terraforming.apply_segment").Declaration;
        Assert.Equal(1, declaration.Version);
        Assert.Equal(ApplyStage.Terrain, declaration.Stage);
        Assert.Equal([CommandOrigin.System], declaration.Origins);
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheCommand()
    {
        var command = new ApplySegmentCommand(new SegmentId(7), Gravel, HasSoil: true);
        var codecs = Codecs();
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ApplySegmentCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command, read);
    }

    [Theory]
    [InlineData(0, "silt")]
    [InlineData(-1, "silt")]
    [InlineData(1, "marble")]
    public void Codec_ASegmentOrSubstrateThatCannotBe_IsInvalidData(long segment, string substrate)
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.apply_segment");
        writer.Write(1);
        writer.Write(segment);
        writer.Write(substrate);
        writer.Write(false);

        Assert.Throws<InvalidDataException>(
            () => Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ApplySegment.Register(types);
        var codecs = new CommandCodecs(types);
        ApplySegmentCodec.AddTo(codecs, SubstrateIds);
        return codecs;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static ImmutableArray<TargetCell> Level(CellIndex[] cells, int units) =>
        [.. cells.Select(cell => new TargetCell(cell, new Elevation(units)))];

    private static (byte Substrate, int Thickness, bool HasSoil) Stratum(StrataColumnView column, int depth)
    {
        var fill = column.FillFromTop(depth);
        return (fill.Substrate, fill.Thickness, fill.HasSoil);
    }

    // A flat valley with a metre of top layer over gravel, the two handlers and the loop.
    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;
        private readonly CommandQueue _queue;
        private readonly Spy _editor;
        private readonly ValidationModeExecutor _executor;
        private readonly Switch _executing;
        private readonly SimulationStep _step;

        public Game(byte topSubstrate = Silt, long worksAt = 0)
        {
            Terrain = Flat(topSubstrate);
            _editor = new Spy(new TerrainEditor(Terrain));
            _validation = new WorkOrderValidation(
                Terrain,
                Substrates,
                TerraformingSamples.Parameters,
                Orders,
                SurplusDoubles.Surplus(
                    Terrain,
                    Orders,
                    SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)),
                    SubstrateIds,
                    Substrates,
                    Side));
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([Double, "terraforming"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
            _queue.RegisterHandler(
                SurplusDoubles.ApplyHandler(Terrain, _editor, Orders, SubstrateIds, Substrates, Side));
            _executor = new ValidationModeExecutor(Orders, _queue.SinkForSystem("terraforming"), Silt, hasSoil: false);
            _executing = new Switch(_executor);
            List<IStepProcess> processes = [_executing, Terrain.ChangeRecorder, new Water(this)];
            if (worksAt > 0)
            {
                processes.Add(new Works(this, worksAt));
            }

            _step = new SimulationStep(new WorldTimeParameters(60, 2_400, 15, 0), _queue, processes);
        }

        private static IReadOnlyList<Substrate> Substrates { get; } =
            [.. Enumerable.Repeat(Soil(), 2)];

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; } = new();

        public IReadOnlyList<CellIndex> Edited => _editor.FirstCells;

        public List<(long Step, BedElevationEdit Edit)> SeenByWater { get; } = [];

        public SegmentId LastSegment { get; private set; }

        public WorkOrderEvaluation Evaluate(ImmutableArray<TargetCell> area) => _validation.Evaluate(area.AsSpan());

        // Confirmed between steps; the executor only acts inside Run.
        public WorkOrderId Confirm(ImmutableArray<TargetCell> area, bool withExecutor = true)
        {
            _executing.IsOn = withExecutor;
            var outcome = Send(_queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(area)));
            Assert.True(outcome.Applied);
            return new WorkOrderId(outcome.ResultValue);
        }

        // An order with one cut of one cell per cell given, without batters.
        public void Order(params CellIndex[] cells) => Orders.Create(
        [
            .. cells.Select(cell => new SegmentDefinition(
                SegmentTask.Cut, new Duration(1), Level([cell], Ground - Metre))),
        ]);

        public void Run(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _step.Run();
            }
        }

        public CommandOutcome Apply(SegmentId segment, byte substrate, bool hasSoil) =>
            Send(_queue.SinkForSystem(Double).Emit(new ApplySegmentCommand(segment, substrate, hasSoil)));

        public void Dig(CellIndex cell, int depth) =>
            ChangeOne(cell, SegmentTask.Cut, Terrain.Surface(cell).Units - depth, Silt, hasSoil: false);

        public void Raise(CellIndex cell, int thickness, byte substrate, bool hasSoil) =>
            ChangeOne(cell, SegmentTask.Fill, Terrain.Surface(cell).Units + thickness, substrate, hasSoil);

        public void Edit(TerrainEdit edit)
        {
            var editor = new TerrainEditor(Terrain);
            Assert.True(editor.CanApply(edit, out _));
            editor.Apply(edit);
        }

        public void ApplyThreeArrivingAs(params int[] arrival)
        {
            var segments = Enumerable.Range(1, arrival.Length)
                .Select(rank => 10 * rank)
                .Select(x => Orders.Segments.Of(Orders.Create(
                    [new SegmentDefinition(SegmentTask.Cut, new Duration(1), Level([Cell(x, 20)], Ground - Metre))]))[0])
                .ToArray();
            var emitter = new EmitterTable([Double, "terraforming"], []).OfSystem(Double);
            foreach (var rank in arrival)
            {
                var command = new ApplySegmentCommand(segments[rank - 1], Silt, HasSoil: false);
                _queue.Enqueue(new CommandTicket(CommandOrigin.System, emitter, rank), rank, in command);
            }

            _queue.ApplyPending(1);
        }

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Terrain.WriteState(writer);
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        // One segment over one cell, without going through the batters of a confirmed order.
        private void ChangeOne(CellIndex cell, SegmentTask task, int target, byte substrate, bool hasSoil)
        {
            var order = Orders.Create(
                [new SegmentDefinition(task, new Duration(1), Level([cell], target))]);
            LastSegment = Orders.Segments.Of(order)[0];
            Assert.True(Apply(LastSegment, substrate, hasSoil).Applied);
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(_step.StepCount + 1);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        private static Substrate Soil() => new()
        {
            Type = SubstrateType.Soil,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 25,
        };

        private static TerrainGrid Flat(byte topSubstrate)
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ApplySegmentTests.SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(topSubstrate, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Gravel, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }

        // The double of the works: in one step, in phase 2, the work of every segment is done.
        private sealed class Works(Game game, long step) : IStepProcess
        {
            public ProcessDescriptor Descriptor { get; } =
                new("works.double", StepPhase.PerStep, Cadence.EveryStep, [], []);

            public void Run(in StepContext context)
            {
                if (context.Step != step)
                {
                    return;
                }

                var segments = new List<SegmentId>();
                game.Orders.AppendInServiceOrder(segments);
                var sink = game._queue.SinkForSystem(Double);
                foreach (var segment in segments)
                {
                    sink.Emit(new ApplySegmentCommand(segment, Silt, HasSoil: false));
                }
            }
        }

        // The spy of hydrology: what the water of phase 2 is told.
        private sealed class Water(Game game) : IStepProcess
        {
            public ProcessDescriptor Descriptor { get; } =
                new("water.spy", StepPhase.PerStep, Cadence.EveryStep, [], []);

            public void Run(in StepContext context)
            {
                var changes = game.Terrain.ChangeRecorder.Changes;
                foreach (var edit in WaterElevationEdits.From(game.Terrain, changes.ChangedCells))
                {
                    game.SeenByWater.Add((context.Step, edit));
                }
            }
        }
    }

    // Lets a test leave the validation mode out.
    private sealed class Switch(IStepProcess inner) : IStepProcess
    {
        public bool IsOn { get; set; } = true;

        public ProcessDescriptor Descriptor => inner.Descriptor;

        public void Run(in StepContext context)
        {
            if (IsOn)
            {
                inner.Run(in context);
            }
        }
    }

    // Records the first cell of each edit, which is the order in which the segments were applied.
    private sealed class Spy(ITerrainEditor inner) : ITerrainEditor
    {
        public List<CellIndex> FirstCells { get; } = [];

        public bool CanApply(in TerrainEdit edit, out ReasonCode reason) => inner.CanApply(edit, out reason);

        public ImmutableArray<MaterialVolume> Apply(in TerrainEdit edit)
        {
            // Only the earthworks: the stockpile of a cut also closes its cells.
            if (edit.Cells.Length > 0)
            {
                FirstCells.Add(edit.Cells.Span[0].Cell);
            }

            return inner.Apply(edit);
        }
    }
}
