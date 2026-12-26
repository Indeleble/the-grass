using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Tests.Commands;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The question «would extract_cell take it, and how much would it lower?» and the command (terraforming,
// rule 8; CA-95).
public class CellExtractionTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Rock = 1;

    // A cell is 2 m by 2 m: 4 m2 of a unit of 1/10 000 m is 400 cm3.
    private const long Cm3PerUnit = 400;

    // The entry depth of the water: the visible minimum of 50 mm and the hysteresis of 20.
    private const int EntersWaterMm = 70;

    private const int WallWithoutSupport = 8;
    private const int BatterDoesNotLand = 5;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly CellIndex Centre = Cell(20, 20);

    // CA-95
    [Fact]
    public void Ask_ACellOfSoilThatTheBankHolds_AcceptsAndSaysHowMuchItLowers()
    {
        var world = new World();

        var answer = world.Query.Ask(Centre, Metre / 4);

        Assert.True(answer.IsAccepted);
        Assert.Equal(Metre / 4, answer.LoweredUnits);
    }

    // CA-95
    [Fact]
    public void Ask_ACellUnderWater_RefusesBecauseOfTheWater()
    {
        var world = new World();
        world.Water.Set(Centre, EntersWaterMm);

        var answer = world.Query.Ask(Centre, Metre / 4);

        Assert.False(answer.IsAccepted);
        Assert.Equal(ExtractionRejections.UnderWater, answer.Reason);
        Assert.Equal(0, answer.LoweredUnits);
    }

    [Fact]
    public void Ask_ACellWithLessWaterThanTheEntryDepth_StillAccepts()
    {
        var world = new World();
        world.Water.Set(Centre, EntersWaterMm - 1);

        Assert.True(world.Query.Ask(Centre, Metre / 4).IsAccepted);
    }

    // CA-H045b-1: each depth is rounded to millimetres on its own, 50 and 20, as the stockpiles do, and not their
    // sum, 71.
    [Theory]
    [InlineData(69, true)]
    [InlineData(70, false)]
    public void Ask_WithFractionsOfAMillimetreInTheData_EntersTheWaterWhereTheStockpilesDo(int depthMm, bool accepted)
    {
        var parameters = TerraformingSamples.Parameters with { UnderwaterHysteresisM = 0.0204 };
        var world = new World(parameters: parameters, visibleMinDepthM: 0.0504);
        world.Water.Set(Centre, depthMm);

        Assert.Equal(accepted, world.Query.Ask(Centre, Metre / 4).IsAccepted);
    }

    // CA-95: a bank that does not land inside the cell would need a batter, and an extraction adds none.
    [Fact]
    public void Ask_ACutInSoilWhoseBankSpillsOverTheNeighbours_RefusesWithoutLanding()
    {
        var world = new World();

        var answer = world.Query.Ask(Centre, Metre);

        Assert.Equal(new ReasonCode(BatterDoesNotLand), answer.Reason);
    }

    [Fact]
    public void Ask_AnyDepthInRock_AcceptsBecauseRockStandsVertical()
    {
        var world = new World(soilUnits: 0);

        var answer = world.Query.Ask(Centre, 5 * Metre);

        Assert.True(answer.IsAccepted);
        Assert.Equal(5 * Metre, answer.LoweredUnits);
    }

    // CA-95: a wall holds the ground and loses it when the cut takes what is under its base.
    [Theory]
    [InlineData(WallX, Ground - Metre)]
    [InlineData(WallX - 1, Ground - Metre)]
    public void Ask_ACellBesideAFinishedWall_RefusesBecauseOfTheSupport(int x, int target)
    {
        var world = new World(soilUnits: 0, level: East(2 * Metre));
        world.FinishWall();

        var answer = world.Query.Ask(Cell(x, FirstZ + 4), Ground - target);

        Assert.Equal(new ReasonCode(WallWithoutSupport), answer.Reason);
    }

    [Fact]
    public void Ask_ACellOfAnOverlappingWorkOrder_Refuses()
    {
        var world = new World(soilUnits: 0);
        world.Orders.Create([new SegmentDefinition(
            SegmentTask.Cut,
            new Duration(1),
            [new TargetCell(Centre, new Elevation(Ground - Metre))])],
            [Centre]);

        var answer = world.Query.Ask(Centre, Metre / 4);

        Assert.Equal(WorkOrderRejections.OverlapsWorkOrder, answer.Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ask_ADepthThatIsNotPositive_Refuses(int depth)
    {
        var answer = new World().Query.Ask(Centre, depth);

        Assert.Equal(ExtractionRejections.NoDepth, answer.Reason);
    }

    [Fact]
    public void Ask_ACellOffTheMap_Refuses()
    {
        var answer = new World().Query.Ask(new CellIndex(Side * Side), Metre / 4);

        Assert.Equal(WorkOrderRejections.NotOnMap, answer.Reason);
    }

    // CA-95: nothing changes, nothing is reserved.
    [Fact]
    public void Ask_AnyAnswer_ChangesNothing()
    {
        var world = new World();
        var before = world.StateHash();

        world.Query.Ask(Centre, Metre / 4);
        world.Query.Ask(Centre, Metre);
        world.Water.Set(Centre, EntersWaterMm);
        world.Query.Ask(Centre, Metre / 4);

        Assert.Equal(before, world.StateHash());
        Assert.Empty(world.Delivery.Deliveries);
    }

    // CA-95: the answer is for the neighbourhood of now.
    [Fact]
    public void Ask_AfterTheNeighboursAreLowered_WorksTheAnswerOutAgain()
    {
        var world = new World();
        Assert.Equal(new ReasonCode(BatterDoesNotLand), world.Query.Ask(Centre, Metre / 2).Reason);

        world.LowerRing(Centre, Metre / 2);

        Assert.True(world.Query.Ask(Centre, Metre / 2).IsAccepted);
    }

    [Fact]
    public void Apply_AnAcceptedExtraction_LowersTheCellExactlyWhatTheQuerySaid()
    {
        var world = new World();
        var answer = world.Query.Ask(Centre, Metre / 4);

        var result = world.Send(new ExtractCellCommand(Centre, Metre / 4));

        Assert.True(result.Applied);
        Assert.Equal(Ground - answer.LoweredUnits, world.Terrain.Surface(Centre).Units);
        Assert.Equal(Ground, world.Terrain.Surface(Cell(21, 20)).Units);
    }

    // The volume comes out by substrate with no rounding: 0.3 m of silt then 0.2 m of rock.
    [Fact]
    public void Apply_AnExtractionThroughTwoStrata_DeliversTheExactVolumeOfEach()
    {
        var world = new World(soilUnits: 3_000);

        var result = world.Send(new ExtractCellCommand(Centre, 5_000));

        Assert.True(result.Applied);
        var delivery = Assert.Single(world.Delivery.Deliveries);
        Assert.Equal(Centre, delivery.Cell);
        Assert.Equal(
            [(Silt, 3_000 * Cm3PerUnit), (Rock, 2_000 * Cm3PerUnit)],
            delivery.Volumes.Select(volume => (volume.Substrate, volume.Volume.CubicCentimetres))
                .OrderBy(volume => volume.Substrate));
    }

    [Fact]
    public void Apply_AnExtractionThatIsNoLongerAccepted_IsRefusedAndChangesNothing()
    {
        var world = new World();
        world.Water.Set(Centre, EntersWaterMm);

        var result = world.Send(new ExtractCellCommand(Centre, Metre / 4));

        Assert.False(result.Applied);
        Assert.Equal(ExtractionRejections.UnderWater, result.Reason);
        Assert.Equal(Ground, world.Terrain.Surface(Centre).Units);
        Assert.Empty(world.Delivery.Deliveries);
    }

    [Fact]
    public void Apply_WhenNobodyCanTakeTheMaterial_IsRefusedAndChangesNothing()
    {
        var world = new World();
        world.Delivery.Accepts = false;

        var result = world.Send(new ExtractCellCommand(Centre, Metre / 4));

        Assert.False(result.Applied);
        Assert.Equal(ExtractionRejections.NoRoomForMaterial, result.Reason);
        Assert.Equal(Ground, world.Terrain.Surface(Centre).Units);
    }

    [Fact]
    public void Declaration_IsAnExtractionOfTheTerrainStageThatOnlySystemsCanSend()
    {
        var declaration = ExtractCellCommand.Declaration;

        Assert.Equal("terraforming.extract_cell", declaration.TextId);
        Assert.Equal(ApplyStage.Terrain, declaration.Stage);
        Assert.Equal([CommandOrigin.System], declaration.Origins);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void CheckShape_ADepthThatIsNotPositive_IsRejected(int depth) =>
        Assert.NotNull(ExtractCellCommand.CheckShape(new ExtractCellCommand(Centre, depth)));

    [Fact]
    public void Codec_WritesAndReadsBackTheCellAndTheDepth()
    {
        var codecs = Codecs();
        var command = new ExtractCellCommand(Centre, Metre / 4);

        Assert.Equal(command, CommandCodecChecks.RoundTrip(codecs, command));
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 0)]
    [InlineData(0, -3)]
    public void Codec_ACellOrDepthThatCannotBe_IsInvalidData(int cell, int depth)
    {
        var bytes = CommandCodecChecks.Framed("terraforming.extract_cell", 1, writer =>
        {
            writer.Write(cell);
            writer.Write(depth);
        });

        CommandCodecChecks.AssertInvalid(Codecs(), bytes);
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ExtractCell.Register(types);
        var codecs = new CommandCodecs(types);
        ExtractCellCodec.AddTo(codecs);
        return codecs;
    }

    private const int WallX = 30;
    private const int FirstZ = 20;
    private const int Length = 10;

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Func<int, int, int> East(int height) => (x, _) => x > WallX ? Ground + height : Ground;

    // The water of each cell, in millimetres, as a double of hydrology.
    private sealed class WaterDouble : IStockpileWater
    {
        private readonly Dictionary<CellIndex, int> _depths = [];

        public void Set(CellIndex cell, int mm) => _depths[cell] = mm;

        public int DepthMm(CellIndex cell) => _depths.GetValueOrDefault(cell);
    }

    private sealed class DeliveryDouble : IExtractionDelivery
    {
        public bool Accepts { get; set; } = true;

        public List<(CellIndex Cell, ImmutableArray<MaterialVolume> Volumes)> Deliveries { get; } = [];

        public bool CanDeliver(CellIndex cell) => Accepts;

        public void Deliver(CellIndex cell, ImmutableArray<MaterialVolume> volumes) =>
            Deliveries.Add((cell, volumes));
    }

    private sealed class World
    {
        private static readonly string[] Ids = ["silt", "rock"];

        private readonly WorkOrderValidation _validation;
        private readonly ExtractCellHandler _handler;
        private readonly CommandQueue _queue;
        private readonly ValidationModeExecutor _executor;
        private long _step;

        // Of silt: `soilUnits` of top layer over rock.
        public World(
            int soilUnits = Metre,
            Func<int, int, int>? level = null,
            TerraformingParameters? parameters = null,
            double visibleMinDepthM = 0.05)
        {
            Terrain = TerrainOf(soilUnits, level ?? ((_, _) => Ground));
            var surplus = SurplusDoubles.Surplus(
                Terrain, Orders, SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)), Ids, Substrates, Side);
            _validation = new WorkOrderValidation(
                Terrain, Substrates, parameters ?? TerraformingSamples.Parameters, Orders, surplus);
            Query = new CellExtractionQuery(_validation, Water, visibleMinDepthM);
            _handler = new ExtractCellHandler(Query, new TerrainEditor(Terrain), Delivery);
            var types = new CommandTypeRegistry();
            ConfirmWorkOrder.Register(types);
            ApplySegment.Register(types);
            ExtractCell.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["terraforming", "mining"], []));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(_validation, Orders));
            _queue.RegisterHandler(SurplusDoubles.ApplyHandler(
                Terrain, new TerrainEditor(Terrain), Orders, Ids, Substrates, Side));
            _queue.RegisterHandler(_handler);
            _executor = new ValidationModeExecutor(
                Orders, _queue.SinkForSystem("terraforming"), substrate: Silt, hasSoil: false);
        }

        private static IReadOnlyList<Substrate> Substrates { get; } =
        [
            Of(SubstrateType.Soil, 25),
            Of(SubstrateType.Rock, 90),
        ];

        public TerrainGrid Terrain { get; }

        public WorkOrders Orders { get; } = new();

        public WaterDouble Water { get; } = new();

        public DeliveryDouble Delivery { get; } = new();

        public CellExtractionQuery Query { get; }

        public ulong StateHash()
        {
            var writer = new TheGrass.Simulation.Hashing.CanonicalWriter();
            Terrain.WriteState(writer);
            Orders.WriteState(writer);
            return writer.ComputeHash();
        }

        public CommandOutcome Send(ExtractCellCommand command)
        {
            var ticket = _queue.SinkForSystem("mining").Emit(command);
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public void LowerRing(CellIndex centre, int units)
        {
            var at = Shape.CellAt(centre);
            CellThickness[] ring =
            [
                .. from dz in new[] { -1, 0, 1 }
                   from dx in new[] { -1, 0, 1 }
                   where dx != 0 || dz != 0
                   select new CellThickness(Cell(at.X + dx, at.Z + dz), units),
            ];
            new TerrainEditor(Terrain).Apply(TerrainEdit.Excavation(ring));
        }

        // A stone wall of 2 m holding the higher ground to the east of its column.
        public void FinishWall()
        {
            var cells = Enumerable.Range(FirstZ, Length).Select(z => Cell(WallX, z)).ToImmutableArray();
            var wall = new WallLine(cells, StepDirection.East, 0);
            var ticket = _queue.PlayerInbox.Submit(new ConfirmWorkOrderCommand([], [wall]));
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied);
            _executor.Run(default);
            _queue.ApplyPending(++_step);
        }

        private static Substrate Of(SubstrateType type, double angle) => new()
        {
            Type = type,
            InfiltrationMmPerDay = new Ratio(1, 1),
            RetentionMmPerM = new Ratio(1, 1),
            PercolationMmPerDay = new Ratio(1, 1),
            LateralMmPerDay = new Ratio(1, 1),
            FieldCapacityPct = new Ratio(1, 1),
            MaxBatterAngleDeg = angle,
        };

        private static TerrainGrid TerrainOf(int soilUnits, Func<int, int, int> level)
        {
            var surface = Enumerable.Range(0, Side * Side).Select(at => level(at % Side, at / Side)).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = Ids,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Rock, Side * Side).ToArray(),
                BottomTop = surface.Select(top => top - soilUnits).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
