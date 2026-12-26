using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using WaterState = TheGrass.Simulation.Water.WaterState;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The grass mounted by the root (vegetacion 029).</summary>
public sealed class SessionVegetationTests
{
    private const int Side = 32;
    private const int CellMm = GridResolve.CellSizeMm;
    private const int Ground = 100_000;
    private const int StepsPerDay = 1_440;

    // A game starts at 06:00.
    private const int FirstClose = 1_080;
    private const int SecondClose = FirstClose + StepsPerDay;
    private const int Noon = FirstClose + (StepsPerDay / 2);

    private const double NaturalDaysOfADay = 6.0875;

    private static readonly CellIndex Pond = Cell(16, 16);
    private static readonly CellIndex ByThePond = Cell(17, 16);
    private static readonly CellIndex FarFromThePond = Cell(26, 16);
    private static readonly CellIndex Open = Cell(28, 4);

    [Fact]
    public void GroundBesideNewWater_StartsToGreenAtTheCloseOfTheNextDay()
    {
        var session = WithAPond();

        SessionFixture.Run(session, FirstClose);
        Assert.Equal(0, session.Vegetation.Grass.CoverAt(ByThePond));
        SessionFixture.Run(session, StepsPerDay);
        Assert.NotEqual(0, session.Vegetation.Grass.CoverAt(ByThePond));
        SessionFixture.Run(session, StepsPerDay);

        Assert.Equal(0, session.Vegetation.Grass.CoverAt(FarFromThePond));
        Assert.Equal(0, session.Vegetation.Grass.CoverAt(Pond));
    }

    // The first day is shorter: from 06:00 on.
    [Fact]
    public void TheGrass_MovesOnceADayInTheStepThatClosesIt()
    {
        var session = GameSession.Build(WithMoisture(SessionFixture.Request()));

        SessionFixture.Run(session, FirstClose - 1);
        Assert.Equal(0, session.Vegetation.Grass.EffectiveMoisturePctAt(Open));
        SessionFixture.Run(session, 1);
        Assert.Equal(FeltAfter(0.75 * NaturalDaysOfADay), session.Vegetation.Grass.EffectiveMoisturePctAt(Open), 0.01);
        SessionFixture.Run(session, StepsPerDay - 1);
        Assert.Equal(FeltAfter(0.75 * NaturalDaysOfADay), session.Vegetation.Grass.EffectiveMoisturePctAt(Open), 0.01);
        SessionFixture.Run(session, 1);
        Assert.Equal(FeltAfter(1.75 * NaturalDaysOfADay), session.Vegetation.Grass.EffectiveMoisturePctAt(Open), 0.01);
    }

    // CA-33. The step that closes the day also runs the day of the grass, after the cells are cleared.
    [Theory]
    [InlineData(Noon)]
    [InlineData(SecondClose)]
    public void AWork_TakesTheGrassOfItsCellsInItsOwnStep(int stepOfTheWork)
    {
        const int Dry = 400;
        var session = GameSession.Build(SessionFixture.Request());
        var grass = session.Vegetation.Grass;

        // Confirmed in one step and dug in the next.
        SessionFixture.Run(session, stepOfTheWork - 2);
        foreach (var cell in new[] { Pond, Open })
        {
            grass.Grow(cell, HerbaceousLayer.FullCover);
            grass.Wither(cell, Dry);
        }

        Dig(session, Pond);
        SessionFixture.Run(session, 1);
        Assert.Equal((Ground, Dry), (session.Terrain.Surface(Pond).Units, grass.DryAt(Pond)));
        Assert.Equal(0, session.Vegetation.OrganicMatter.TotalUnits);
        SessionFixture.Run(session, 1);

        Assert.NotEqual(Ground, session.Terrain.Surface(Pond).Units);
        Assert.Equal((0, 0), (grass.CoverAt(Pond), grass.DryAt(Pond)));
        Assert.Equal(HerbaceousLayer.FullCover, session.Vegetation.OrganicMatter.TotalUnits);
        Assert.Equal(HerbaceousLayer.FullCover, grass.CoverAt(Open) + grass.DryAt(Open));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, HerbaceousLayer.FullCover)]
    public void TerrainChanges_AreOnlyUsedInTheirStep(int step, int left)
    {
        var session = GameSession.Build(SessionFixture.Request());
        new TerrainEditor(session.Terrain).Apply(
            TerrainEdit.Fill(new CellThickness[] { new(Pond, 100) }, substrate: 0, hasSoil: false));
        SessionFixture.Run(session, 1);
        session.Vegetation.Grass.Grow(Pond, HerbaceousLayer.FullCover);
        var process = session.Vegetation.Processes.Single(each => each.Descriptor.Phase == StepPhase.PerStep);
        var date = session.Calendar.DateAt(step);

        process.Run(new StepContext(step, 60, date, date, step, NaturalDays: default, ClosesDay: false));

        Assert.Equal(left, session.Vegetation.Grass.CoverAt(Pond));
    }

    // Each owner is optional to FreeCells: one left out of the mounting would not be noticed anywhere else.
    [Fact]
    public void Grass_DoesNotGrowOnWhatTheOwnersOfTheGameTakeUp()
    {
        var session = GameSession.Build(WithMoisture(PondRequest()));
        var (pile, stockpile, work, road) = (Cell(4, 28), Cell(8, 28), Cell(28, 28), Cell(16, 8));
        var resources = session.World.SavableStates().OfType<ResourceState>().Single();
        resources.Sites.DropOnPile(
            pile, Lot.Create(SessionBase.TableOf<ResourceDefinition>(SessionFixture.Content), "wood", 4));
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(new PlaceStockpileCommand([stockpile]));
        var section = StartRoad(session, road);
        SessionFixture.Run(session, SecondClose - 1);
        var before = CoverOf(session, pile, stockpile, work, road, Pond, Open);

        // Applied in the step that closes the day, so that it is still to be dug when the grass grows.
        Dig(session, work);
        SessionFixture.Run(session, 1);

        Assert.Equal(RoadSectionState.UnderConstruction, session.Roads.Network.Section(section).Condition.State);
        Assert.Equal(
            [false, false, false, false, false, true],
            new[] { pile, stockpile, work, road, Pond, Open }.Select(session.Vegetation.FreeCells.IsFree));
        var after = CoverOf(session, pile, stockpile, work, road, Pond, Open);
        Assert.Equal((0, 0, 0), (after[0], after[1], after[3]));
        Assert.True(after[2] < before[2], $"{before[2]} -> {after[2]}");
        Assert.True(after[4] < before[4], $"{before[4]} -> {after[4]}");
        Assert.True(after[5] > before[5], $"{before[5]} -> {after[5]}");
    }

    // Rule 18. The deck of a footbridge passes over its cell, so grass grows under it.
    [Fact]
    public void Grass_DoesNotGrowUnderTheBuildingsAndStoragesOfTheObstaclesOfTheGame()
    {
        var obstacles = new Obstacles(new()
        {
            [Cell(4, 4)] = StockpileObstacle.Building,
            [Cell(8, 4)] = StockpileObstacle.Storage,
            [Cell(12, 4)] = StockpileObstacle.Footbridge,
        });
        var request = WithMoisture(SessionFixture.Request());
        var session = GameSession.Build(
            request with { Ports = request.Ports with { StockpileObstacles = obstacles } });
        var cells = new[] { Cell(4, 4), Cell(8, 4), Cell(12, 4) };

        SessionFixture.Run(session, FirstClose);

        Assert.Equal([false, false, true], cells.Select(session.Vegetation.FreeCells.IsFree));
        Assert.Equal([false, false, true], CoverOf(session, cells).Select(cover => cover > 0));
    }

    // The distance to the water takes megabytes, so it is only made when nothing better is known.
    [Fact]
    public void Moisture_RealOne_TakesThePlaceOfTheDistanceToTheWater()
    {
        var session = GameSession.Build(WithMoisture(SessionFixture.Request()));

        SessionFixture.Run(session, FirstClose);

        Assert.Null(session.Vegetation.Proximity);
        Assert.NotEqual(0, session.Vegetation.Grass.CoverAt(Open));
    }

    [Fact]
    public void Moisture_WithoutARealOne_IsTheDistanceToTheWaterOfTheGame()
    {
        var session = WithAPond();

        SessionFixture.Run(session, SecondClose);

        var parameters = SessionBase.TableOf<VegetationParameters>(SessionFixture.Content).Get(0).ProvisionalMoisture;
        var proximity = Assert.IsType<WaterProximityMoisture>(session.Vegetation.Proximity);
        Assert.Equal(parameters.NearWaterPct, proximity.PercentAt(ByThePond));
        Assert.Equal(parameters.DryGroundPct, proximity.PercentAt(FarFromThePond));
    }

    [Fact]
    public void Days_WithASolverThatHandsItsSheetsLate_GiveTheSameHash()
    {
        var twin = WithAPond();
        var late = GameSession.Build(PondRequest(sheetsWait: true));
        foreach (var session in new[] { twin, late })
        {
            SessionFixture.Run(session, SecondClose);
        }

        Assert.NotEqual(0, late.Vegetation.Grass.CoverAt(ByThePond));
        Assert.Equal(twin.World.ComputeHash().Total, late.World.ComputeHash().Total);
    }

    // CA-35: with green grass, dry grass and moisture in the save.
    [Trait("Category", "Slow")]
    [Fact]
    public void SavedInTheMiddleOfAYearAndLoaded_GoesOnWithTheHashOfTheGameNeverSaved()
    {
        const int HalfAYear = 30;
        var continuous = WithAPond();
        SessionFixture.Run(continuous, (HalfAYear * StepsPerDay) + Noon);
        var grass = continuous.Vegetation.Grass;
        grass.Wither(ByThePond, grass.CoverAt(ByThePond) / 3);
        Assert.True(grass.CoverAt(ByThePond) > 0 && grass.DryAt(ByThePond) > 0);
        Assert.True(grass.EffectiveMoisturePctAt(ByThePond) > 0);

        var loaded = Load(SessionContinuityTests.SaveFile(continuous));
        Assert.Equal(continuous.World.ComputeHash().Total, loaded.Session!.World.ComputeHash().Total);
        SessionFixture.Run(continuous, 2 * StepsPerDay);
        SessionFixture.Run(loaded.Session, 2 * StepsPerDay);

        Assert.Equal(continuous.World.ComputeHash().Total, loaded.Session.World.ComputeHash().Total);
        Assert.Equal(grass.CoverAt(ByThePond), loaded.Session.Vegetation.Grass.CoverAt(ByThePond));
    }

    [Fact]
    public void ASaveWithoutTheGrass_IsRefusedByItsName()
    {
        var save = SaveFileReader.Read(new MemoryStream(SessionContinuityTests.SaveFile(WithAPond())));
        var file = new MemoryStream();
        SaveFileWriter.Write(file, new SaveFileContent
        {
            Header = save.Header,
            Metadata = save.Metadata,
            StateSections = [.. save.StateSections.Where(section => section.SystemId != "vegetation.herbaceous")],
            Hash = save.Hash,
        });

        var load = Load(file.ToArray());

        Assert.Null(load.Session);
        Assert.Equal(LoadStatus.Damaged, load.Result.Status);
        Assert.Contains("lacks [vegetation.herbaceous]", load.Result.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AbsentSystems_StillNameVegetationAndTheMoisture()
    {
        var absent = GameSession.Build(SessionFixture.Request()).AbsentSystems;

        Assert.Contains("vegetation", absent);
        Assert.Contains("soil_moisture", absent);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static double FeltAfter(double naturalDays) =>
        EvenMoisture.Percent * (1 - Math.Exp(-naturalDays / 10));

    private static SessionRequest PondRequest(bool sheetsWait = false)
    {
        var request = SessionFixture.Request();
        return request with
        {
            Ports = request.Ports with
            {
                WaterSolver = (shape, bed, parameters) =>
                    new PondSolver(DryRiverSolver.Make(shape, bed, parameters), shape, sheetsWait),
            },
        };
    }

    private static GameSession WithAPond() => GameSession.Build(PondRequest());

    private static SessionRequest WithMoisture(SessionRequest request) =>
        request with { Ports = request.Ports with { CellMoisture = new EvenMoisture() } };

    private static void Dig(GameSession session, CellIndex cell) =>
        session.Commands.SinkForSystem(SessionFixture.Creation).Emit(
            new ConfirmWorkOrderCommand([new TargetCell(cell, new Elevation(Ground - 3_000))]));

    // On the ground as it is, and waiting for an order nobody has: its works have begun and never end, and only the
    // road itself says so.
    private static RoadSectionId StartRoad(GameSession session, CellIndex cell)
    {
        var network = session.Roads.Network;
        var z = ((cell.Value / Side) * CellMm) + (CellMm / 2);
        var (from, to) = (new Mm2(20_000, z), new Mm2(44_000, z));
        var id = network.AddSection(new RoadSectionDraft(
            network.AddRoad(), network.AddNode(from, Ground), network.AddNode(to, Ground), 0, 4_000,
            RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
            new Stroke([new(from), new(to)], [default(Primitive)])));
        network.RememberWorkOrder(id, new WorkOrderId(99));
        network.Transition(id, RoadSectionState.UnderConstruction);

        return id;
    }

    private static int[] CoverOf(GameSession session, params CellIndex[] cells) =>
        [.. cells.Select(session.Vegetation.Grass.CoverAt)];

    private static SessionLoadResult Load(byte[] save) =>
        SessionLoad.Load(new MemoryStream(save), _ => PondRequest(), new ContentAliasTable([]));

    private sealed class Obstacles(Dictionary<CellIndex, StockpileObstacle> at) : IStockpileObstacles
    {
        public StockpileObstacle At(CellIndex cell) => at.GetValueOrDefault(cell);
    }

    private sealed class EvenMoisture : ICellMoisture
    {
        public const double Percent = 50;

        public double PercentAt(CellIndex cell) => Percent;
    }

    /// <summary>The dry twin, whose sheets have water in one cell from the first day on: the grass only sees the water
    /// through them, and moving that water for real costs seconds a day.</summary>
    /// <param name="sheetsWait">They only arrive when they are waited for, as those of a slow graphics card.</param>
    private sealed class PondSolver(IWaterSolver twin, GridShape shape, bool sheetsWait) : IWaterSolver
    {
        public void Load(WaterState state) => twin.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) =>
            twin.BeginStep(worldStep, input, substeps);

        public int Advance(int maxSubsteps) => twin.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            twin.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => twin.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => twin.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet)
        {
            sheet = null!;
            if (sheetsWait || !twin.TryTakeSheet(out var dry))
            {
                return false;
            }

            sheet = WithThePond(dry);
            return true;
        }

        public WaterSheet WaitSheet(long worldStep) => WithThePond(twin.WaitSheet(worldStep));

        public WaterState ExportState() => twin.ExportState();

        public void Dispose() => twin.Dispose();

        private WaterSheet WithThePond(WaterSheet dry)
        {
            var water = new int[shape.CellCount];
            water[Pond.Value] = CellWaterStates.VisibleUnits(1);
            return dry with { Water = water };
        }
    }
}
