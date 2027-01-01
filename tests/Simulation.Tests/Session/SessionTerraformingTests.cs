using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>Terraforming mounted in the root (story montaje-020b), with the content of data/ and no doubles of it.
/// </summary>
public sealed class SessionTerraformingTests
{
    private const int Side = 32;
    private const int Ground = 100_000;
    private const int TargetLevel = Ground - 3_000;
    private const int R = 8;

    // Far from both closings of the day, and a whole number of nothing in particular.
    private const int MidDay = 101;

    // Enough to dig and to look at the water, and fewer than the R a sheet asked for takes.
    private const int StepsBeforeAnySheet = R - 1;
    private const int RiverRow = 4;

    // CA-MON020b-1
    [Fact]
    public void Build_GivesEveryCommandOfTerraformingAHandler()
    {
        var session = GameSession.Build(SessionFixture.Request());
        var variant = new LotVariant(0, [], default);
        var missing = new List<string>();

        void Sendable<TCommand>(TCommand command)
            where TCommand : struct
        {
            var error = Record.Exception(() => session.Commands.CheckSendable(CommandOrigin.System, in command));
            if (error is InvalidOperationException)
            {
                missing.Add(error.Message);
            }
        }

        Sendable(new ConfirmWorkOrderCommand([new TargetCell(Cell(3, 3), new Elevation(TargetLevel))]));
        Sendable(new ApplySegmentCommand(new SegmentId(1), 0, false));
        Sendable(new CancelWorkOrderCommand(new WorkOrderId(1)));
        Sendable(new ReserveEarthCommand([new SegmentId(1)]));
        Sendable(new ReleaseEndedOrderCommand(new WorkOrderId(1)));
        Sendable(new ReleaseStalledEarthCommand([new StalledSegment(new SegmentId(1), default)], 1));
        Sendable(new DemolishWallCommand(new WallId(1)));
        Sendable(new PlaceStockpileCommand([Cell(3, 3)]));
        Sendable(new PrepareStockpileCommand(new StockpileId(1)));
        Sendable(new StockpileReceiveCommand(new SiteId(1), new StockpileId(1), variant, 1));
        Sendable(new EmptyStockpileCommand(new StockpileId(1)));
        Sendable(new RetireStockpileCommand(new StockpileId(1)));

        Assert.Empty(missing);
    }

    // CA-MON020b-1: the check Build makes, on the registry of the game.
    [Theory]
    [InlineData("terraforming.confirm")]
    [InlineData("terraforming.apply_segment")]
    [InlineData("terraforming.demolish_wall")]
    [InlineData("terraforming.stockpile_receive")]
    public void RequireCodecs_WithoutThoseOfTerraforming_NamesTheCommand(string textId)
    {
        var types = GameSession.Build(SessionFixture.Request()).CommandTypes;

        var error = Assert.Throws<InvalidOperationException>(
            () => SessionCommands.RequireCodecs(types, new CommandCodecs(types)));

        Assert.Contains($"'{textId}'", error.Message, StringComparison.Ordinal);
    }

    // CA-MON020b-2: confirmed and sent in step 1, applied in phase 1 of step 2 and in the changes of that step.
    [Fact]
    public void AConfirmedCut_ChangesTheHeightInPhaseOneOfTheNextStep()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);

        SessionFixture.Run(session, 1);
        Assert.Equal(Ground, session.Terrain.Surface(Cell(16, 16)).Units);

        SessionFixture.Run(session, 1);
        Assert.Equal(TargetLevel, session.Terrain.Surface(Cell(16, 16)).Units);
        var changes = session.Terrain.ChangeRecorder.Changes;
        // Steps count from 1: this is the second, the one after that of the confirmation.
        Assert.Equal(2, changes.Step);
        Assert.Contains(Cell(16, 16), changes.ChangedCells.ToArray());
    }

    // CA-MON020b-3
    [Fact]
    public void Confirm_OfACut_EndsFinishedWithWhatWasDugInAnAutomaticStockpile()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);

        SessionFixture.Run(session, 10);

        var terraforming = session.Terraforming;
        Assert.True(terraforming.Orders.TryGetState(new WorkOrderId(1), out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.Equal(TargetLevel, session.Terrain.Surface(Cell(16, 16)).Units);
        var piles = terraforming.Stockpiles.Ids.Select(id => Pile(terraforming, id)).ToArray();
        Assert.NotEmpty(piles);
        Assert.All(piles, pile => Assert.True(pile.IsAutomatic));
        Assert.True(terraforming.Stockpiles.Ids.Sum(terraforming.Stockpiles.ContentOf) > 0);
        Assert.Empty(session.ConservationViolations);
    }

    // CA-MON020b-4: saved with the order confirmed and its cut not applied yet.
    [Fact]
    public void AnOrderHalfDone_SavedLoadedAndContinued_GivesTheSameHash()
    {
        var played = GameSession.Build(SessionFixture.Request());
        Confirm(played);
        SessionFixture.Run(played, 1);

        var loaded = Loaded(played, SessionFixture.Request());
        SessionFixture.Run(played, 10);
        SessionFixture.Run(loaded, 10);

        Assert.True(loaded.Terraforming.Orders.TryGetState(new WorkOrderId(1), out var state));
        Assert.Equal(WorkOrderState.Finished, state);
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-H013-1: the cells a full stockpile closes to walking are closed again after a load.
    [Fact]
    public void AFullStockpile_SavedAndLoaded_KeepsItsCellsClosedToWalking()
    {
        var played = WithAFullStockpile();
        var closed = PileCells(played);

        var loaded = Loaded(played, SessionFixture.Request());

        Assert.All(closed, cell => Assert.True(played.Terrain.Occupancy(cell).HasFlag(CellOccupancy.NoWalking)));
        Assert.All(closed, cell => Assert.True(loaded.Terrain.Occupancy(cell).HasFlag(CellOccupancy.NoWalking)));
    }

    // CA-H013-2: the closing is not hashed itself; what closes the cells, the content of the stockpile, is.
    [Fact]
    public void EmptyingAFullStockpile_ChangesTheHash()
    {
        var session = WithAFullStockpile();
        var before = session.World.ComputeHash().Total;
        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        var storage = new StorageSites(resources);
        var elsewhere = storage.Create();
        var full = session.Terraforming.Stockpiles.Ids.First(id => session.Terraforming.Stockpiles.ContentOf(id) > 0);
        foreach (var lot in session.Terraforming.Stockpiles.LotsOf(full).ToArray())
        {
            storage.Move(Pile(session.Terraforming, full).Site, elsewhere, lot.Variant, lot.Quantity);
        }

        Assert.Equal(0, session.Terraforming.Stockpiles.ContentOf(full));
        Assert.NotEqual(before, session.World.ComputeHash().Total);
    }

    // CA-H013-2, ADR-0008 (tests): the occupancy rebuilt on a load is the one the commands left, cell by cell.
    [Fact]
    public void TheOccupancyOfALoadedGame_IsThatOfThePlayedOne()
    {
        var played = WithAFullStockpile();

        var loaded = Loaded(played, SessionFixture.Request());

        Assert.Equal(OccupancyOf(played), OccupancyOf(loaded));
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON020b-4: every section of terraforming is in the hash.
    [Theory]
    [InlineData("world.terraforming.work_orders")]
    [InlineData("world.terraforming.stockpiles")]
    [InlineData("world.terraforming.outcrops")]
    [InlineData("world.terraforming.sheet_requests")]
    public void TheStatesOfTerraforming_AreInTheSave(string systemId)
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Contains(systemId, session.World.SavableStates().Select(state => state.SystemId));
    }

    // CA-MON020b-5
    [Fact]
    public void Outcrops_OfACreatedAndOfALoadedWorld_AreThoseOfGeneration()
    {
        var created = GameSession.Build(WithOutcrops());

        var loaded = Loaded(created, WithOutcrops());

        foreach (var session in new[] { created, loaded })
        {
            var outcrops = session.Terraforming.Outcrops;
            Assert.Equal(["outcrop-0", "outcrop-1"], outcrops.Ids);
            Assert.Equal(new Volume(5_000_000), outcrops.VolumeOf("outcrop-1"));
            Assert.Equal(new Elevation(Ground - 700), outcrops.BaseOf(Cell(20, 4)));
        }
    }

    // CA-MON020b-1: what is set aside in a stockpile that an order empties follows the content, for the same group.
    [Fact]
    public void Confirm_OverAStockpileWithAnAmountReservedForAGroup_CarriesItWithItsReservation()
    {
        const long Amount = 10;
        var session = GameSession.Build(SessionFixture.Request());
        Place(session, Cell(16, 16));
        Place(session, Cell(27, 27));
        SessionFixture.Run(session, 1);
        var system = session.Commands.SinkForSystem(SessionFixture.Creation);
        system.Emit(new PrepareStockpileCommand(new StockpileId(1)));
        system.Emit(new PrepareStockpileCommand(new StockpileId(2)));
        SessionFixture.Run(session, 1);

        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        var storage = new StorageSites(resources);
        var trodden = Pile(session.Terraforming, new StockpileId(1)).Site;
        var lot = Lot.Create(SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content), "stone", Amount);
        var group = new CommitGroupId(7);
        storage.Enter(trodden, lot);
        storage.Commit(trodden, lot.Variant, group, Amount);
        storage.Reserve(trodden, lot.Variant, Amount, group);

        Confirm(session);
        var error = Record.Exception(() => SessionFixture.Run(session, 12));

        Assert.Null(error);
        Assert.False(storage.Exists(trodden));
        var holder = Assert.Single(resources.Sites.Ids, site => resources.Sites.ReservedAt(site, lot.Variant) > 0);
        Assert.Equal(Amount, resources.Sites.ReservedAt(holder, lot.Variant));
        Assert.Equal(Amount, resources.Sites.HoldAt(holder, lot.Variant).TakenFrom(group));
    }

    // CA-MON020b-6
    [Fact]
    public void RoadFootprints_AreThoseOfTheRoadsOfTheRoot()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Same(session.Roads.Footprints, session.RoadFootprints.Target);
    }

    // CA-MON020b-6: the automatic stockpile keeps off the roads of the reader put in afterwards.
    [Fact]
    public void RoadFootprints_Replaced_AreWhatTerraformingReads()
    {
        var free = GameSession.Build(SessionFixture.Request());
        Confirm(free);
        SessionFixture.Run(free, 10);
        var taken = PileCells(free);
        Assert.NotEmpty(taken);

        var session = GameSession.Build(SessionFixture.Request());
        session.RoadFootprints.Target = new Roads(taken);
        Confirm(session);
        SessionFixture.Run(session, 10);

        Assert.NotEmpty(PileCells(session));
        Assert.Empty(PileCells(session).Intersect(taken));
    }

    // CA-MON020b-7
    [Fact]
    public void RoadWorkOrders_AreThoseOfTheOrdersOfTheGame()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);
        SessionFixture.Run(session, 1);

        Assert.True(session.Terraforming.RoadWorkOrders.TryGetState(new WorkOrderId(1), out var state));
        Assert.Equal(WorkOrderState.ConfirmedNotStarted, state);
    }

    // CA-MON020b-8
    [Fact]
    public void Sheet_WithoutStockpiles_IsNotAskedForDuringTheDay()
    {
        var water = new FloodedSolver { FloodsFrom = 0 };
        var session = GameSession.Build(water.Request());

        SessionFixture.Run(session, MidDay);

        Assert.Empty(water.SheetsAskedAt);
    }

    // CA-MON020b-8
    [Fact]
    public void Sheet_WithAStockpileInADryChunk_IsNotAskedForDuringTheDay()
    {
        var water = new FloodedSolver { FloodsFrom = 0 };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(28, 28));

        SessionFixture.Run(session, MidDay);

        Assert.Empty(water.SheetsAskedAt);
    }

    // CA-MON020b-8: the request follows water.publish of the step that sees the water, so the next 2c serves it.
    [Fact]
    public void Sheet_WithAStockpileInAWetChunk_IsAskedForInThatStep()
    {
        var water = new FloodedSolver { FloodsFrom = MidDay };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(4, 4));

        SessionFixture.Run(session, MidDay + R);
        Assert.Empty(water.SheetsAskedAt);

        SessionFixture.Run(session, 2);
        Assert.Equal([MidDay + R + 1], water.SheetsAskedAt);
    }

    // CA-MON020b-8
    [Fact]
    public void AFloodOverAStockpile_IsSeenWithinTwoDelaysAndAStep()
    {
        var water = new FloodedSolver { FloodsFrom = MidDay };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(4, 4));

        SessionFixture.Run(session, MidDay);
        Assert.False(Pile(session.Terraforming, new StockpileId(1)).IsWet);

        // Up to and including the step MidDay + 2R + 1.
        SessionFixture.Run(session, (2 * R) + 1);
        Assert.True(Pile(session.Terraforming, new StockpileId(1)).IsWet);
    }

    // CA-H052-1: the works stop at their own depth, 50 mm and 20 mm of hysteresis, and not at the one water is seen at.
    [Theory]
    [InlineData(69, false)]
    [InlineData(70, true)]
    public void AStockpile_GoesUnderWaterAtTheDepthOfTheWorks(int depthMm, bool isWet)
    {
        var water = new FloodedSolver { DepthMmAt = _ => depthMm };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(4, 4));

        SessionFixture.Run(session, MidDay);

        Assert.NotEmpty(water.SheetsAskedAt);
        Assert.Equal(isWet, Pile(session.Terraforming, new StockpileId(1)).IsWet);
    }

    // CA-H052-2: what is ordered in the river in spring is done when it falls to the 35 mm of summer, still seen as
    // water. At 50 mm it goes on waiting.
    [Theory]
    [InlineData(50, true)]
    [InlineData(49, false)]
    [InlineData(35, false)]
    public void ACutAndAStockpileOfSpring_WaitUntilTheRiverFallsBelowTheDepthOfTheWorks(int summerMm, bool isWaiting)
    {
        const int SpringMm = 140;
        var water = new FloodedSolver { DepthMmAt = step => step < 2 * MidDay ? SpringMm : summerMm };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(4, 4));
        SessionFixture.Run(session, MidDay);
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(FloodedSolver.OtherWetCell, new Elevation(TargetLevel))]));
        SessionFixture.Run(session, MidDay - 1);
        Assert.Equal(Ground, session.Terrain.Surface(FloodedSolver.OtherWetCell).Units);
        Assert.True(Pile(session.Terraforming, new StockpileId(1)).IsWet);

        SessionFixture.Run(session, MidDay);

        var expected = isWaiting ? Ground : TargetLevel;
        Assert.Equal(expected, session.Terrain.Surface(FloodedSolver.OtherWetCell).Units);
        Assert.Equal(isWaiting, Pile(session.Terraforming, new StockpileId(1)).IsWet);
    }

    // CA-H054-1: an automatic stockpile keeps off what is seen as water, the 35 mm of the river in summer too, though
    // the works would not stop there. The wet cell is the nearest one to the cut, by the lower cell.
    [Theory]
    [InlineData(19, 10, 10)]
    [InlineData(20, 9, 11)]
    [InlineData(35, 9, 11)]
    public void AnAutomaticStockpile_IsNotBornWhereWaterIsSeen(int depthMm, int x, int z)
    {
        var water = new FloodedSolver { DepthMmAt = _ => depthMm };
        var session = GameSession.Build(water.Request());

        // Not prepared, so it receives nothing: it is there for the sheet to be asked for.
        Place(session, Cell(4, 4));
        SessionFixture.Run(session, MidDay);
        Assert.NotEmpty(water.SheetsAskedAt);
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(Cell(10, 11), new Elevation(TargetLevel))]));

        SessionFixture.Run(session, 10);

        var stockpiles = session.Terraforming.Stockpiles;
        var made = Assert.Single(stockpiles.Ids, id => Pile(session.Terraforming, id).IsAutomatic);
        Assert.Equal([Cell(x, z)], Pile(session.Terraforming, made).Cells);
    }

    // CA-H055-2: before the first sheet of the day arrives, the river the game starts with counts already. The nearest
    // cell to the cut, by the lower cell, is in the channel.
    [Fact]
    public void OnTheFirstDay_AnAutomaticStockpileIsNotBornInTheSettledRiver()
    {
        var session = WithASettledRiver();
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(Cell(10, RiverRow + 1), new Elevation(TargetLevel))]));

        SessionFixture.Run(session, StepsBeforeAnySheet);

        Assert.Equal([Cell(9, RiverRow + 1)], PileCells(session));
    }

    // CA-H055-3: the batters of the dry banks are other segments, and go on.
    [Fact]
    public void OnTheFirstDay_ACutUnderTheSettledRiverWaitsUnderWater()
    {
        var session = WithASettledRiver();
        var bed = session.Terrain.Surface(Cell(16, RiverRow));
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(Cell(16, RiverRow), new Elevation(bed.Units - 3_000))]));

        SessionFixture.Run(session, StepsBeforeAnySheet);

        Assert.Equal(SegmentState.Underwater, SegmentAt(session, Cell(16, RiverRow)).State);
        Assert.Equal(bed, session.Terrain.Surface(Cell(16, RiverRow)));
    }

    // CA-H055-3
    [Fact]
    public void OnTheFirstDay_AStockpilePlacedInTheSettledRiverIsWet()
    {
        var session = WithASettledRiver();
        Place(session, Cell(16, RiverRow));

        SessionFixture.Run(session, StepsBeforeAnySheet);

        Assert.True(Pile(session.Terraforming, new StockpileId(1)).IsWet);
    }

    // CA-H055-4: saved before the first sheet asked for arrives, so what the works see is the one of the start.
    [Fact]
    public void ASettledGame_SavedLoadedAndContinued_KeepsItsFirstSheetAndTheHash()
    {
        var played = WithASettledRiver();

        var loaded = Loaded(played, WithARiver());

        var sheet = Assert.IsType<WaterSheet>(loaded.Water.Publication.Sheet);
        Assert.Equal(0, sheet.Step);
        Assert.Equal(played.Water.Publication.Sheet!.Water.ToArray(), sheet.Water.ToArray());
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
        SessionFixture.Run(played, StepsBeforeAnySheet);
        SessionFixture.Run(loaded, StepsBeforeAnySheet);
        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON020b-8: the photo of the day close must not be held back by a sheet asked for a stockpile, whatever
    // the step the water came at.
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    public void Sheet_AskedForAStockpile_LeavesThePhotoOfEachDayCloseInItsStep(int phase)
    {
        var water = new FloodedSolver { FloodsFrom = MidDay + phase };
        var session = GameSession.Build(water.Request());
        Place(session, Cell(4, 4));
        var closings = Enumerable.Range(1, 2 * 1_440)
            .Where(step => session.Calendar.DateAt(step).SecondOfDay == 0)
            .ToArray();

        // Past the deferred evaluation of the second close, which throws without its photo.
        SessionFixture.Run(session, closings[1] + R + 2);

        Assert.Equal(closings[1] + R + 2, session.World.StepCount);
        Assert.All(closings[..2], closing => Assert.Contains(closing, water.SheetsAskedAt));
    }

    // CA-MON020b-8
    [Fact]
    public void SavedBetweenTheRequestAndTheArrival_LoadedAndContinued_GivesTheSameHash()
    {
        var water = new FloodedSolver { FloodsFrom = MidDay };
        var played = GameSession.Build(water.Request());
        Place(played, Cell(4, 4));
        SessionFixture.Run(played, MidDay + R + 3);
        Assert.NotEmpty(water.SheetsAskedAt);

        var loaded = Loaded(played, new FloodedSolver { FloodsFrom = MidDay }.Request());
        SessionFixture.Run(played, 3 * R);
        SessionFixture.Run(loaded, 3 * R);

        Assert.Equal(played.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // Story 044 (M1 of its review): the line of Handle that hands the outcrops to the handler is the only thing that
    // makes a cut of a real game lower their volume; the handler alone cannot tell it was left out.
    [Fact]
    public void AConfirmedCutOfRock_OnAnOutcropOfTheGame_LowersItsLiveVolume()
    {
        const long initial = 100_000_000;
        const long perUnit = 400;
        var session = GameSession.Build(WithRockAndAnOutcropAt(Cell(16, 16), Ground - 10_000, initial));
        Confirm(session);

        SessionFixture.Run(session, 3);

        Assert.Equal(TargetLevel, session.Terrain.Surface(Cell(16, 16)).Units);
        var cutUnits = Ground - TargetLevel;
        Assert.Equal(new Volume(initial - (cutUnits * perUnit)), session.Terraforming.Outcrops.VolumeOf("outcrop-0"));
    }

    private static SessionRequest WithRockAndAnOutcropAt(CellIndex cell, int baseUnits, long cubicCentimetres)
    {
        var request = SessionFixture.Request();
        var rock = Enumerable.Repeat((byte)1, Side * Side).ToArray();
        return request with
        {
            Terrain = request.Terrain with
            {
                SubstrateIds = ["silt", "rock"],
                TopLayerSubstrate = rock,
                BottomSubstrate = rock,
                Outcrops = [Outcrop("outcrop-0", cell, baseUnits, cubicCentimetres)],
            },
        };
    }

    private static Segment SegmentAt(GameSession session, CellIndex cell)
    {
        var segments = session.Terraforming.Orders.Segments;
        var id = Assert.Single(segments.All(), id => segments.CellsOf(id).ToArray().Any(target => target.Cell == cell));
        Assert.True(segments.TryGet(id, out var segment));
        return segment;
    }

    private static GameSession WithASettledRiver()
    {
        var session = GameSession.Build(WithARiver());
        session.SettleWater();
        return session;
    }

    // A channel across the map, half a metre deep but for its two ends: settled, it is full and still.
    private static SessionRequest WithARiver()
    {
        const int Depth = 5_000;
        var request = SessionFixture.Request();
        var channel = Enumerable.Range(0, Side).Select(x => Cell(x, RiverRow)).ToArray();
        var surface = request.Terrain.Surface.ToArray();
        foreach (var cell in channel[1..^1])
        {
            surface[cell.Value] -= Depth;
        }

        return request with
        {
            Terrain = request.Terrain with
            {
                Surface = surface,
                BottomTop = surface,
                StaticWater = new InitialStaticWater
                {
                    Channel = channel,
                    Entries = [channel[0]],
                    Exits = [channel[^1]],
                },
            },
        };
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static void Confirm(GameSession session) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(Cell(16, 16), new Elevation(TargetLevel))]));

    private static void Place(GameSession session, CellIndex cell) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new PlaceStockpileCommand([cell]));

    private static Stockpile Pile(SessionTerraforming terraforming, StockpileId id)
    {
        Assert.True(terraforming.Stockpiles.TryGet(id, out var stockpile));
        return stockpile;
    }

    // The cut of Confirm leaves what it dug in automatic stockpiles (CA-MON020b-3).
    private static GameSession WithAFullStockpile()
    {
        var session = GameSession.Build(SessionFixture.Request());
        Confirm(session);
        SessionFixture.Run(session, 10);
        Assert.True(session.Terraforming.Stockpiles.Ids.Sum(session.Terraforming.Stockpiles.ContentOf) > 0);
        return session;
    }

    private static CellOccupancy[] OccupancyOf(GameSession session) =>
        [.. Enumerable.Range(0, session.Terrain.Shape.CellCount).Select(cell => session.Terrain.Occupancy(new(cell)))];

    private static CellIndex[] PileCells(GameSession session) =>
        [.. session.Terraforming.Stockpiles.Ids.SelectMany(id => Pile(session.Terraforming, id).Cells)];

    private static SessionRequest WithOutcrops()
    {
        var request = SessionFixture.Request();
        return request with
        {
            Terrain = request.Terrain with
            {
                Outcrops =
                [
                    Outcrop("outcrop-0", Cell(10, 4), Ground - 500, 3_000_000),
                    Outcrop("outcrop-1", Cell(20, 4), Ground - 700, 5_000_000),
                ],
            },
        };
    }

    private static InitialOutcrop Outcrop(string id, CellIndex cell, int baseUnits, long cubicCentimetres) =>
        new(id, [new InitialOutcropCell(cell, baseUnits)], new Volume(cubicCentimetres));

    private static GameSession Loaded(GameSession played, SessionRequest request)
    {
        var sections = played.Saves.RequestSave(SaveMode.Frozen).Sections!;
        var loaded = GameSession.Build(request with
        {
            LoadsASave = true,
            CompletedSteps = played.World.StepCount,
        });
        SaveCoordinator.Restore(sections, loaded.World, new SameContent());
        return loaded;
    }

    private sealed class SameContent : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds)
        {
            var resources = SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content);
            return table == "resources"
                ? [.. savedTextIds.Select(resources.IdOf)]
                : [.. Enumerable.Range(0, savedTextIds.Count)];
        }
    }

    private sealed class Roads(IReadOnlyCollection<CellIndex> cells) : IRoadFootprintReader
    {
        public IReadOnlyList<RoadSegmentFootprint> At(CellIndex cell) => cells.Contains(cell)
            ? [new RoadSegmentFootprint(1, new RoadGroupId(1), RoadSegmentStatus.Built, [cell], [cell], [], [])]
            : [];
    }

    /// <summary>The dry twin, which from a step on reports water in the first chunk and hands over sheets with it.
    /// </summary>
    private sealed class FloodedSolver
    {
        // A sheet counts 40 units to the millimetre over a cell of 2 x 2 m.
        private const int WaterUnitsPerMm = 40;

        /// <summary>In the chunk of the first one, and out of its reach.</summary>
        public static CellIndex OtherWetCell { get; } = Cell(10, 10);

        public Func<long, int> DepthMmAt { get; init; } = _ => 500;

        public long FloodsFrom { get; init; }

        public List<int> SheetsAskedAt { get; } = [];

        public SessionRequest Request()
        {
            var request = SessionFixture.Request();
            return request with
            {
                Ports = request.Ports with
                {
                    WaterSolver = (shape, bed, parameters) =>
                        new Solver(this, DryRiverSolver.Make(shape, bed, parameters), shape),
                },
            };
        }

        private WaterChunkSummary Wet(WaterChunkSummary summary, GridShape shape)
        {
            var chunks = Enumerable.Range(0, summary.ChunkCount)
                .Select(chunk => summary.At(new TerrainChunk(chunk)))
                .ToArray();
            if (summary.Step >= FloodsFrom)
            {
                var first = shape.ChunkOf(Cell(4, 4)).Value;
                chunks[first] = chunks[first] with { WetCells = 1 };
            }

            return new WaterChunkSummary(summary.Step, chunks);
        }

        private WaterSheet Wet(WaterSheet sheet, GridShape shape)
        {
            if (sheet.Step < FloodsFrom)
            {
                return sheet;
            }

            var water = new int[shape.CellCount];
            water[Cell(4, 4).Value] = DepthMmAt(sheet.Step) * WaterUnitsPerMm;
            water[OtherWetCell.Value] = water[Cell(4, 4).Value];
            return sheet with { Water = water };
        }

        private sealed class Solver(FloodedSolver owner, IWaterSolver inner, GridShape shape) : IWaterSolver
        {
            public void Load(WaterState state) => inner.Load(state);

            public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
                inner.BeginStep(worldStep, input, substeps);

            public int Advance(int maxSubsteps) => inner.Advance(maxSubsteps);

            public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary)
            {
                var taken = inner.TryTakeSummary(worldStep, out summary);
                if (taken)
                {
                    summary = owner.Wet(summary, shape);
                }

                return taken;
            }

            public WaterChunkSummary WaitSummary(long worldStep) => owner.Wet(inner.WaitSummary(worldStep), shape);

            public void RequestSheet(long worldStep)
            {
                owner.SheetsAskedAt.Add((int)worldStep);
                inner.RequestSheet(worldStep);
            }

            public bool TryTakeSheet(out WaterSheet sheet)
            {
                var taken = inner.TryTakeSheet(out sheet);
                if (taken)
                {
                    sheet = owner.Wet(sheet, shape);
                }

                return taken;
            }

            public WaterSheet WaitSheet(long worldStep) => owner.Wet(inner.WaitSheet(worldStep), shape);

            public WaterState ExportState() => inner.ExportState();

            public void Dispose() => inner.Dispose();
        }
    }
}
