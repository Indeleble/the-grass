using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>A raised oblique wall keeps the length of its line: what it reserves, what taking it down gives back
/// and costs, and what it still asks for (rule 9, F5).</summary>
public sealed class WallStandingLengthTests
{
    private const int Side = 32;
    private const int FirstCell = 8;
    private const int CellCount = 9;
    private const int Ground = 100 * Elevation.UnitsPerMetre;
    private const int Height = Elevation.UnitsPerMetre;

    // Nine cells on a diagonal that measure what a line at 30 degrees does, not the 2 828 mm of their facing.
    private const int LineMm = 20_789;
    private const byte Stone = 0;
    private const byte Wood = 1;
    private const long Stored = 100_000_000;

    // A section without a length would be saved as a wall of 0 mm, which no load accepts.
    [Theory]
    [InlineData(typeof(PlannedSection))]
    [InlineData(typeof(WallSection))]
    public void A_section_cannot_be_built_without_its_length(Type section) =>
        Assert.True(section.GetProperty("LengthMm")!.IsDefined(typeof(RequiredMemberAttribute), inherit: false));

    // CA-H050b-1
    [Fact]
    public void Run_AnObliqueWall_ReservesTheFaceOfItsLine()
    {
        var game = new Game(Stone);

        var wall = game.FinishedWall(reserving: true);

        Assert.Equal(Stored - MaterialOf(Stone, Shares), game.FreeStored);
        Assert.Equal(Shares, game.Sections(wall).Select(section => section.LengthMm));
    }

    // CA-H050b-1
    [Fact]
    public void Run_TakingAnObliqueWallDown_FreesWhatItReservedAndCostsTheHoursOfItsFace()
    {
        var game = new Game(Stone);
        var wall = game.FinishedWall(reserving: true);

        var demolition = game.ConfirmedDemolition(wall);

        Assert.Equal(Shares.Select(length => DemolitionOf(Stone, length)), game.WorkOfSegments(demolition));
        game.RunValidationMode();
        Assert.Equal(Stored, game.FreeStored);
    }

    // CA-H050b-2
    [Fact]
    public void Run_TakingPartOfAnObliqueWallDown_GivesBackTheFaceOfThoseSections()
    {
        var game = new Game(Stone);
        var wall = game.FinishedWall(reserving: true);
        var reserved = game.FreeStored;
        var part = Cells[2..5];

        game.ConfirmedDemolition(wall, part);
        game.RunValidationMode();

        var freed = MaterialOf(Stone, Shares[2..5]);
        Assert.Equal(reserved + freed, game.FreeStored);
        var left = game.Sections(wall).Select(section => section.LengthMm).ToArray();
        Assert.Equal(MaterialOf(Stone, Shares), freed + MaterialOf(Stone, left));
    }

    // CA-H050b-3
    [Theory]
    [InlineData(Stone)]
    [InlineData(Wood)]
    public void WallNeeds_AnObliqueWallNotBuilt_AsksForTheFaceOfItsLine(byte material)
    {
        var game = new Game(material);
        var order = game.ConfirmedOrder();

        var needs = CommittedEarth.WallNeeds(game.Orders, TerraformingSamples.Parameters, order);

        Assert.Equal(
            Shares.Select(length => MaterialOf(material, [length])), needs.Select(need => need.Quantity));
    }

    // CA-H050b-3
    [Fact]
    public void WantedStone_AnObliqueStoneWallNotBuilt_IsTheSumOfItsFaces()
    {
        var game = new Game(Stone);
        var order = game.ConfirmedOrder();

        var wanted = CommittedEarth.WantedStone(
            game.Orders, TerraformingSamples.Parameters, order, game.Materials);

        Assert.Equal(MaterialOf(Stone, Shares), wanted);
    }

    private static CellIndex[] Cells =>
        [.. Enumerable.Range(FirstCell, CellCount).Select(at => new CellIndex((at * Side) + at))];

    private static int[] Shares =>
        [.. Enumerable.Range(0, CellCount).Select(
            at => (LineMm * (at + 1) / CellCount) - (LineMm * at / CellCount))];

    private static long MaterialOf(byte material, IEnumerable<int> lengths) => lengths.Sum(length =>
        WallMaterial.MaterialFor(
            TerraformingSamples.Parameters.WallMaterials[material],
            WallMaterial.FaceAreaCm2(length, Height)).CubicCentimetres);

    private static Duration DemolitionOf(byte material, int lengthMm)
    {
        var parameters = TerraformingSamples.Parameters;
        var face = new WallFace(
            parameters.WallMaterials[material].ResourceId, WallMaterial.FaceAreaCm2(lengthMm, Height));
        return SegmentWork.Of(
            parameters, new SegmentQuantities { WallsDemolished = [face] }, plantRemovalWork: default);
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }

    private sealed class Game
    {
        private readonly CommandQueue _queue;
        private readonly ValidationModeExecutor _executor;
        private readonly ResourceState _resources = new(SurplusDoubles.Catalogue);
        private readonly StorageSites _storage;
        private readonly SiteId _store;
        private readonly byte _material;
        private long _step;

        public Game(byte material)
        {
            _material = material;
            var terrain = FlatTerrain();
            _storage = new StorageSites(_resources);
            _store = _storage.Create();
            var resource = TerraformingSamples.Parameters.WallMaterials[material].ResourceId;
            _storage.Enter(_store, Lot.Create(SurplusDoubles.Catalogue, resource, Stored));
            var stockpiles = SurplusDoubles.Empty(_resources);
            var surplus = SurplusDoubles.Surplus(terrain, Orders, stockpiles, ["silt"], Substrates, Side);
            var validation = new WorkOrderValidation(
                terrain, Substrates, TerraformingSamples.Parameters, Orders, surplus);
            Materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, ["silt"], new SurplusDoubles.FixedSoil());
            var reservations = new EarthReservations(
                stockpiles,
                new StockpilePlacement(terrain, new NoObstacles(), Orders, stockpiles),
                Materials,
                TerraformingSamples.Parameters);
            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ConfirmWorkOrder.Register(types);
            DemolishWall.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable(["terraforming"], []));
            _queue.RegisterHandler(new ReserveEarthHandler(terrain, Orders, reservations, _storage));
            _queue.RegisterHandler(new ConfirmWorkOrderHandler(validation, Orders));
            _queue.RegisterHandler(new DemolishWallHandler(new WallDemolition(validation), Orders));
            _queue.RegisterHandler(new ApplySegmentHandler(
                terrain, new TerrainEditor(terrain), Orders, surplus, _storage, TerraformingSamples.Parameters));
            _executor = new ValidationModeExecutor(
                Orders, _queue.SinkForSystem("terraforming"), substrate: 0, hasSoil: false);
        }

        public WorkOrders Orders { get; } = new();

        public ExcavatedMaterials Materials { get; }

        public long FreeStored =>
            _resources.Sites.LotsOf(_store).Sum(lot => _storage.FreeAt(_store, lot.Variant));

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

        public WorkOrderId ConfirmedOrder()
        {
            var line = new WallLine(
                [.. Cells], StepDirection.East, _material, Height, LengthMm: LineMm);
            return new WorkOrderId(Applied(_queue.PlayerInbox.Submit(
                new ConfirmWorkOrderCommand([], [line]))).ResultValue);
        }

        public WallId FinishedWall(bool reserving)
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

        public ImmutableArray<WallSection> Sections(WallId id)
        {
            Assert.True(Orders.Walls.TryGet(id, out var wall));
            return wall.Sections;
        }

        public WorkOrderId ConfirmedDemolition(WallId wall, params CellIndex[] cells) =>
            new(Applied(_queue.PlayerInbox.Submit(new DemolishWallCommand(wall, [.. cells]))).ResultValue);

        public IEnumerable<Duration> WorkOfSegments(WorkOrderId order) =>
            Orders.Segments.Of(order).ToArray().Select(id =>
            {
                Assert.True(Orders.Segments.TryGet(id, out var segment));
                return segment.Work;
            });

        public void RunValidationMode()
        {
            _executor.Run(default);
            _queue.ApplyPending(++_step);
        }

        private CommandOutcome Applied(CommandTicket ticket)
        {
            _queue.ApplyPending(++_step);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            Assert.True(outcome.Applied);
            return outcome;
        }

        private static TerrainGrid FlatTerrain()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            return new TerrainGrid(new InitialTerrain
            {
                Shape = new GridShape(Side, Side, chunkSideCells: 16),
                SubstrateIds = ["silt"],
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = new byte[Side * Side],
                BottomSubstrate = new byte[Side * Side],
                BottomTop = surface.Select(top => top - (10 * Elevation.UnitsPerMetre)).ToArray(),
                Occupancy = new byte[Side * Side],
            });
        }
    }
}
