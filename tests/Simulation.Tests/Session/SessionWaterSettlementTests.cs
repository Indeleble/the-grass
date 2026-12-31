using System;
using System.IO;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The valley of valle-1, generated once, and a game on it settled once.</summary>
public sealed class SettledValley
{
    public const string Seed = "valle-1";

    public SettledValley()
    {
        Valley = SessionValley.Generate(
            new ValleyRequest(
                SessionFixture.Content, Seed, MapTestData.Base.River.MapSizeM, GameSession.ValidatePurposes()),
            progress: null,
            CancellationToken.None);
        Session = GameSession.Build(Request());
        WaterBefore = WaterOf(Session);
        BedBefore = BedOf(Session);
        var lists = Valley.Terrain.StaticWater;
        ListsBefore =
        [
            [.. lists.Channel], [.. lists.Wadis], [.. lists.Meanders], [.. lists.Pond], [.. lists.Entries],
            [.. lists.Exits],
        ];
        Session.SettleWater();
    }

    public SessionValley Valley { get; }

    internal GameSession Session { get; }

    internal int[] WaterBefore { get; }

    internal int[] BedBefore { get; }

    internal CellIndex[][] ListsBefore { get; }

    public SessionRequest Request() => new(SessionFixture.Content, Seed, [], new SessionPorts(), Valley.Terrain, 8);

    internal static int[] WaterOf(GameSession session)
    {
        var state = session.WaterSimulation.Export().State;
        return [.. Enumerable.Range(0, state.Shape.CellCount).Select(cell => state.WaterAt(new CellIndex(cell)))];
    }

    internal static int[] BedOf(GameSession session) =>
        [.. Enumerable.Range(0, session.Terrain.Shape.CellCount)
            .Select(cell => session.Terrain.Effective(new CellIndex(cell)).Units)];
}

/// <summary>The settled water of a game that has just been mounted (story generacion-del-mapa-021a).</summary>
[Trait("Category", "Slow")]
public sealed class SessionWaterSettlementTests(SettledValley valley, ITestOutputHelper output)
    : IClassFixture<SettledValley>
{
    private static readonly int VisibleUnits = CellWaterStates.VisibleUnits(
        SessionBase.TableOf<HydrologyParameters>(SessionFixture.Content).Get(0).Surface.VisibleMinDepthM);

    private InitialStaticWater Static => valley.Valley.Terrain.StaticWater;

    // CA-19a
    [Fact]
    public void Settling_LeavesAVisibleSheetOnEveryChannelCell()
    {
        Assert.NotEmpty(Static.Channel);
        Assert.All(valley.WaterBefore, units => Assert.Equal(0, units));

        var water = SettledValley.WaterOf(valley.Session);

        var shallow = Static.Channel.Count(cell => water[cell.Value] < VisibleUnits);
        Assert.Equal(0, shallow);
        var atTheMinimum = Static.Channel.Count(cell => water[cell.Value] == VisibleUnits);
        output.WriteLine($"Channel cells: {Static.Channel.Count}; exactly at the visible minimum: {atTheMinimum}.");
    }

    // CA-19b
    [Fact]
    public void Settling_LeavesAVisibleSheetOnEveryPondCell()
    {
        Assert.NotEmpty(Static.Pond);

        var water = SettledValley.WaterOf(valley.Session);

        Assert.Equal(0, Static.Pond.Count(cell => water[cell.Value] < VisibleUnits));
    }

    // CA-28
    [Fact]
    public void Settling_ChangesNeitherTheGroundNorTheCellsMeantForWater()
    {
        var lists = valley.Valley.Terrain.StaticWater;

        Assert.Equal(valley.BedBefore, SettledValley.BedOf(valley.Session));
        Assert.Equal(
            valley.ListsBefore,
            [
                [.. lists.Channel], [.. lists.Wadis], [.. lists.Meanders], [.. lists.Pond], [.. lists.Entries],
                [.. lists.Exits],
            ]);
        Assert.Equal(valley.Valley.Map.ValleyHash, ValleyHash.Of(valley.Valley.Map.Content!));
    }

    // D60
    [Fact]
    public void Settling_LeavesChannelAndPondWetWithoutRunningAStep()
    {
        var states = valley.Session.Water.CellStates;
        var cells = Static.Channel.Concat(Static.Pond).ToArray();

        Assert.Equal(0, valley.Session.World.StepCount);
        Assert.Equal(0, cells.Count(cell => states.At(cell) != CellWaterState.Wet));
        Assert.Equal(0, cells.Count(cell => states.DaysWithoutSheetAt(cell) != 0));
    }

    // D60
    [Fact]
    public void Settling_LeavesACellWithoutAVisibleSheetAsNeverWet()
    {
        var water = SettledValley.WaterOf(valley.Session);
        var dry = Enumerable.Range(0, water.Length).Where(cell => water[cell] < VisibleUnits).ToArray();

        Assert.NotEmpty(dry);
        Assert.Equal(
            0,
            dry.Count(cell => valley.Session.Water.CellStates.DaysWithoutSheetAt(new CellIndex(cell))
                != CellWaterStates.NeverWet));
    }

    // CA-H055-1
    [Fact]
    public void Settling_PublishesTheSettledWaterAsTheSheetOfStepZero()
    {
        Assert.Equal(0, valley.Session.World.StepCount);

        var sheet = Assert.IsType<WaterSheet>(valley.Session.Water.Publication.Sheet);

        Assert.Equal(0, sheet.Step);
        Assert.Equal(SettledValley.WaterOf(valley.Session), sheet.Water.ToArray());
    }

    [Fact]
    public void Settling_LeavesThePendingSummariesCountingTheWetChannel()
    {
        var shape = valley.Valley.Terrain.Shape;
        var chunks = Static.Channel.Select(shape.ChunkOf).Distinct().ToArray();

        var summaries = valley.Session.WaterSimulation.Export().PendingSummaries;

        Assert.Equal(valley.Request().DeferredDelaySteps, summaries.Count);
        Assert.All(summaries, summary => Assert.All(chunks, chunk => Assert.NotEqual(0, summary.At(chunk).WetCells)));
    }

    [Fact]
    public void TwoGamesOfTheSameSeed_SettleToTheSameWaterHash()
    {
        var other = GameSession.Build(valley.Request());
        var unsettled = WaterHash(other);

        other.SettleWater();

        Assert.NotEqual(unsettled, WaterHash(other));
        Assert.Equal(WaterHash(valley.Session), WaterHash(other));
    }

    [Fact]
    public void ASettledGame_SavedAndLoaded_KeepsItsWaterHash()
    {
        var shape = valley.Valley.Terrain.Shape;
        var save = SessionContinuityTests.SaveFile(valley.Session, header => header with
        {
            SeedText = SettledValley.Seed,
            MapSideCells = shape.WidthCells,
            ChunkSideCells = shape.ChunkSideCells,
        });

        var load = SessionLoad.Load(new MemoryStream(save), _ => valley.Request(), new ContentAliasTable([]));

        Assert.Null(load.Result.Detail);
        Assert.NotEmpty(Static.Channel);
        var water = SettledValley.WaterOf(load.Session!);
        Assert.Equal(0, Static.Channel.Count(cell => water[cell.Value] < VisibleUnits));
        Assert.Equal(WaterHash(valley.Session), WaterHash(load.Session!));
    }

    [Fact]
    public void SettlingAGameThatHasRunAStep_IsRefusedAndChangesNothing()
    {
        var request = valley.Request() with { Ports = new SessionPorts { WaterSolver = DryRiverSolver.Make } };
        var session = GameSession.Build(request);
        SessionFixture.Run(session, 1);
        var before = session.World.ComputeHash().Total;

        var refusal = Record.Exception(session.SettleWater);

        Assert.IsType<InvalidOperationException>(refusal);
        Assert.Equal(before, session.World.ComputeHash().Total);
    }

    private static ulong WaterHash(GameSession session) =>
        session.World.ComputeHash().Systems.Single(system => system.SystemId == "water").Hash;
}
