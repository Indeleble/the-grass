using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The owner rejects a confirmation whose result is not the one the player saw (ADR-0003 D7, ADR-0016 D7).
public class ConfirmWorkOrderFingerprintTests
{
    private const int Side = 64;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Metre = Elevation.UnitsPerMetre;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const byte Rock = 2;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    [Fact]
    public void Confirm_TheGroundOfTheTrenchChangedSinceItWasSeen_IsRejectedAsResultChanged()
    {
        var game = new Game();
        var seen = game.Evaluate(Trench());
        var command = game.Seen(Trench());

        game.Dig(Cell(21, 20), Metre / 5);

        var now = game.Evaluate(Trench());
        Assert.True(now.IsBuildable);
        Assert.NotEqual(seen.Work, now.Work);
        AssertRejected(RejectionReasons.ResultChanged, game.Confirm(command));
        Assert.Equal(0, game.Orders.Count);
    }

    [Theory]
    [InlineData(Gravel)]
    [InlineData(Rock)]
    public void Confirm_OnlyTheMaterialOfAColumnChanged_IsRejectedAsResultChanged(byte substrate)
    {
        var game = new Game();
        var seen = game.Evaluate(Trench());
        var command = game.Seen(Trench());

        game.Replace(Cell(21, 20), Metre / 2, substrate);

        var now = game.Evaluate(Trench());
        Assert.Equal(seen.Footprint, now.Footprint);
        Assert.Equal(seen.Work, now.Work);
        AssertRejected(RejectionReasons.ResultChanged, game.Confirm(command));
    }

    [Fact]
    public void Confirm_NothingChanged_IsAccepted()
    {
        var game = new Game();

        Assert.True(game.Confirm(game.Seen(Trench())).Applied);
    }

    [Fact]
    public void Confirm_TheGroundChangedOutsideTheFootprint_IsAccepted()
    {
        var game = new Game();
        var command = game.Seen(Trench());

        game.Dig(Cell(40, 40), Metre);

        Assert.True(game.Confirm(command).Applied);
    }

    [Fact]
    public void Confirm_WithoutAFingerprint_OnlyTheStateIsChecked()
    {
        var game = new Game();

        game.Dig(Cell(21, 20), Metre / 5);

        Assert.True(game.Confirm(new ConfirmWorkOrderCommand(Trench())).Applied);
    }

    [Fact]
    public void Confirm_AStaleFingerprintOfAnOrderThatCannotBeBuiltAnyMore_IsResultChanged()
    {
        var game = new Game();
        var command = game.Seen(Trench());
        Assert.True(game.Confirm(new ConfirmWorkOrderCommand(Trench())).Applied);

        AssertRejected(RejectionReasons.ResultChanged, game.Confirm(command));
    }

    // Rule 4: the stocks do not count, and the room in the stockpiles is one of them.
    [Fact]
    public void Confirm_OnlyTheForecastOfAutomaticStockpilesChanged_IsAccepted()
    {
        var game = new Game();
        var seen = game.Evaluate(Trench());
        var command = game.Seen(Trench());

        game.Forecast.PerCut = 1;

        Assert.NotEqual(seen.Work, game.Evaluate(Trench()).Work);
        Assert.True(game.Confirm(command).Applied);
    }

    [Fact]
    public void Confirm_ABatchWhoseSecondPartChanged_IsRejectedWhole()
    {
        var game = new Game();
        var command = game.Seen(Trench(), new WorkOrderPart(Trench(z: 40)));

        game.Dig(Cell(21, 40), Metre / 5);

        AssertRejected(RejectionReasons.ResultChanged, game.Confirm(command));
        Assert.Equal(0, game.Orders.Count);
    }

    [Fact]
    public void Confirm_ABatchAsItWasSeen_IsAccepted()
    {
        var game = new Game();

        var command = game.Seen(Trench(), new WorkOrderPart(Trench(z: 40)));

        Assert.True(game.Confirm(command).Applied);
        Assert.Equal(2, game.Orders.Count);
    }

    [Fact]
    public void Of_ABatterCellMoreOrLessWithTheSameWork_IsAnotherValue()
    {
        var game = new Game();
        var seen = HandMade();

        var wider = seen with { Footprint = [.. seen.Footprint, Cell(22, 20)] };

        Assert.NotEqual(game.Of(seen), game.Of(wider));
    }

    [Fact]
    public void Of_AnotherReason_IsAnotherValue()
    {
        var game = new Game();
        var seen = HandMade();

        var other = seen with { Reason = WorkOrderRejections.SlopeTooSteep };

        Assert.NotEqual(game.Of(seen), game.Of(other));
    }

    [Theory]
    [InlineData(1, Ground + Metre)]
    [InlineData(0, Ground + (2 * Metre))]
    public void Of_AWallOfAnotherMaterialOrCrown_IsAnotherValue(byte material, int crown)
    {
        var game = new Game();
        var seen = HandMade() with { Walls = [HandMadeWall(0, Ground + Metre)] };

        var other = seen with { Walls = [HandMadeWall(material, crown)] };

        Assert.NotEqual(game.Of(seen), game.Of(other));
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheFingerprint()
    {
        var command = new ConfirmWorkOrderCommand(Trench(), default, default, new PlanFingerprint(ulong.MaxValue - 1));

        var read = RoundTrip(command);

        Assert.Equal(command.Fingerprint, read.Fingerprint);
        Assert.Equal(command.Area, read.Area);
    }

    [Fact]
    public void Codec_WritesAndReadsBackACommandWithoutAFingerprint()
    {
        Assert.False(RoundTrip(new ConfirmWorkOrderCommand(Trench())).Fingerprint.IsValid);
    }

    [Fact]
    public void Codec_ReadsVersionFiveAsAnOrderWithoutAFingerprint()
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.confirm");
        writer.Write(5);
        writer.WriteCount(1);
        writer.Write(7);
        writer.Write(Ground);
        writer.WriteCount(0);
        writer.WriteCount(0);

        var read = (ConfirmWorkOrderCommand)Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.False(read.Fingerprint.IsValid);
        Assert.Equal([new TargetCell(new CellIndex(7), new Elevation(Ground))], read.Area);
    }

    private static ConfirmWorkOrderCommand RoundTrip(ConfirmWorkOrderCommand command)
    {
        var codecs = Codecs();
        var writer = new CanonicalWriter();
        codecs.Write(in command, writer);
        return (ConfirmWorkOrderCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ConfirmWorkOrder.Register(types);
        var codecs = new CommandCodecs(types);
        ConfirmWorkOrderCodec.AddTo(codecs);
        return codecs;
    }

    private static WorkOrderEvaluation HandMade() => new(
        ReasonCode.None,
        [Cell(20, 20), Cell(21, 20)],
        [
            new SegmentDefinition(
                SegmentTask.Cut,
                new Duration(1_000),
                [new TargetCell(Cell(20, 20), new Elevation(Ground - Metre))]),
        ],
        []);

    private static PlannedWall HandMadeWall(byte material, int crown) => new(
        StepDirection.North,
        material,
        [Cell(20, 20)],
        [new PlannedSection(Cell(20, 20), new Elevation(Ground), new Elevation(crown)) { LengthMm = 2_000 }]);

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // Three cells dug a metre in a line.
    private static ImmutableArray<TargetCell> Trench(int z = 20) =>
        [.. Enumerable.Range(20, 3).Select(x => new TargetCell(Cell(x, z), new Elevation(Ground - Metre)))];

    private static void AssertRejected(ReasonCode reason, CommandOutcome outcome)
    {
        Assert.False(outcome.Applied);
        Assert.Equal(reason, outcome.Reason);
    }

    private sealed class SettableForecast : ISurplusForecast
    {
        public int PerCut { get; set; }

        public IReadOnlyList<int> AutomaticsFor(IReadOnlyList<long> cuts, IReadOnlyList<CellIndex> footprint) =>
            [.. cuts.Select(_ => PerCut)];
    }

    // A flat valley of silt, the queue and the handler.
    private sealed class Game
    {
        private readonly TerrainGrid _terrain = Flat();
        private readonly WorkOrderValidation _validation;
        private readonly CommandQueue _queue;

        public Game()
        {
            _validation = new WorkOrderValidation(
                _terrain, Substrates, TerraformingSamples.Parameters, Orders, Forecast);
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["validation"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
        }

        private static IReadOnlyList<Substrate> Substrates { get; } =
            [Of(SubstrateType.Soil), Of(SubstrateType.Soil), Of(SubstrateType.Rock)];

        public WorkOrders Orders { get; } = new();

        public SettableForecast Forecast { get; } = new();

        public WorkOrderEvaluation Evaluate(ImmutableArray<TargetCell> area) => _validation.Evaluate(area.AsSpan());

        public PlanFingerprint Of(WorkOrderEvaluation evaluation) =>
            WorkOrderFingerprint.Of([evaluation], _terrain, Substrates);

        // The command the preview of these parts would send.
        public ConfirmWorkOrderCommand Seen(ImmutableArray<TargetCell> area, params WorkOrderPart[] batch)
        {
            var evaluations = WorkOrderBatch.EvaluateAll(_validation, [new WorkOrderPart(area), .. batch]);
            var fingerprint = WorkOrderFingerprint.Of(evaluations, _terrain, Substrates);
            return new ConfirmWorkOrderCommand(area, default, [.. batch], fingerprint);
        }

        public CommandOutcome Confirm(ConfirmWorkOrderCommand command)
        {
            var ticket = _queue.PlayerInbox.Submit(command);
            _queue.ApplyPending(1);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public void Dig(CellIndex cell, int units) =>
            Edit(TerrainEdit.Excavation(new[] { new CellThickness(cell, units) }));

        // The same level, with another material on top of the column.
        public void Replace(CellIndex cell, int units, byte substrate)
        {
            Dig(cell, units);
            Edit(TerrainEdit.Fill(new[] { new CellThickness(cell, units) }, substrate, hasSoil: false));
        }

        private void Edit(TerrainEdit edit)
        {
            var editor = new TerrainEditor(_terrain);
            Assert.True(editor.CanApply(edit, out _));
            editor.Apply(edit);
        }

        private static Substrate Of(SubstrateType type) => new()
        {
            Type = type,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = 25,
        };

        private static TerrainGrid Flat()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt", "gravel", "rock"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - (2 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
