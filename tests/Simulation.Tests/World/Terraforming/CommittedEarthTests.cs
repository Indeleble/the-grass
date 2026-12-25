using System;
using System.Collections.Generic;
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

// The earth a finished cut keeps for the fills of its own order (terraforming, rules 4 and 5).
public class CommittedEarthTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte Silt = 0;
    private const byte Gravel = 1;
    private const long CubicMetre = 1_000_000;
    private const int StallDays = 5;
    private const long DayMs = 86_400_000;

    // Five cells of 2 x 2 m: 2.5 m of them are 50 cubic metres, and 3 m are 60.
    private const int Deep = 5 * Metre / 2;
    private const int Deeper = 3 * Metre;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly string[] SubstrateIds = ["silt", "gravel"];

    // CA-H045-2: a reservation that names earth the cut does not keep is a broken invariant, said by name.
    [Fact]
    public void Take_OfEarthTheCutDoesNotKeep_FailsWithANamedError()
    {
        var orders = new WorkOrders(new WorkOrderSaveContent(SurplusDoubles.Catalogue, SubstrateIds, []));
        var order = orders.Create(
        [
            new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(Cell(1, 1), new Elevation(Ground - 1))]),
        ]);
        var cut = orders.Segments.Of(order)[0];
        var variant = Lot.Create(
            SurplusDoubles.Catalogue, "earth", 400, [("substrate", "silt"), ("soil", "with")]).Variant;
        orders.Segments.Keep(cut, [new EarthSource(new SiteId(1), variant, 400, cut)]);
        var reservation = new EarthReservation([], [new EarthSource(new SiteId(2), variant, 400, cut)]);

        var failure = Assert.Throws<InvalidOperationException>(() => CommittedEarth.Take(orders.Segments, reservation));

        Assert.Contains("keeps no earth", failure.Message, StringComparison.Ordinal);
    }

    // R3: a record with less than what is taken is the same broken invariant, and nothing is left half done.
    [Fact]
    public void Take_MoreThanTheCutKeeps_FailsWithANamedErrorAndKeepsTheRecords()
    {
        var orders = new WorkOrders(new WorkOrderSaveContent(SurplusDoubles.Catalogue, SubstrateIds, []));
        var order = orders.Create(
        [
            new SegmentDefinition(SegmentTask.Cut, new Duration(1), [new TargetCell(Cell(1, 1), new Elevation(Ground - 1))]),
        ]);
        var cut = orders.Segments.Of(order)[0];
        var variant = Lot.Create(
            SurplusDoubles.Catalogue, "earth", 400, [("substrate", "silt"), ("soil", "with")]).Variant;
        var site = new SiteId(1);
        orders.Segments.Keep(cut, [new EarthSource(site, variant, 400, cut)]);
        var reservation = new EarthReservation(
            [], [new EarthSource(site, variant, 100, cut), new EarthSource(site, variant, 400, cut)]);

        var failure = Assert.Throws<InvalidOperationException>(() => CommittedEarth.Take(orders.Segments, reservation));

        Assert.Contains("keeps less", failure.Message, StringComparison.Ordinal);
        Assert.Equal(400, Assert.Single(orders.Segments.CommittedOf(cut)).Quantity);
    }

    // CA-70a
    [Fact]
    public void Cut_CommitsWhatTheFillsAskInTheNearestStockpileAndNobodyElseMayReserveIt()
    {
        var game = new Game();
        var other = game.Order(Fill(Deep, Row(40, 40)));
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)));

        game.Apply(order.Segment(0));
        game.Reserve(other.Segment(0));

        Assert.Equal(50 * CubicMetre, game.Content(stockpile));
        Assert.Equal(50 * CubicMetre, game.Committed(stockpile, order));
        Assert.Equal(0, game.Free(stockpile));
        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(other.Segment(0)));
    }

    // CA-58
    [Theory]
    [InlineData(Deep, 0L)]
    [InlineData(Deeper, 10 * CubicMetre)]
    public void Reserve_TheOrderTakesItsWholeFillAndTheOtherGetsNothingOfIt(int depth, long surplus)
    {
        var game = new Game();
        var other = game.Order(Fill(Deep, Row(40, 40)));
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(depth, Row(15, 10)), Fill(Deep, Row(15, 20)));

        game.Apply(order.Segment(0));

        Assert.Equal(surplus, game.Free(stockpile));

        game.Reserve(other.Segment(0), order.Segment(1));

        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(other.Segment(0)));
        Assert.Equal(SegmentState.Pending, game.StateOf(order.Segment(1)));
        Assert.Equal(50 * CubicMetre, game.Reserved(stockpile));
        Assert.Equal(0, game.Committed(stockpile, order));
        Assert.Equal(surplus, game.Free(stockpile));
    }

    // CA-45
    [Fact]
    public void Reserve_TakesTheEarthOfItsCutsBeforeThatOfANearerStockpile()
    {
        var game = new Game();
        var near = game.Stockpile(Cell(20, 24));
        var byTheCut = game.Stockpile(Cell(25, 5));
        game.Put(near, "silt", soil: true, 40 * CubicMetre);
        game.Put(near, "gravel", soil: false, 60 * CubicMetre);
        var order = game.Order(Cut(Deep, Row(15, 5)), Fill(Deep, Row(15, 24)));
        game.Apply(order.Segment(0));

        game.Reserve(order.Segment(1));

        Assert.Equal((0L, 50 * CubicMetre), (game.Reserved(near), game.Reserved(byTheCut)));
        Assert.All(game.SourcesOf(order.Segment(1)), source => Assert.Equal(order.Segment(0), source.Cut));
    }

    // CA-93n
    [Fact]
    public void Reserve_CommittedEarthUnderWater_WaitsUntilTheStockpileDries()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)));
        game.Apply(order.Segment(0));
        game.Soak(stockpile, 300);

        game.Reserve(order.Segment(1));

        Assert.Equal(SegmentState.WaitingForEarth, game.StateOf(order.Segment(1)));
        Assert.Equal((50 * CubicMetre, 0L), (game.Committed(stockpile, order), game.Reserved(stockpile)));

        game.Soak(stockpile, 0);
        game.Reserve(order.Segment(1));

        Assert.Equal(SegmentState.Pending, game.StateOf(order.Segment(1)));
        Assert.Equal((0L, 50 * CubicMetre), (game.Committed(stockpile, order), game.Reserved(stockpile)));
    }

    // Rule 4: free once no fill is left without its reservation.
    [Fact]
    public void Reserve_TheLastFill_FreesWhatItDidNotTake()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var free = game.Stockpile(Cell(20, 24));
        game.Put(free, "gravel", soil: false, 100 * CubicMetre);
        var order = game.Order(
            Cut(Metre / 2, [.. Row(10, 10), .. Row(10, 11), .. Row(10, 12)]), Fill(Deep, Row(15, 20)));
        game.Apply(order.Segment(0));
        Assert.Equal(30 * CubicMetre, game.Committed(stockpile, order));

        game.Reserve(order.Segment(1));

        Assert.Equal((0L, 10 * CubicMetre), (game.Committed(stockpile, order), game.Free(stockpile)));
        Assert.Equal(20 * CubicMetre, game.Reserved(stockpile));
        Assert.Equal(30 * CubicMetre, game.Reserved(free));
    }

    [Fact]
    public void Apply_AFillWithoutReservation_FreesWhatWasKeptForIt()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)));
        game.Apply(order.Segment(0));

        game.Apply(order.Segment(1));

        Assert.Equal((0L, 50 * CubicMetre), (game.Committed(stockpile, order), game.Free(stockpile)));
    }

    // CA-70b
    [Theory]
    [InlineData(StallDays * DayMs, 50 * CubicMetre)]
    [InlineData((StallDays * DayMs) + 1, 0L)]
    public void Release_AfterMoreThanTheStallDays_FreesTheCommittedEarth(long stalledMs, long committed)
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)));
        game.Apply(order.Segment(0));

        game.Release(Stalled(order.Segment(1), stalledMs));

        Assert.Equal(committed, game.Committed(stockpile, order));
        Assert.Equal(50 * CubicMetre - committed, game.Free(stockpile));
    }

    // CA-70b
    [Fact]
    public void Release_WhileACutOfTheOrderIsPending_KeepsTheEarth()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deeper, Row(15, 20)), Cut(Deep, Row(15, 30)));
        game.Apply(order.Segment(0));

        game.Release(Stalled(order.Segment(1), 30 * DayMs));

        Assert.Equal(50 * CubicMetre, game.Committed(stockpile, order));
    }

    [Fact]
    public void Release_WithAFillOfTheOrderThatIsNotStalled_KeepsTheEarth()
    {
        var game = new Game();
        var stockpile = game.Stockpile(Cell(25, 10));
        var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)), Fill(Deep, Row(15, 30)));
        game.Apply(order.Segment(0));

        game.Release(Stalled(order.Segment(1), 30 * DayMs));

        Assert.Equal(50 * CubicMetre, game.Committed(stockpile, order));
    }

    [Fact]
    public void Release_ASegmentThatDoesNotAwaitEarth_IsRejected()
    {
        var game = new Game();
        var order = game.Order(Cut(Deep, Row(15, 10)));

        var outcome = game.Release(Stalled(order.Segment(0), 30 * DayMs));

        Assert.False(outcome.Applied);
        Assert.Equal(SegmentRejections.NotPending, outcome.Reason);
    }

    [Fact]
    public void Commitment_IsPartOfTheHashOfTheOrders()
    {
        static ulong Play(bool nearFirst)
        {
            var game = new Game();
            CellIndex[] cells = nearFirst ? [Cell(25, 10), Cell(50, 50)] : [Cell(50, 50), Cell(25, 10)];
            foreach (var cell in cells)
            {
                game.Stockpile(cell);
            }

            var order = game.Order(Cut(Deep, Row(15, 10)), Fill(Deep, Row(15, 20)));
            game.Apply(order.Segment(0));
            return game.OrdersHash();
        }

        Assert.Equal(Play(nearFirst: true), Play(nearFirst: true));
        Assert.NotEqual(Play(nearFirst: true), Play(nearFirst: false));
    }

    [Fact]
    public void Register_DeclaresTheReleaseAsASystemCommand()
    {
        var types = new CommandTypeRegistry();

        ReleaseStalledEarth.Register(types);

        var declaration = types.Get("terraforming.release_stalled_earth").Declaration;
        Assert.Equal(ApplyStage.General, declaration.Stage);
        Assert.Equal([CommandOrigin.System], declaration.Origins);
    }

    [Fact]
    public void Codec_WritesAndReadsBackTheRelease()
    {
        var codecs = Codecs();
        var command = new ReleaseStalledEarthCommand(
            [new StalledSegment(new SegmentId(7), new Duration(9)), new StalledSegment(new SegmentId(3), default)],
            StallDays);
        var writer = new CanonicalWriter();

        codecs.Write(in command, writer);
        var read = (ReleaseStalledEarthCommand)codecs.Read(new CanonicalReader(writer.WrittenBytes.ToArray()));

        Assert.Equal(command.Stalled.ToArray(), read.Stalled.ToArray());
        Assert.Equal(StallDays, read.StallAlertDays);
    }

    [Theory]
    [InlineData(0, 1L, 0L)]
    [InlineData(1, 0L, 0L)]
    [InlineData(1, 1L, -1L)]
    public void Codec_WhatCannotBeARelease_IsInvalidData(int count, long segment, long stalledMs)
    {
        var writer = new CanonicalWriter();
        writer.Write("terraforming.release_stalled_earth");
        writer.Write(1);
        writer.Write(StallDays);
        writer.Write(count);
        writer.Write(segment);
        writer.Write(stalledMs);

        Assert.Throws<InvalidDataException>(
            () => Codecs().Read(new CanonicalReader(writer.WrittenBytes.ToArray())));
    }

    private static CommandCodecs Codecs()
    {
        var types = new CommandTypeRegistry();
        ReleaseStalledEarth.Register(types);
        var codecs = new CommandCodecs(types);
        ReleaseStalledEarthCodec.AddTo(codecs);
        return codecs;
    }

    private static StalledSegment Stalled(SegmentId segment, long milliseconds) =>
        new(segment, new Duration(milliseconds));

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] Row(int x, int z) => [.. Enumerable.Range(0, 5).Select(i => Cell(x + i, z))];

    private static (SegmentTask Task, int Rise, CellIndex[] Cells) Cut(int depth, CellIndex[] cells) =>
        (SegmentTask.Cut, -depth, cells);

    private static (SegmentTask Task, int Rise, CellIndex[] Cells) Fill(int thickness, CellIndex[] cells) =>
        (SegmentTask.Fill, thickness, cells);

    private sealed record Order(WorkOrderId Id, IReadOnlyList<SegmentId> Segments)
    {
        public SegmentId Segment(int at) => Segments[at];
    }

    private sealed class Game
    {
        private const string Works = "works";

        private static readonly IReadOnlyList<Substrate> Substrates = [Soil(), Soil()];

        private readonly ConservationAudit _audit = new(SurplusDoubles.Catalogue);
        private readonly ResourceState _resources;
        private readonly StorageSites _storage;
        private readonly Stockpiles _stockpiles;
        private readonly WorkOrders _orders = new(new WorkOrderSaveContent(
            SurplusDoubles.Catalogue,
            CommittedEarthTests.SubstrateIds,
            [.. TerraformingSamples.Parameters.WallMaterials.Select(material => material.ResourceId)]));
        private readonly CommandQueue _queue;
        private readonly Water _water = new();
        private long _applied;

        public Game()
        {
            var surface = Enumerable.Repeat(Ground, Side * Side).ToArray();
            var terrain = new TerrainGrid(new InitialTerrain
            {
                Shape = Shape,
                SubstrateIds = CommittedEarthTests.SubstrateIds,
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
            var placement = new StockpilePlacement(terrain, new NoObstacles(), _orders, _stockpiles);
            var materials = new ExcavatedMaterials(
                SurplusDoubles.Catalogue, Substrates, CommittedEarthTests.SubstrateIds, new SurplusDoubles.FixedSoil());
            var reservations = new EarthReservations(
                _stockpiles, placement, materials, TerraformingSamples.Parameters);
            var surplus = SurplusDoubles.Surplus(
                terrain, _orders, _stockpiles, CommittedEarthTests.SubstrateIds, Substrates, Side);

            var types = new CommandTypeRegistry();
            ReserveEarth.Register(types);
            ReleaseStalledEarth.Register(types);
            ApplySegment.Register(types);
            _queue = new CommandQueue(types, new EmitterTable([Works], []));
            _queue.RegisterHandler(new ReserveEarthHandler(terrain, _orders, reservations, _storage));
            _queue.RegisterHandler(new ReleaseStalledEarthHandler(
                _orders, _storage, materials, TerraformingSamples.Parameters));
            _queue.RegisterHandler(new ApplySegmentHandler(
                terrain, new TerrainEditor(terrain), _orders, surplus, _storage, TerraformingSamples.Parameters));
        }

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
                [("substrate", substrate), ("soil", soil ? "with" : "without")],
                soil
                    ?
                    [
                        ("organic_matter_pct", SurplusDoubles.FixedSoil.OrganicMatter),
                        ("ph", SurplusDoubles.FixedSoil.Ph),
                    ]
                    : []));

        public void Soak(StockpileId id, int depthMm)
        {
            _water.Depth = depthMm;
            _stockpiles.EvaluateWater(id, _water);
        }

        public Order Order(params (SegmentTask Task, int Rise, CellIndex[] Cells)[] segments)
        {
            var id = _orders.Create(
                [.. segments.Select(segment => new SegmentDefinition(
                    segment.Task,
                    new Duration(1),
                    [.. segment.Cells.Select(cell => new TargetCell(cell, new Elevation(Ground + segment.Rise)))]))]);
            return new Order(id, _orders.Segments.Of(id).ToArray());
        }

        public void Apply(SegmentId segment) => Assert.True(Send(
            _queue.SinkForSystem(Works).Emit(new ApplySegmentCommand(segment, Silt, HasSoil: false))).Applied);

        public void Reserve(params SegmentId[] segments) =>
            Send(_queue.SinkForSystem(Works).Emit(new ReserveEarthCommand([.. segments])));

        // The double of the works: they say what is stopped and for how long.
        public CommandOutcome Release(params StalledSegment[] stalled) => Send(
            _queue.SinkForSystem(Works).Emit(new ReleaseStalledEarthCommand([.. stalled], StallDays)));

        public SegmentState StateOf(SegmentId id)
        {
            Assert.True(_orders.Segments.TryGet(id, out var segment));
            return segment.State;
        }

        public IEnumerable<EarthSource> SourcesOf(SegmentId id) => _orders.Segments.ReservationOf(id)!.Value.Sources;

        public long Content(StockpileId id) => _stockpiles.ContentOf(id);

        public long Reserved(StockpileId id) => _stockpiles.LotsOf(id)
            .Sum(lot => _resources.Sites.ReservedAt(SiteOf(id), lot.Variant));

        public long Committed(StockpileId id, Order order) => _stockpiles.LotsOf(id)
            .Sum(lot => _resources.Sites.CommittedAt(SiteOf(id), lot.Variant, new CommitGroupId(order.Id.Value)));

        public long Free(StockpileId id) => _stockpiles.LotsOf(id)
            .Sum(lot => _storage.FreeAt(SiteOf(id), lot.Variant));

        public ulong OrdersHash()
        {
            Assert.Empty(_audit.Check(_resources.Sites));
            var writer = new CanonicalWriter();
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
