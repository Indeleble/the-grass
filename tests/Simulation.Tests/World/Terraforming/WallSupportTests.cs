using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Finished walls, what holds them up and the banks around them (terraforming, rule 9 and F5).
public class WallSupportTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Stone = 0;
    private const long HourMs = 3_600_000;

    // The rise of a metre of run at the 25 degrees of the silt, rounded down.
    private const int RampMetre = 4_663;

    // The `wall_without_support` reason.
    private const int WallWithoutSupport = 8;

    // The wall of CA-48: it runs north to south and holds the ground to its east.
    private const int WallX = 30;
    private const int FirstZ = 20;
    private const int Length = 10;

    // The wall of CA-51 and of the cuts: it runs across the whole map.
    private const int RowZ = 10;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    [Fact]
    public void Apply_AWallSegment_LiftsItsCellToTheCrown()
    {
        var game = FinishedWall();

        Assert.All(Column(WallX), cell =>
        {
            Assert.Equal(Ground, game.Terrain.Surface(cell).Units);
            Assert.Equal(Ground + (2 * Metre), game.Terrain.Effective(cell).Units);
        });
    }

    [Theory]
    [InlineData(Metre, 2 * Metre)]
    [InlineData(3 * Metre, 3 * Metre)]
    public void Apply_AFillOnAWallCell_WorksOutItsRiseAgainAndNeverLowersIt(int fill, int effective)
    {
        var game = FinishedWall();
        var cell = Cell(WallX, FirstZ);

        game.ApplyOneCell(SegmentTask.Fill, cell, Ground + fill);

        Assert.Equal(Ground + fill, game.Terrain.Surface(cell).Units);
        Assert.Equal(Ground + effective, game.Terrain.Effective(cell).Units);
    }

    [Fact]
    public void ValidationMode_AWallWithCutsBesideIt_FinishesAndStaysAtItsCrown()
    {
        var game = new Game((_, _) => Ground);
        var line = Column(WallX);

        var id = game.ConfirmedOrder(Level(line, Ground - Metre), EastWall(line));
        game.RunValidationMode();

        Assert.True(game.Orders.TryGetState(id, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.All(line, cell =>
        {
            Assert.Equal(Ground - Metre, game.Terrain.Surface(cell).Units);
            Assert.Equal(Ground, game.Terrain.Effective(cell).Units);
        });
    }

    // CA-48 (a)
    [Fact]
    public void Evaluate_AFillAgainstTheLowFace_IsBuildable()
    {
        var game = FinishedWall();

        var evaluation = game.Evaluate(Level(Block(WallX - 2, WallX - 1), Ground + Metre));

        Assert.True(evaluation.IsBuildable);
    }

    // CA-48 (b): above the crown the fill climbs as a bank, and none goes down the face.
    [Fact]
    public void Evaluate_AFillOverTheCrown_BanksUpFromTheCrownOnTheHighSide()
    {
        var game = FinishedWall();
        var target = Ground + (5 * Metre / 2);

        var evaluation = game.Evaluate(Level(Block(WallX, WallX + 6), target));

        Assert.True(evaluation.IsBuildable);
        var levels = LevelsOf(evaluation);
        Assert.Equal(Ground + (2 * Metre), levels[Cell(WallX, FirstZ + 4)]);
        Assert.Equal(Ground + (2 * Metre) + RampMetre, levels[Cell(WallX + 1, FirstZ + 4)]);
        Assert.Equal(target, levels[Cell(WallX + 2, FirstZ + 4)]);
        Assert.DoesNotContain(Cell(WallX - 1, FirstZ + 4), evaluation.Footprint);
    }

    // CA-48 (c), (d) and (f): under the base, in a wall cell or beside it on either side.
    [Theory]
    [InlineData(WallX, Ground - Metre)]
    [InlineData(WallX - 1, Ground - Metre)]
    [InlineData(WallX + 1, Ground - 1)]
    public void Evaluate_ACutThatTakesTheSupport_IsRejected(int x, int target)
    {
        var game = FinishedWall();

        var evaluation = game.Evaluate(Level([Cell(x, FirstZ + 4)], target));

        Assert.Equal(new ReasonCode(WallWithoutSupport), evaluation.Reason);
    }

    [Theory]
    [InlineData(WallX - 1, FirstZ - 1, Ground - Metre, false)]
    [InlineData(WallX + 1, FirstZ + Length, Ground + Metre, true)]
    [InlineData(WallX + 1, FirstZ + Length, Ground - Metre, false)]
    // A cut two cells away is buildable while its own bank does not undermine the cell beside the wall.
    [InlineData(WallX - 2, FirstZ + 4, Ground - (Metre / 4), true)]
    [InlineData(WallX - 2, FirstZ + 4, Ground - Metre, false)]
    public void Evaluate_ACutAtTheEndOfAWall_CountsTheDiagonalNeighbours(
        int x, int z, int target, bool isBuildable)
    {
        var game = FinishedWall();

        var evaluation = game.Evaluate(Level([Cell(x, z)], target));

        Assert.Equal(isBuildable, evaluation.IsBuildable);
    }

    // CA-48 (e), D94: the ground beside either face can go down to the base, not under it.
    [Theory]
    [InlineData(WallX + 1, Ground, true)]
    [InlineData(WallX + 1, Ground - 1, false)]
    [InlineData(WallX - 1, Ground, true)]
    public void Evaluate_ACutBesideAFace_IsBuildableDownToTheBase(int x, int target, bool isBuildable)
    {
        // 5 m of drop and a stone wall of 3 m: crown 103, the ground behind it at 105.
        var game = new Game(East(5 * Metre));
        game.ConfirmedOrder([], EastWall(Column(WallX)));
        game.RunValidationMode();

        var evaluation = game.Evaluate(Level([Cell(x, FirstZ + 4)], target));

        Assert.Equal(isBuildable ? ReasonCode.None : new ReasonCode(WallWithoutSupport), evaluation.Reason);
    }

    // D95: the other face holds a fill too, and only what goes over the crown banks up from it.
    [Fact]
    public void Evaluate_AFillOverTheCrownOnTheWestFace_BanksUpFromTheCrown()
    {
        var game = FinishedWall();
        var target = Ground + (7 * Metre / 2);

        var evaluation = game.Evaluate(Level(Block(WallX - 6, WallX), target));

        Assert.True(evaluation.IsBuildable);
        var levels = LevelsOf(evaluation);
        var crown = Ground + (2 * Metre);
        Assert.Equal(crown, levels[Cell(WallX, FirstZ + 4)]);
        Assert.Equal(crown + RampMetre, levels[Cell(WallX - 1, FirstZ + 4)]);
        Assert.Equal(target, levels[Cell(WallX - 4, FirstZ + 4)]);
    }

    // D95 and D97: natural ground over the crown on one side takes no bank away from the fill on the other.
    [Fact]
    public void Evaluate_AFillOnOneSideWithHigherGroundOnTheOther_StillBanks()
    {
        var game = new Game(East(5 * Metre));
        game.ConfirmedOrder([], EastWall(Column(WallX)));
        game.RunValidationMode();

        var evaluation = game.Evaluate(Level(Block(WallX - 4, WallX), Ground + (4 * Metre)));

        Assert.True(evaluation.IsBuildable);
        var crown = Ground + (3 * Metre);
        Assert.Equal(crown + RampMetre, LevelsOf(evaluation)[Cell(WallX - 1, FirstZ + 4)]);
    }

    // A fill that goes over the wall from both sides buries it: there is nothing left to bank.
    [Fact]
    public void Evaluate_AFillOverTheCrownOnBothSides_BuriesTheWall()
    {
        var game = FinishedWall();
        var target = Ground + (7 * Metre / 2);

        var evaluation = game.Evaluate(Level(Block(WallX - 6, WallX + 6), target));

        Assert.True(evaluation.IsBuildable);
        Assert.Equal(target, LevelsOf(evaluation)[Cell(WallX, FirstZ + 4)]);
    }

    // D64: the wall holds the step between its cell and the ground behind it.
    [Fact]
    public void Evaluate_ACutUnderAWallWithAFillBehind_IsBuildable()
    {
        var game = new Game((_, _) => Ground);
        ImmutableArray<TargetCell> area =
            [.. Level(Column(WallX), Ground - Metre), .. Level(Block(WallX + 1, WallX + 3), Ground + Metre)];

        var evaluation = game.Evaluate(area, EastWall(Column(WallX)));

        Assert.Equal(ReasonCode.None, evaluation.Reason);
    }

    // A wall only holds: ground left under its crown behind it is no step down from the crown.
    [Fact]
    public void Evaluate_AFillShortOfTheCrownBehindAWall_IsNotAStepDownFromTheCrown()
    {
        var game = FinishedWall();
        foreach (var cell in Column(WallX + 1))
        {
            game.ApplyOneCell(SegmentTask.Cut, cell, Ground);
        }

        ImmutableArray<TargetCell> area =
            [.. Level(Column(WallX), Ground), .. Level(Column(WallX + 1), Ground + Metre)];

        Assert.Equal(ReasonCode.None, game.Evaluate(area).Reason);
    }

    // D95: the wall holds both sides, so the step on either one goes against its face.
    [Fact]
    public void Evaluate_AStepOnEitherSideOfAWall_IsHeld()
    {
        var game = new Game((_, _) => Ground);
        ImmutableArray<TargetCell> area =
        [
            .. Level(Column(WallX - 1), Ground),
            .. Level(Column(WallX), Ground - Metre),
            .. Level(Column(WallX + 1), Ground + Metre),
        ];

        var evaluation = game.Evaluate(area, EastWall(Column(WallX)));

        Assert.Equal(ReasonCode.None, evaluation.Reason);
    }

    // CA-48, exception: the segments of its own order are built against its walls.
    [Theory]
    [InlineData(WallX, Ground - Metre)]
    [InlineData(WallX + 1, Ground + Metre)]
    public void Evaluate_AnOrderThatCutsBesideItsOwnWall_IsBuildable(int x, int target)
    {
        var game = new Game(East(2 * Metre));
        ImmutableArray<TargetCell> area = Level(Column(x), target);

        var evaluation = game.Evaluate(area, EastWall(Column(WallX)));

        Assert.True(evaluation.IsBuildable);
    }

    // CA-51
    [Fact]
    public void Evaluate_AFillHigherThanTheWallHolds_BanksTheRestInsideTheArea()
    {
        var game = new Game((_, _) => Ground);

        var evaluation = game.Evaluate(Level(Rows(RowZ + 1, 15), Ground + (4 * Metre)), SouthWall());

        Assert.True(evaluation.IsBuildable);
        var levels = LevelsOf(evaluation);
        var crown = Ground + (3 * Metre);
        Assert.All(evaluation.Walls.Single().Sections, section => Assert.Equal(crown, section.Crown.Units));
        Assert.All(Row(RowZ + 1), cell => Assert.Equal(crown + RampMetre, levels[cell]));
        Assert.All(Row(RowZ + 2), cell => Assert.Equal(Ground + (4 * Metre), levels[cell]));
        Assert.DoesNotContain(evaluation.Footprint, cell => Shape.CellAt(cell).Z < RowZ);
    }

    // CA-51: 17 m above the wall take 36.46 m of bank.
    [Theory]
    [InlineData(15, false)]
    [InlineData(18, false)]
    [InlineData(19, true)]
    public void Evaluate_ABankThatDoesNotFitInTheArea_IsRejected(int rows, bool isBuildable)
    {
        var game = new Game((_, _) => Ground);

        var evaluation = game.Evaluate(Level(Rows(RowZ + 1, rows), Ground + (20 * Metre)), SouthWall());

        Assert.Equal(isBuildable ? ReasonCode.None : WorkOrderRejections.BatterDoesNotLand, evaluation.Reason);
    }

    // Rule 9: in a cut, the bank starts at the crown.
    [Theory]
    [InlineData(2 * Metre, 0)]
    [InlineData(4 * Metre, Side)]
    public void Evaluate_ACutAlongAWall_BanksOnlyWhatStandsOverTheCrown(int depth, int bankCells)
    {
        var game = new Game((_, _) => Ground);
        var wall = new WallLine([.. Row(RowZ)], StepDirection.North, Stone);

        var evaluation = game.Evaluate(Level(Rows(RowZ, 6), Ground - depth), wall);

        Assert.True(evaluation.IsBuildable);
        var outside = evaluation.Footprint.Where(cell => Shape.CellAt(cell).Z < RowZ).ToArray();
        Assert.Equal(bankCells, outside.Length);
        var levels = LevelsOf(evaluation);
        Assert.All(outside, cell => Assert.Equal(Ground - Metre + RampMetre, levels[cell]));
    }

    // CA-100. The criteria count cells of 1 m² (pruebas.md); a real cell is 2 m long, so twice the face.
    [Fact]
    public void ValidationMode_AFreeWallOnFlatGround_IsBuiltAtTheHeightAskedFor()
    {
        var game = new Game((_, _) => Ground);

        var id = game.ConfirmedOrder([], FreeEastWall(2 * Metre));
        var needs = CommittedEarth.WallNeeds(game.Orders, TerraformingSamples.Parameters, id).ToArray();
        game.RunValidationMode();

        Assert.True(game.Orders.TryGetState(id, out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.Equal(Length, needs.Length);
        Assert.Equal(20_000_000, needs.Sum(need => need.Quantity));
        Assert.Equal(new Duration(160 * HourMs), game.Orders.WorkOf(id));
        Assert.All(Column(WallX), cell =>
        {
            Assert.Equal(Ground, game.Terrain.Surface(cell).Units);
            Assert.Equal(Ground + (2 * Metre), game.Terrain.Effective(cell).Units);
        });
    }

    // CA-102, D94: a free wall holds what is filled against it, and only digging under its base undermines it.
    [Theory]
    [InlineData(WallX + 1, Ground, true)]
    [InlineData(WallX + 1, Ground - (Metre / 100), false)]
    [InlineData(WallX - 1, Ground, true)]
    [InlineData(WallX - 1, Ground - (Metre / 100), false)]
    public void Evaluate_ACutBesideAFilledFreeWall_IsBuildableDownToTheBase(int x, int target, bool isBuildable)
    {
        var game = FinishedFreeWall();
        game.ConfirmedOrder(Level(Column(WallX + 1), Ground + (2 * Metre)));
        game.RunValidationMode();

        var evaluation = game.Evaluate(Level([Cell(x, FirstZ + 4)], target));

        Assert.Equal(isBuildable ? ReasonCode.None : new ReasonCode(WallWithoutSupport), evaluation.Reason);
    }

    // CA-103, D95
    [Fact]
    public void Evaluate_AFillOnBothSidesOfAFreeWall_TakesNoBankAgainstItsFaces()
    {
        var game = FinishedFreeWall();
        var crown = Ground + (2 * Metre);

        var evaluation = game.Evaluate(
            Level([.. Block(WallX - 4, WallX - 1), .. Block(WallX + 1, WallX + 4)], crown));

        Assert.True(evaluation.IsBuildable);
        var levels = LevelsOf(evaluation);
        Assert.Equal(crown, levels[Cell(WallX - 1, FirstZ + 4)]);
        Assert.Equal(crown, levels[Cell(WallX + 1, FirstZ + 4)]);
    }

    // CA-103: taking the wall down cuts only the higher side, from the level of the lower one.
    [Theory]
    [InlineData(Metre, true)]
    [InlineData(2 * Metre, false)]
    public void Demolish_AFreeWallFilledOnBothSides_CutsOnlyTheHigherOne(int lowerFill, bool hasBank)
    {
        var game = FinishedFreeWall();
        game.ConfirmedOrder(
        [
            .. Level(Column(WallX - 1), Ground + lowerFill),
            .. Level(Column(WallX + 1), Ground + (2 * Metre)),
        ]);
        game.RunValidationMode();

        var evaluation = game.Demolish();

        Assert.True(evaluation.IsBuildable);
        var cuts = evaluation.Segments
            .Where(segment => segment.Task == SegmentTask.Cut)
            .SelectMany(segment => segment.Cells)
            .ToArray();
        Assert.Equal(hasBank, cuts.Length > 0);
        Assert.All(cuts, cut =>
        {
            Assert.True(Shape.CellAt(cut.Cell).X > WallX);
            Assert.InRange(cut.Target.Units, Ground + lowerFill, Ground + (2 * Metre) - 1);
        });
    }

    // CA-105: one wall only in a cell, finished ones included.
    [Theory]
    [InlineData(FirstZ, false)]
    [InlineData(FirstZ + Length - 1, false)]
    [InlineData(FirstZ + Length, true)]
    public void Evaluate_AWallOnACellWithAFinishedWall_IsRejected(int fromZ, bool isBuildable)
    {
        var game = FinishedFreeWall();
        CellIndex[] line = [Cell(WallX, fromZ), Cell(WallX, fromZ + 1)];

        var evaluation = game.Evaluate([], new WallLine([.. line], StepDirection.East, Stone, Metre));

        Assert.Equal(isBuildable ? ReasonCode.None : WorkOrderRejections.CellAlreadyWalled, evaluation.Reason);
    }

    private static WallLine FreeEastWall(int height) =>
        new([.. Column(WallX)], StepDirection.East, Stone, height);

    // A stone wall of 2 m on flat ground, built: base 100, crown 102, nothing to hold.
    private static Game FinishedFreeWall()
    {
        var game = new Game((_, _) => Ground);
        game.ConfirmedOrder([], FreeEastWall(2 * Metre));
        game.RunValidationMode();
        return game;
    }

    private static Func<int, int, int> East(int height) => (x, _) => x > WallX ? Ground + height : Ground;

    // A stone wall of 2 m, built: base 100, crown 102, the higher ground to the east.
    private static Game FinishedWall()
    {
        var game = new Game(East(2 * Metre));
        game.ConfirmedOrder([], EastWall(Column(WallX)));
        game.RunValidationMode();
        return game;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Column(int x) =>
        [.. Enumerable.Range(FirstZ, Length).Select(z => Cell(x, z))];

    private static CellIndex[] Block(int fromX, int toX) =>
        [.. Enumerable.Range(fromX, toX - fromX + 1).SelectMany(Column)];

    private static CellIndex[] Row(int z) => [.. Enumerable.Range(0, Side).Select(x => Cell(x, z))];

    private static CellIndex[] Rows(int fromZ, int count) =>
        [.. Enumerable.Range(fromZ, count).SelectMany(Row)];

    private static ImmutableArray<TargetCell> Level(CellIndex[] cells, int units) =>
        [.. cells.Select(cell => new TargetCell(cell, new Elevation(units)))];

    private static WallLine EastWall(CellIndex[] cells) => new([.. cells], StepDirection.East, Stone);

    private static WallLine SouthWall() => new([.. Row(RowZ)], StepDirection.South, Stone);

    // The levels of the cuts and fills of an order, by cell.
    private static Dictionary<CellIndex, int> LevelsOf(WorkOrderEvaluation evaluation) => evaluation.Segments
        .Where(segment => segment.Task != SegmentTask.Wall)
        .SelectMany(segment => segment.Cells)
        .ToDictionary(cell => cell.Cell, cell => cell.Target.Units);

    private sealed class Game
    {
        private readonly WorkOrderValidation _validation;
        private readonly CommandQueue _queue;
        private readonly ValidationModeExecutor _executor;
        private long _step;

        public Game(Func<int, int, int> level)
        {
            Terrain = TerrainOf(level);
            var surplus = SurplusDoubles.Surplus(
                Terrain,
                Orders,
                SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)),
                ["silt"],
                Substrates,
                Side);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["terraforming"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
            _queue.RegisterHandler(SurplusDoubles.ApplyHandler(
                Terrain, new TerrainEditor(Terrain), Orders, ["silt"], Substrates, Side));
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

        public WorkOrderEvaluation Evaluate(ImmutableArray<TargetCell> area, params WallLine[] walls) =>
            _validation.Evaluate(area.AsSpan(), [.. walls]);

        public WorkOrderId ConfirmedOrder(ImmutableArray<TargetCell> area, params WallLine[] walls)
        {
            var outcome = Send(_queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand(area, [.. walls])));
            return new WorkOrderId(outcome.ResultValue);
        }

        // Of the only wall of the first order.
        public WorkOrderEvaluation Demolish() =>
            new WallDemolition(_validation).Evaluate(Orders.Walls.Of(new WorkOrderId(1))[0]);

        public void RunValidationMode()
        {
            _executor.Run(default);
            _queue.ApplyPending(++_step);
        }

        // One segment over one cell, without going through the check of a confirmed order.
        public void ApplyOneCell(SegmentTask task, CellIndex cell, int target)
        {
            var order = Orders.Create(
                [new SegmentDefinition(task, new Duration(1), Level([cell], target))]);
            var segment = Orders.Segments.Of(order)[0];
            Send(_queue.SinkForSystem("terraforming").Emit(new ApplySegmentCommand(segment, 0, false)));
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied);
            return outcome;
        }

        private static TerrainGrid TerrainOf(Func<int, int, int> level)
        {
            var surface = Enumerable.Range(0, Side * Side).Select(at => level(at % Side, at / Side)).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(top => top - (10 * Metre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
