using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// The earth a fill reserves in the stockpiles (terraforming, rules 4 and 5).
public class EarthReservationTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const long CubicMetre = 1_000_000;

    // A cell of 2 x 2 m filled 1 m.
    private const long CellCube = 4 * CubicMetre;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly string[] SubstrateIds = ["silt", "gravel"];

    // CA-07
    [Fact]
    public void Reserve_WithEmptyStockpiles_WaitsForEarthAndReservesOnceItArrives()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        var fill = game.Fill(5 * Metre / 2, Cell(20, 20));

        game.Reserve(fill);

        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(fill));
        Assert.False(game.Apply(fill).Applied);
        Assert.Equal(Ground, game.Terrain.Surface(Cell(20, 20)).Units);

        game.Put(stockpile, "silt", soil: false, 10 * CubicMetre);
        game.Reserve(fill);

        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
        Assert.True(game.Apply(fill).Applied);
        Assert.Equal(SegmentState.Finished, game.StateOf(fill));
        Assert.Equal(Ground + (5 * Metre / 2), game.Terrain.Surface(Cell(20, 20)).Units);
    }

    // CA-10c
    [Fact]
    public void Reserve_WithOnlyStone_WaitsForEarth()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.PutStone(stockpile, 100 * CubicMetre);
        var fill = game.Fill(Metre, Cell(20, 20));

        game.Reserve(fill);

        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(fill));
        Assert.Equal(0, game.Reserved(stockpile));
    }

    [Theory]
    [InlineData(CellCube, CellCube)]
    [InlineData(CellCube - 400, 0)]
    public void Reserve_TakesTheWholeVolumeOrNothing(long available, long reserved)
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, available);

        game.Reserve(game.Fill(Metre, Cell(20, 20)));

        Assert.Equal(reserved, game.Reserved(stockpile));
    }

    // CA-43
    [Fact]
    public void Apply_PutsEarthWithSoilOnTopAndTheRestBelow()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 10 * CubicMetre);
        game.Put(stockpile, "gravel", soil: false, 100 * CubicMetre);
        var fill = game.Fill(3 * Metre, Cell(20, 20));

        game.Reserve(fill);
        game.Apply(fill);

        Assert.Equal([(Silt, Metre, true), (Gravel, 2 * Metre, false)], game.StrataOf(Cell(20, 20)));
        Assert.Equal(12 * CubicMetre, game.Reserved(stockpile));
    }

    // CA-43
    [Fact]
    public void Apply_WithoutEarthWithoutSoil_CompletesWithTheOther()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 20 * CubicMetre);
        var fill = game.Fill(3 * Metre, Cell(20, 20));

        game.Reserve(fill);
        game.Apply(fill);

        Assert.Equal([(Silt, 3 * Metre, true)], game.StrataOf(Cell(20, 20)));
    }

    // CA-60
    [Fact]
    public void Reserve_ScarceEarthWithSoil_GoesAlwaysToTheFirstCell()
    {
        static (Game Game, ulong Hash) Play()
        {
            var game = new Game();
            var stockpile = game.Stockpile(Cell(25, 20));
            game.Put(stockpile, "silt", soil: true, CubicMetre);
            game.Put(stockpile, "gravel", soil: false, 100 * CubicMetre);
            var fill = game.Fill(Metre, Cell(21, 20), Cell(20, 20));
            game.Reserve(fill);
            game.Apply(fill);
            return (game, game.Hash());
        }

        var (game, hash) = Play();

        Assert.Equal([(Silt, Metre / 4, true), (Gravel, 3 * Metre / 4, false)], game.StrataOf(Cell(20, 20)));
        Assert.Equal([(Gravel, Metre, false)], game.StrataOf(Cell(21, 20)));
        Assert.Equal(hash, Play().Hash);
    }

    // CA-44
    [Fact]
    public void Reserve_ServesTheSegmentsByIdAndLeavesNothingToTheOneThatDoesNotFit()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(40, 40));
        game.Put(stockpile, "silt", soil: false, 100 * CubicMetre);
        var first = game.Fill(Metre, Row(10, 20));
        var second = game.Fill(Metre, Row(14, 20));

        game.Reserve(second, first);

        Assert.Equal(SegmentState.Pending, game.StateOf(first));
        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(second));
        Assert.Equal(80 * CubicMetre, game.Reserved(stockpile));
    }

    // CA-59
    [Theory]
    [InlineData(40, 40, 40, 20)]
    [InlineData(30, 0, 0, 0)]
    public void Reserve_JoinsStockpilesFromTheNearestToTheFarthest(int inEach, int near, int middle, int far)
    {
        var game = new Game();
        var farthest = game.Stockpile(Cell(37, 20));
        var nearest = game.Stockpile(Cell(27, 20));
        var between = game.Stockpile(Cell(32, 20));
        foreach (var stockpile in new[] { nearest, between, farthest })
        {
            game.Put(stockpile, "silt", soil: false, inEach * CubicMetre);
        }

        // 25 cells of 1 m around (20, 20): 100 cubic metres.
        var fill = game.Fill(
            Metre, [.. Enumerable.Range(0, 25).Select(i => Cell(18 + (i % 5), 18 + (i / 5)))]);

        game.Reserve(fill);

        Assert.Equal(
            (near * CubicMetre, middle * CubicMetre, far * CubicMetre),
            (game.Reserved(nearest), game.Reserved(between), game.Reserved(farthest)));
        Assert.Equal(near > 0 ? SegmentState.Pending : SegmentState.WaitingForEarth, game.StateOf(fill));
    }

    // CA-93j
    [Fact]
    public void Reserve_SkipsAWetStockpile()
    {
        var game = new Game();
        var near = game.Stockpile(Cell(25, 20));
        var far = game.Stockpile(Cell(30, 20));
        game.Put(near, "silt", soil: false, 50 * CubicMetre);
        game.Put(far, "silt", soil: false, 50 * CubicMetre);
        game.Soak(near, 300);
        var fill = game.Fill(15 * Metre / 2, Cell(20, 20));

        game.Reserve(fill);

        Assert.Equal((0L, 30 * CubicMetre), (game.Reserved(near), game.Reserved(far)));
        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
    }

    // CA-93k
    [Fact]
    public void Reserve_WithTheOnlyEarthUnderWater_WaitsUntilTheStockpileDries()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: false, 50 * CubicMetre);
        game.Soak(stockpile, 300);
        var fill = game.Fill(15 * Metre / 2, Cell(20, 20));

        game.Reserve(fill);

        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(fill));
        Assert.Equal((50 * CubicMetre, 0L), (game.Content(stockpile), game.Reserved(stockpile)));

        game.Soak(stockpile, 49);
        game.Reserve(fill);

        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
        Assert.Equal(30 * CubicMetre, game.Reserved(stockpile));
    }

    // CA-93l
    [Fact]
    public void Reserve_AReservationMadeBeforeTheWaterStaysAndIsDeliveredAfter()
    {
        var game = new Game();
        var wet = game.Stockpile(Cell(25, 20));
        var dry = game.Stockpile(Cell(30, 20));
        game.Put(wet, "silt", soil: false, 50 * CubicMetre);
        game.Put(dry, "silt", soil: false, 50 * CubicMetre);
        var fill = game.Fill(15 * Metre / 2, Cell(20, 20));
        game.Reserve(fill);

        game.Soak(wet, 300);
        var again = game.Reserve(fill);

        Assert.False(again.Applied);
        Assert.Equal(SegmentState.Pending, game.StateOf(fill));
        Assert.Equal((30 * CubicMetre, 0L), (game.Reserved(wet), game.Reserved(dry)));

        game.Soak(wet, 0);
        game.Deliver(wet, 30 * CubicMetre);

        Assert.Equal((20 * CubicMetre, 0L), (game.Content(wet), game.Reserved(wet)));
        Assert.Empty(game.Violations());
    }

    // CA-H043-3: the count of earth is what a fill could reserve, so a wet stockpile adds nothing.
    [Fact]
    public void AvailableEarth_WithAWetAndADryStockpile_CountsOnlyTheDryOne()
    {
        var game = new Game();
        var wet = game.Stockpile(Cell(25, 20));
        var dry = game.Stockpile(Cell(30, 20));
        game.Put(wet, "silt", soil: false, 50 * CubicMetre);
        game.Put(dry, "silt", soil: false, 20 * CubicMetre);
        game.Soak(wet, 300);

        Assert.Equal(20 * CubicMetre, game.Available());
    }

    // CA-H043-1: whole units only, as Reserve counts them (a unit is 400 cm3).
    [Fact]
    public void AvailableEarth_CountsWholeUnitsOfEachLot()
    {
        var game = new Game();
        var dry = game.Stockpile(Cell(30, 20));
        game.Put(dry, "silt", soil: false, (20 * CubicMetre) + 399);

        Assert.Equal(20 * CubicMetre, game.Available());
    }

    // CA-H045-1: what two cuts keep of one lot adds up before it is cut into units: 1.5 + 1.5 are 3.
    [Fact]
    public void Reserve_WithTheCommittedEarthSplitInTwoCuts_AddsItUpBeforeTruncating()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 1_200);
        var kept = game.Commit(stockpile, (Cut: 2, Quantity: 600), (Cut: 3, Quantity: 600));

        var reservation = game.ReserveDirect(Cell(20, 20), 3, kept);

        Assert.NotNull(reservation);
        Assert.Equal(1_200, reservation.Value.Sources.Sum(source => source.Quantity));
        Assert.Equal([2L, 3L], reservation.Value.Sources.Select(source => source.Cut.Value));
        Assert.Equal(1_200, game.Reserved(stockpile));
    }

    // CA-H045-1: a candidate of less than a unit is no source, committed or not.
    [Fact]
    public void Reserve_WithCommittedEarthOfLessThanAUnit_DrawsNothingFromIt()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 399);
        var kept = game.Commit(stockpile, (Cut: 2, Quantity: 399));

        Assert.Null(game.ReserveDirect(Cell(20, 20), 1, kept));
        Assert.Equal(0, game.Available(kept));
    }

    // CA-H045-1: the count and the reservation see the same earth, with commitments too.
    [Fact]
    public void AvailableEarth_WithCommittedEarthSplitInTwoCuts_IsWhatReserveCanTake()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 1_300);
        var kept = game.Commit(stockpile, (Cut: 2, Quantity: 600), (Cut: 3, Quantity: 600));

        var available = game.Available(kept);

        Assert.Equal(1_200, available);
        Assert.NotNull(game.ReserveDirect(Cell(20, 20), (int)(available / 400), kept));
        Assert.Null(game.ReserveDirect(Cell(21, 20), 1, []));
    }

    // CA-H045-5 (R1): joining what the cuts keep must not change the order between cuts: silt(c2), gravel(c2), silt(c3).
    [Fact]
    public void Reserve_WithSeveralLotsAndCuts_DrawsInTheOrderOfTheCuts()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 800);
        game.Put(stockpile, "gravel", soil: true, 400);
        var kept = game.CommitLots(
            stockpile, ("silt", Cut: 2, Quantity: 400), ("gravel", Cut: 2, Quantity: 400), ("silt", Cut: 3, Quantity: 400));

        var reservation = game.ReserveDirect(Cell(20, 20), 2, kept);

        Assert.NotNull(reservation);
        Assert.Equal(
            [(2L, 400L), (2L, 400L)], reservation.Value.Sources.Select(source => (source.Cut.Value, source.Quantity)));
        Assert.Equal(
            [Silt, Gravel], reservation.Value.Layers.Select(layer => layer.Substrate));
    }

    // R2: the committed rest and the free rest of one lot make a unit together: 600 + 200 are 2 units of 400.
    [Fact]
    public void Reserve_WithCommittedAndFreeEarthOfOneLot_AddsThemUpBeforeTruncating()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "silt", soil: true, 800);
        var kept = game.Commit(stockpile, (Cut: 2, Quantity: 600));

        var available = game.Available(kept);
        var reservation = game.ReserveDirect(Cell(20, 20), 2, kept);

        Assert.Equal(800, available);
        Assert.NotNull(reservation);
        Assert.Equal(800, reservation.Value.Sources.Sum(source => source.Quantity));
    }

    // R5: the lots that complete a unit come in the order they first appear among the cuts, not in a map's order.
    [Fact]
    public void Reserve_WithSeveralLotsCompletingAUnit_TakesTheOneThatAppearsFirst()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "gravel", soil: true, 400);
        game.Put(stockpile, "silt", soil: true, 400);
        var kept = game.CommitLots(stockpile, ("gravel", Cut: 2, Quantity: 200), ("silt", Cut: 3, Quantity: 200));

        var reservation = game.ReserveDirect(Cell(20, 20), 1, kept);

        Assert.NotNull(reservation);
        Assert.Equal([Gravel], reservation.Value.Layers.Select(layer => layer.Substrate));
    }

    // R6: mirror of the case above, so that no fixed order by variant (ascending or descending) can pass both.
    [Fact]
    public void Reserve_WithTheCutsInTheOppositeOrder_TakesTheLotThatAppearsFirst()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 20));
        game.Put(stockpile, "gravel", soil: true, 400);
        game.Put(stockpile, "silt", soil: true, 400);
        var kept = game.CommitLots(stockpile, ("silt", Cut: 2, Quantity: 200), ("gravel", Cut: 3, Quantity: 200));

        var reservation = game.ReserveDirect(Cell(20, 20), 1, kept);

        Assert.NotNull(reservation);
        Assert.Equal([Silt], reservation.Value.Layers.Select(layer => layer.Substrate));
    }

    [Fact]
    public void Reserve_ASegmentThatIsNotAFill_IsRejected()
    {
        var game = new Game();
        var cut = game.Segment(SegmentTask.Cut, Ground - Metre, Cell(20, 20));

        var outcome = game.Reserve(cut);

        Assert.False(outcome.Applied);
        Assert.Equal(SegmentRejections.NotPending, outcome.Reason);
    }

    [Fact]
    public void Reservation_IsPartOfTheHashOfTheOrders()
    {
        var game = new Game();
        game.Put(game.Stockpile(Cell(25, 20)), "silt", soil: false, 100 * CubicMetre);
        var fill = game.Fill(Metre, Cell(20, 20));
        var before = game.OrdersHash();

        game.Reserve(fill);

        Assert.NotEqual(before, game.OrdersHash());
    }

    [Fact]
    public void Register_DeclaresReserveEarthAsASystemCommand()
    {
        var types = new CommandTypeRegistry();

        ReserveEarth.Register(types);

        var declaration = types.Get("terraforming.reserve_earth").Declaration;
        Assert.Equal(ApplyStage.General, declaration.Stage);
        Assert.Equal([CommandOrigin.System], declaration.Origins);
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheCommand()
    {
        var codecs = Codecs();
        var command = new ReserveEarthCommand([new SegmentId(7), new SegmentId(3)]);
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ReserveEarthCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Segments.ToArray(), read.Segments.ToArray());
    }

    [Theory]
    [InlineData(-1, 0L)]
    [InlineData(0, 0L)]
    [InlineData(1, 0L)]
    public void Codec_WhatCannotBeACommand_IsInvalidData(int count, long segment)
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.reserve_earth");
        writer.Write(1);
        writer.Write(count);
        writer.Write(segment);

        Assert.Throws<InvalidDataException>(
            () => Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ReserveEarth.Register(types);
        var codecs = new CommandCodecs(types);
        ReserveEarthCodec.AddTo(codecs);
        return codecs;
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    // Twenty cells, which filled 1 m are 80 cubic metres.
    private static CellIndex[] Row(int x, int z) =>
        [.. Enumerable.Range(0, 20).Select(i => Cell(x + (i % 4), z + (i / 4)))];

    private sealed class Game
    {
        private const string Works = "works";

        private readonly ConservationAudit _audit = new(SurplusDoubles.Catalogue);
        private readonly ResourceState _resources;
        private readonly StorageSites _storage;
        private readonly Stockpiles _stockpiles;
        private readonly WorkOrders _orders = new(new WorkOrderSaveContent(
            SurplusDoubles.Catalogue,
            EarthReservationTests.SubstrateIds,
            [.. TerraformingSamples.Parameters.WallMaterials.Select(material => material.ResourceId)]));
        private readonly CommandQueue _queue;
        private readonly Water _water = new();
        private readonly EarthReservations _reservations;
        private long _applied;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            Terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = EarthReservationTests.SubstrateIds,
                Surface = surface,
                ReferenceSurface = surface,
                TopLayerSubstrate = Enumerable.Repeat(Silt, Side * Side).ToArray(),
                BottomSubstrate = Enumerable.Repeat(Gravel, Side * Side).ToArray(),
                BottomTop = surface.Select(level => level - Metre).ToArray(),
                Occupancy = new byte[Side * Side],
            });
            _resources = new ResourceState(SurplusDoubles.Catalogue, _audit);
            _storage = new StorageSites(_resources);
            _stockpiles = SurplusDoubles.Empty(_resources);
            var placement = new StockpilePlacement(Terrain, new NoObstacles(), _orders, _stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, [], EarthReservationTests.SubstrateIds, new SurplusDoubles.FixedSoil());
            var reservations = _reservations = new EarthReservations(
                _stockpiles, placement, materials, TerraformingSamples.Parameters);

            var emitters = new EmitterTable([Works, "terraforming"], []);
            var owners = new StockFlowOwners(emitters, SurplusDoubles.Catalogue.IdOf);
            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ApplySegment.Register(types);
            TransferCommands.Register(
                types, new LotVariantCodec(SurplusDoubles.Catalogue), new StockFlowCodec(owners));
            _queue = new CommandQueue(types, emitters);
            _queue.RegisterHandler(new ReserveEarthHandler(Terrain, _orders, reservations, _storage));
            _queue.RegisterHandler(SurplusDoubles.ApplyHandler(
                Terrain, new TerrainEditor(Terrain), _orders, EarthReservationTests.SubstrateIds, [], Side));
            TransferCommands.Handle(_queue, _resources, new ResourceOwnership(owners));
        }

        public TerrainGrid Terrain { get; }

        public StockpileId Stockpile(CellIndex cell)
        {
            var id = _stockpiles.Add([cell], _storage.Create());
            _stockpiles.MarkPrepared(id);
            return id;
        }

        public void Put(StockpileId id, string substrate, bool soil, long quantity) => _storage.Enter(
            SiteOf(id),
            Lot.Create(
                SurplusDoubles.Catalogue,
                "earth",
                quantity,
                [("substrate", substrate), ("soil", soil ? "with" : "without")]));

        public void PutStone(StockpileId id, long quantity) =>
            _storage.Enter(SiteOf(id), Lot.Create(SurplusDoubles.Catalogue, "stone", quantity));

        public long Available() => _reservations.AvailableEarthCm3(_storage, []);

        public long Available(IReadOnlyList<EarthSource> committed) =>
            _reservations.AvailableEarthCm3(_storage, committed);

        // What the finished cuts keep of the lot of the stockpile, for the group of the fills.
        public IReadOnlyList<EarthSource> Commit(StockpileId id, params (long Cut, long Quantity)[] cuts)
        {
            var variant = Assert.Single(_stockpiles.LotsOf(id)).Variant;
            _storage.Commit(SiteOf(id), variant, Group, cuts.Sum(cut => cut.Quantity));
            return [.. cuts.Select(cut => new EarthSource(SiteOf(id), variant, cut.Quantity, new SegmentId(cut.Cut)))];
        }

        // As Commit, for a stockpile with several lots of soil earth: each piece names its substrate.
        public List<EarthSource> CommitLots(
            StockpileId id, params (string Substrate, long Cut, long Quantity)[] cuts)
        {
            var pieces = new List<EarthSource>();
            foreach (var (substrate, cut, quantity) in cuts)
            {
                var variant = Lot.Create(
                    SurplusDoubles.Catalogue, "earth", quantity, [("substrate", substrate), ("soil", "with")]).Variant;
                _storage.Commit(SiteOf(id), variant, Group, quantity);
                pieces.Add(new EarthSource(SiteOf(id), variant, quantity, new SegmentId(cut)));
            }

            return pieces;
        }

        public EarthReservation? ReserveDirect(CellIndex cell, int units, IReadOnlyList<EarthSource> committed) =>
            _reservations.Reserve([new CellThickness(cell, units)], _storage, Group, committed);

        private static CommitGroupId Group => new(1);

        public void Soak(StockpileId id, int depthMm)
        {
            _water.Depth = depthMm;
            _stockpiles.EvaluateWater(id, _water);
        }

        public SegmentId Fill(int thickness, params CellIndex[] cells) =>
            Segment(SegmentTask.Fill, Ground + thickness, cells);

        public SegmentId Segment(SegmentTask task, int target, params CellIndex[] cells)
        {
            var order = _orders.Create(
            [
                new SegmentDefinition(
                    task, new Duration(1), [.. cells.Select(cell => new TargetCell(cell, new Elevation(target)))]),
            ]);
            return _orders.Segments.Of(order)[0];
        }

        public CommandOutcome Reserve(params SegmentId[] segments) => Send(
            _queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([.. segments])));

        public CommandOutcome Apply(SegmentId segment) => Send(
            _queue.SinkForSystem(Works).Emit(new ApplySegmentCommand(segment, Silt, HasSoil: false)));

        // The double of the transport: what was reserved leaves for the work.
        public void Deliver(StockpileId id, long quantity)
        {
            var variant = Assert.Single(_stockpiles.LotsOf(id)).Variant;
            var sink = _queue.SinkForSystem(Works);
            var picked = Send(sink.Emit(new PickUpResourceCommand(
                SiteOf(id), variant, quantity, TransferSource.Reserved, default, KeepsHold: false)));
            Assert.True(picked.Applied);
            var load = new SiteId(picked.ResultValue);
            var delivered = Send(sink.Emit(
                new DeliverResourceCommand(load, variant, quantity, TransferDestination.ToNewWork())));
            Assert.True(delivered.Applied);
        }

        public SegmentState StateOf(SegmentId id)
        {
            Assert.True(_orders.Segments.TryGet(id, out var segment));
            return segment.State;
        }

        public long Reserved(StockpileId id) => _stockpiles.LotsOf(id)
            .Sum(lot => _resources.Sites.ReservedAt(SiteOf(id), lot.Variant));

        public long Content(StockpileId id) => _stockpiles.ContentOf(id);

        public IReadOnlyList<ConservationViolation> Violations() => _audit.Check(_resources.Sites);

        public (byte Substrate, int Thickness, bool HasSoil)[] StrataOf(CellIndex cell)
        {
            var column = Terrain.Column(cell);
            var strata = new (byte, int, bool)[column.FillCount];
            for (var depth = 0; depth < strata.Length; depth++)
            {
                var fill = column.FillFromTop(depth);
                strata[depth] = (fill.Substrate, fill.Thickness, fill.HasSoil);
            }

            return strata;
        }

        public ulong OrdersHash()
        {
            var writer = new CanonicalWriter();
            _orders.WriteState(writer);
            return writer.ComputeHash();
        }

        public ulong Hash()
        {
            var writer = new CanonicalWriter();
            Terrain.WriteState(writer);
            _orders.WriteState(writer);
            return writer.ComputeHash();
        }

        private SiteId SiteOf(StockpileId id)
        {
            Assert.True(_stockpiles.TryGet(id, out var stockpile));
            return stockpile.Site;
        }

        private CommandOutcome Send(CommandTicket ticket)
        {
            _queue.ApplyPending(++_applied);
            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }
    }

    private sealed class Water : IStockpileWater
    {
        public int Depth { get; set; }

        public int DepthMm(CellIndex cell) => Depth;
    }

    private sealed class NoObstacles : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => StockpileObstacle.None;
    }
}
