using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 087: the trench, dug along a stroke with a width and a level bottom.
public sealed partial class TerraformingPlanEvaluatorTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const int CellMm = GridResolve.CellSizeMm;
    private const int CellAreaM2 = CellMm / 1000 * (CellMm / 1000);
    private const int Row = 20;
    private const byte Silt = 0;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);

    // CA-59c: a trench 1 m deep and 2 m wide across a hollow 2 m lower.
    [Fact]
    public void Evaluate_ATrenchAcrossAHollow_LeavesTheHollowOutAndWarnsOfIt()
    {
        static bool InTheHollow(int x) => x is >= 18 and <= 21;
        var world = new World((x, _) => InTheHollow(x) ? Ground - (2 * Metre) : Ground);
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);

        var command = world.CommandOf(plan);

        var band = StrokeBand.Cells(new[] { Centre(10, Row), Centre(30, Row) }, 2_000, Shape);
        var hollow = band.Count(cell => InTheHollow(X(cell)));
        Assert.True(hollow > 0);
        Assert.DoesNotContain(command.Area, target => InTheHollow(X(target.Cell)));
        Assert.All(command.Area, target => Assert.Contains(target.Cell, band));
        var part = Assert.Single(world.Evaluate(plan).Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        var warning = Assert.Single(part.Reasons);
        Assert.Equal(TerraformingPlanEvaluator.SegmentNotExcavated, warning.Code);
        Assert.Equal([hollow * CellAreaM2], warning.Parameters);
        Assert.Contains(world.FootprintOf(command), cell => !band.Contains(cell));
    }

    // A level bottom: drawn down a slope from 120 to 116 m in 40 m, the trench stops where the ground falls below it.
    [Fact]
    public void Evaluate_ATrenchDownASlope_HasOneLevelBottomAndStopsWhereTheGroundFallsBelowIt()
    {
        var world = new World((x, _) => (122 * Metre) - (x * (Metre / 5)));
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);

        var (evaluation, command) = (world.Evaluate(plan), world.CommandOf(plan));

        Assert.NotEmpty(command.Area);
        Assert.All(command.Area, target => Assert.Equal(119 * Metre, target.Target.Units));
        Assert.All(command.Area, target => Assert.True(world.Terrain.Surface(target.Cell).Units > 119 * Metre));
        Assert.Equal(TerraformingPlanEvaluator.SegmentNotExcavated, Assert.Single(Assert.Single(evaluation.Parts).Reasons).Code);
    }

    // CA-57 (excavating): cells at 99, 100 and 101 m with a bottom at 100 m; only the one at 101 changes.
    [Fact]
    public void CommandOf_ABandAt99And100And101WithABottomAt100_ChangesOnlyTheOneAt101()
    {
        var world = new World((x, _) => x switch
        {
            10 => 101 * Metre,
            11 => 100 * Metre,
            12 => 99 * Metre,
            _ => Ground,
        });
        var plan = Trench(Centre(10, Row), Centre(12, Row), depth: Metre);

        var command = world.CommandOf(plan);

        Assert.NotEmpty(command.Area);
        Assert.All(command.Area, target => Assert.Equal(10, X(target.Cell)));
        Assert.All(command.Area, target => Assert.Equal(100 * Metre, target.Target.Units));
    }

    public static TheoryData<string> PlansThatChangeNothing => [.. NothingPlans.Keys];

    private static readonly Dictionary<string, TerraformingPlan> NothingPlans = new()
    {
        ["no strokes"] = new(TerraformingAction.Excavate, TerraformingForm.Line, []),
        ["one point"] = Trench(new TerraformingStroke([Centre(10, Row)], 2_000, Metre)),
        ["two equal points"] = Trench(Centre(10, Row), Centre(10, Row), depth: Metre),
        ["no width"] = Trench(Line(10, 20, Row, widthMm: 0, Metre)),
        ["negative width"] = Trench(Line(10, 20, Row, widthMm: -2_000, Metre)),
    };

    // CA-18 (for the trench), invariant I1: never an exception.
    [Theory]
    [MemberData(nameof(PlansThatChangeNothing))]
    public void Evaluate_APlanThatDigsNothing_GivesOneNotBuildablePartThatSaysSo(string plan)
    {
        var world = new World((_, _) => Ground);

        var evaluation = world.Evaluate(NothingPlans[plan]);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(part.Reasons).Code);
    }

    [Fact]
    public void Evaluate_AFirstPointOffTheMap_IsNotBuildableWithNotOnMap()
    {
        var world = new World((_, _) => Ground);
        var plan = Trench(new Mm2(-CellMm, Centre(10, Row).Z), Centre(10, Row), depth: Metre);

        var part = Assert.Single(world.Evaluate(plan).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal("not_on_map", Assert.Single(part.Reasons).Code);
    }

    // ADR-0016 D8: the command confirms what was evaluated.
    [Fact]
    public void CommandOf_Confirmed_GivesAnOrderWithTheFootprintAndWorkOfTheEvaluation()
    {
        var world = new World((x, _) => Ground + (x * (Metre / 10)));
        var plan = Trench(Centre(10, Row), Centre(20, Row + 3), depth: Metre);
        var evaluation = world.Evaluate(plan);
        var command = world.CommandOf(plan);
        var footprint = world.FootprintOf(command);

        var order = world.Confirm(command);

        Assert.Equal(PlanPartClass.Buildable, Assert.Single(evaluation.Parts).Class);
        Assert.Equal(footprint, world.FootprintOfOrder(order));
        Assert.Equal(CostOf(evaluation, TerraformingPlanEvaluator.WorkCost), world.Orders.WorkOf(order).Milliseconds);
    }

    // CA-76
    [Fact]
    public void Evaluate_ATrenchOverAnotherOrder_IsNotBuildableWithOverlapsWorkOrder()
    {
        var world = new World((_, _) => Ground);
        world.Confirm(new ConfirmWorkOrderCommand([new TargetCell(Cell(20, Row), new Elevation(Ground - Metre))]));
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);

        var part = Assert.Single(world.Evaluate(plan).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal("overlaps_work_order", Assert.Single(part.Reasons).Code);
    }

    // CA-76
    [Fact]
    public void Evaluate_ATrenchUnderABuilding_IsNotBuildableWithBuildingInFootprint()
    {
        var world = new World((_, _) => Ground, building: Cell(20, Row));
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);

        var part = Assert.Single(world.Evaluate(plan).Parts);

        Assert.Equal(PlanPartClass.NotBuildable, part.Class);
        Assert.Equal("building_in_footprint", Assert.Single(part.Reasons).Code);
    }

    // CA-76: the ids of the glossary.
    [Theory]
    [InlineData(1, "not_on_map")]
    [InlineData(2, "building_in_footprint")]
    [InlineData(3, "hydraulic_work")]
    [InlineData(4, "overlaps_work_order")]
    [InlineData(5, "batter_does_not_land")]
    [InlineData(6, "slope_too_steep")]
    [InlineData(7, "unknown_wall_material")]
    [InlineData(8, "wall_without_support")]
    [InlineData(9, "wall_too_high")]
    [InlineData(10, "cell_already_walled")]
    [InlineData(11, "wall_too_low")]
    [InlineData(12, "malformed_order")]
    public void IdOf_EachReasonOfAWorkOrder_IsItsIdInTheGlossary(int code, string id) =>
        Assert.Equal(id, WorkOrderRejections.IdOf(new ReasonCode(code)));

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void IdOf_ACodeThatIsNoReasonOfAWorkOrder_IsNull(int code) =>
        Assert.Null(WorkOrderRejections.IdOf(new ReasonCode(code)));

    // CA-77b: a trench across a dry wadi is buildable, with nothing said of the water.
    [Fact]
    public void Evaluate_ATrenchAcrossADryWadi_IsBuildableWithoutAnyNote()
    {
        static bool InTheWadi(int x) => x is >= 18 and <= 20;
        var world = new World((x, _) => InTheWadi(x) ? Ground - (Metre / 2) : Ground, water: new Depths(_ => 0));
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);

        var evaluation = world.Evaluate(plan);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.Empty(evaluation.Notes);
    }

    // CA-71c: a trench whose batter reaches the bank of the river is buildable, and the water is not read.
    [Fact]
    public void Evaluate_ATrenchWhoseBatterReachesTheRiver_IsBuildableWithoutAnyNote()
    {
        // Right by the trench and level with its bank, so that its batter climbs into the river cells.
        var river = Row + 1;
        var world = new World((_, _) => Ground, water: new Depths(cell => cell.Value / Side >= river ? 500 : 0));
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);
        var command = world.CommandOf(plan);
        Assert.Contains(world.FootprintOf(command), cell => cell.Value / Side >= river);

        var evaluation = world.Evaluate(plan);

        var part = Assert.Single(evaluation.Parts);
        Assert.Equal(PlanPartClass.Buildable, part.Class);
        Assert.Empty(part.Reasons);
        Assert.Empty(evaluation.Notes);
    }

    // The cost: the work of the order and the earth it cuts by substrate, the same in two evaluations.
    [Fact]
    public void Evaluate_ATrench_CostsTheWorkOfItsOrderAndTheEarthItCuts()
    {
        var world = new World((_, _) => Ground);
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);
        var order = world.Terraforming.Evaluate(world.CommandOf(plan).Area.AsSpan());
        var cut = SegmentVolumes.Of(world.Terrain, World.Substrates, [.. order.Segments.SelectMany(segment => segment.Cells)]);

        var (first, second) = (world.Evaluate(plan), world.Evaluate(plan));

        Assert.Equal(order.Work.Milliseconds, CostOf(first, TerraformingPlanEvaluator.WorkCost));
        Assert.True(cut.Soil.Sum(material => material.Volume.CubicCentimetres) > 0);
        Assert.Equal(
            cut.Soil.Sum(material => material.Volume.CubicCentimetres),
            CostOf(first, TerraformingPlanEvaluator.CutCostPrefix + "silt"));
        Assert.Equal(first.Fingerprint(), second.Fingerprint());
    }

    // Each stroke is a part and takes its bottom from its own first point; where two cross, the lower one holds.
    [Fact]
    public void CommandOf_TwoStrokesThatCross_KeepsTheLowerBottomAtTheCrossing()
    {
        var world = new World((x, _) => (122 * Metre) - (x * (Metre / 5)));
        var plan = Trench(
            Line(10, 14, Row, 2_000, Metre),
            new TerraformingStroke([Centre(12, Row - 5), Centre(12, Row + 5)], 2_000, Metre));

        var (evaluation, command) = (world.Evaluate(plan), world.CommandOf(plan));

        Assert.Equal(2, evaluation.Parts.Count);
        var crossing = Assert.Single(command.Area, target => target.Cell == Cell(12, Row));
        Assert.Equal(world.Terrain.Surface(Cell(12, Row - 5)).Units - Metre, crossing.Target.Units);
        Assert.Equal(command.Area.Length, command.Area.Select(target => target.Cell).Distinct().Count());
    }

    // CA-H099-2
    [Fact]
    public void CommandOf_TwoStrokesOfDifferentSize_DigsTheBandOfEachToItsOwnBottom()
    {
        var world = new World((_, z) => Ground + (z * (Metre / 10)));
        var (narrow, wide) = (Line(10, 20, Row, 2_000, Metre), Line(10, 20, Row + 15, 4_000, 2 * Metre));

        var area = world.CommandOf(Trench(narrow, wide)).Area;

        var expected = TargetsOf(narrow, world).Concat(TargetsOf(wide, world)).OrderBy(target => target.Cell.Value);
        Assert.Equal(expected, area);
    }

    // CA-H099-3
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CommandOf_StrokesOfDifferentDepthThatCross_KeepTheLowestBottomOnce(bool deepFirst)
    {
        var world = new World((_, _) => Ground);
        var shallow = Line(10, 20, Row, 2_000, Metre);
        var deep = new TerraformingStroke([Centre(15, Row - 5), Centre(15, Row + 5)], 4_000, 2 * Metre);

        var area = world.CommandOf(deepFirst ? Trench(deep, shallow) : Trench(shallow, deep)).Area;

        var deepCells = TargetsOf(deep, world);
        var onlyShallow = TargetsOf(shallow, world).Where(target => deepCells.All(cell => cell.Cell != target.Cell)).ToList();
        Assert.InRange(onlyShallow.Count, 1, TargetsOf(shallow, world).Count - 1);
        Assert.Equal(deepCells.Concat(onlyShallow).OrderBy(target => target.Cell.Value), area);
    }

    // CA-H099-3: the hollow is under the bottom of the shallow stroke and over that of the deep one.
    [Fact]
    public void Evaluate_TwoStrokesAcrossAHollow_WarnsOnlyOfTheOneThatDoesNotReachIt()
    {
        static bool InTheHollow(int x) => x is >= 18 and <= 21;
        var world = new World((x, _) => InTheHollow(x) ? Ground - (3 * Metre / 2) : Ground);
        var (deep, shallow) = (Line(10, 30, Row, 2_000, 2 * Metre), Line(10, 30, Row + 20, 4_000, Metre));

        var parts = world.Evaluate(Trench(deep, shallow)).Parts;

        Assert.Equal([PlanPartClass.Buildable, PlanPartClass.Buildable], parts.Select(part => part.Class));
        Assert.Empty(parts[0].Reasons);
        var undug = StrokeBand.Cells(shallow.Points.AsMemory(), shallow.WidthMm, Shape).Count(cell => InTheHollow(X(cell)));
        var warning = Assert.Single(parts[1].Reasons);
        Assert.Equal(TerraformingPlanEvaluator.SegmentNotExcavated, warning.Code);
        Assert.Equal([undug * CellAreaM2], warning.Parameters);
    }

    // CA-H099-3
    [Theory]
    [InlineData(0, Metre)]
    [InlineData(2_000, 0)]
    public void Evaluate_AStrokeWithoutWidthOrDepth_ChangesNothingAndLeavesTheOtherAsItWas(int widthMm, int depth)
    {
        var world = new World((_, _) => Ground);
        var (nothing, digs) = (Line(10, 20, Row, widthMm, depth), Line(10, 20, Row + 15, 2_000, Metre));

        var parts = world.Evaluate(Trench(nothing, digs)).Parts;

        Assert.Equal([PlanPartClass.NotBuildable, PlanPartClass.Buildable], parts.Select(part => part.Class));
        Assert.Equal(TerraformingPlanEvaluator.PlanChangesNothing, Assert.Single(parts[0].Reasons).Code);
        Assert.Empty(parts[1].Reasons);
        Assert.Equal(world.CommandOf(Trench(digs)).Area.AsEnumerable(), world.CommandOf(Trench(nothing, digs)).Area);
    }

    // Story herramientas-de-trazado 093b: the command carries what was seen of its order.
    [Fact]
    public void CommandOf_WithTheFingerprintOfItsEvaluation_IsAcceptedOnlyWhileTheGroundStaysAsSeen()
    {
        var plan = Trench(Centre(10, Row), Centre(30, Row), depth: Metre);
        var seenWorld = new World((_, _) => Ground);
        var command = seenWorld.CommandOf(plan);

        var changedWorld = new World((_, _) => Ground + (Metre / 2));

        Assert.True(command.Fingerprint.IsValid);
        Assert.Equal(ReasonCode.None, seenWorld.Validate(command));
        Assert.Equal(RejectionReasons.ResultChanged, changedWorld.Validate(command));
    }

    [Fact]
    public void CommandOf_DoesNotPriceTheOrderAgain_AndCarriesTheFingerprintGiven()
    {
        var world = new World((_, _) => Ground);
        var seen = new PlanEvaluation().Fingerprint();

        var command = world.CommandWithoutPricing(Trench(Centre(10, Row), Centre(30, Row), depth: Metre), seen);

        Assert.NotEmpty(command.Area);
        Assert.Equal(seen, command.Fingerprint);
    }

    [Theory]
    [MemberData(nameof(PlansThatChangeNothing))]
    public void Evaluate_APlanThatDigsNothing_LeavesNoFingerprint_AndItsCommandHasNoShape(string plan)
    {
        var world = new World((_, _) => Ground);

        var evaluation = world.Evaluate(NothingPlans[plan]);
        var command = world.CommandOf(NothingPlans[plan]);

        Assert.False(evaluation.OrderFingerprint.IsValid);
        Assert.NotNull(ConfirmWorkOrderCommand.CheckShape(command));
    }

    [Fact]
    public void Fingerprint_OfAnEvaluation_DoesNotCountTheFingerprintOfItsOrder()
    {
        var world = new World((_, _) => Ground);
        var evaluation = world.Evaluate(Trench(Centre(10, Row), Centre(30, Row), depth: Metre));
        var without = evaluation.Fingerprint();

        evaluation.OrderFingerprint = without;

        Assert.Equal(without, evaluation.Fingerprint());
    }

    private static TerraformingPlan Trench(Mm2 from, Mm2 to, int depth) =>
        Trench(new TerraformingStroke([from, to], 2_000, depth));

    private static TerraformingPlan Trench(params TerraformingStroke[] strokes) =>
        new(TerraformingAction.Excavate, TerraformingForm.Line, [.. strokes]);

    private static TerraformingStroke Line(int fromX, int toX, int z, int widthMm, int depth) =>
        new([Centre(fromX, z), Centre(toX, z)], widthMm, depth);

    // The whole band of a stroke at the ground of its first point less its depth.
    private static List<TargetCell> TargetsOf(TerraformingStroke stroke, World world)
    {
        var start = stroke.Points[0];
        var first = Cell(start.X / CellMm, start.Z / CellMm);
        var bottom = new Elevation(world.Terrain.Surface(first).Units - stroke.Level);
        var band = StrokeBand.Cells(stroke.Points.AsMemory(), stroke.WidthMm, Shape);
        return [.. band.Select(cell => new TargetCell(cell, bottom))];
    }

    private static long CostOf(PlanEvaluation evaluation, string item) =>
        evaluation.Costs.Single(cost => cost.ItemId == item).Amount;

    private static Mm2 Centre(int x, int z) => new((x * CellMm) + (CellMm / 2), (z * CellMm) + (CellMm / 2));

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static int X(CellIndex cell) => cell.Value % Side;

    private sealed class Depths(Func<CellIndex, int> depthMm) : IRoadWaterReader
    {
        public int DepthMm(CellIndex cell) => depthMm(cell);
    }

    private sealed class Readers(ITerrainReader terrain, ITerraformingReader terraforming, IRoadWaterReader? water)
        : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException("A trench reads no roads.");

        public ITerrainReader Terrain => terrain;

        public ITerraformingReader Terraforming => terraforming;

        public IRoadWaterReader? Water => water;
    }

    private sealed class GroundOnly(ITerrainReader terrain) : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException("A trench reads no roads.");

        public ITerrainReader Terrain => terrain;
    }

    private sealed class StateTerraforming(WorkOrderValidation validation) : ITerraformingReader
    {
        public WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default) =>
            validation.Evaluate(area, walls);
    }

    // Ground of silt shaped by a function of the cell, the orders and the validation of the state.
    private sealed class World
    {
        private readonly WorkOrderValidation _validation;
        private readonly ConfirmWorkOrderHandler _handler;
        private readonly TerraformingPlanEvaluator _evaluator = new(new SubstrateCatalogue(Substrates, ["silt"]));
        private readonly Readers _readers;

        public World(Func<int, int, int> surface, CellIndex? building = null, IRoadWaterReader? water = null)
        {
            var occupancy = new byte[Side * Side];
            if (building is { } cell)
            {
                occupancy[cell.Value] = (byte)CellOccupancy.NoBuilding;
            }

            Terrain = Grid(surface, occupancy);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, TerraformingSamples.Parameters, Orders, RoomForTheEarth());
            _handler = new ConfirmWorkOrderHandler(_validation, Orders);
            Terraforming = new StateTerraforming(_validation);
            _readers = new Readers(Terrain, Terraforming, water);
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

        public StateTerraforming Terraforming { get; }

        public PlanEvaluation Evaluate(TerraformingPlan plan)
        {
            var result = new PlanEvaluation();
            _evaluator.Evaluate(plan, _readers, result);
            return result;
        }

        public ConfirmWorkOrderCommand CommandOf(TerraformingPlan plan) =>
            _evaluator.CommandOf(plan, _readers, Evaluate(plan).OrderFingerprint);

        // The readers give the ground and throw on anything else, the pricing of an order included.
        public ConfirmWorkOrderCommand CommandWithoutPricing(TerraformingPlan plan, PlanFingerprint seen) =>
            _evaluator.CommandOf(plan, new GroundOnly(Terrain), seen);

        public ReasonCode Validate(ConfirmWorkOrderCommand command) => _handler.Validate(command, default).Reason;

        public IReadOnlyList<CellIndex> FootprintOf(ConfirmWorkOrderCommand command) =>
            Terraforming.Evaluate(command.Area.AsSpan()).Footprint;

        public IReadOnlyList<PlannedWall> PlannedWallsOf(TerraformingPlan plan) =>
            Terraforming.Evaluate([], CommandOf(plan).Walls).Walls;

        public WorkOrderId Confirm(ConfirmWorkOrderCommand command)
        {
            Assert.True(_handler.Validate(command, default).IsValid);
            return new WorkOrderId(_handler.Apply(command, default));
        }

        public IReadOnlyList<CellIndex> FootprintOfOrder(WorkOrderId order) =>
        [
            .. Enumerable.Range(0, Side * Side).Select(cell => new CellIndex(cell))
                .Where(cell => Orders.TryGetUnfinishedAt(cell, out var at) && at == order),
        ];

        // A stockpile out of the way takes what is cut, so the work here is only that of the ground.
        private StockpileSurplus RoomForTheEarth()
        {
            var resources = new ResourceState(SurplusDoubles.Catalogue);
            var stockpiles = SurplusDoubles.Empty(resources);
            var id = stockpiles.Add([new CellIndex((Side * Side) - 1)], new StorageSites(resources).Create());
            stockpiles.MarkPrepared(id);
            return SurplusDoubles.Surplus(Terrain, Orders, stockpiles, ["silt"], Substrates, Side);
        }

        private static TerrainGrid Grid(Func<int, int, int> surfaceAt, byte[] occupancy)
        {
            var surface = Enumerable.Range(0, Side * Side).Select(cell => surfaceAt(cell % Side, cell / Side)).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - (5 * Metre)).ToArray(),
                Occupancy = occupancy,
            });
        }
    }
}
