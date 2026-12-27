using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The grass a new game starts with (vegetacion 021b), on the small ground of the fixture.</summary>
public sealed class VegetationStartTests
{
    private const int Side = 32;
    private const double RealPct = 50;

    private static readonly CellIndex Pond = Cell(16, 16);

    // The centres of two cells side by side are 2 m apart.
    private static readonly CellIndex ByThePond = Cell(17, 16);
    private static readonly CellIndex TwelveMetresAway = Cell(22, 16);

    private static readonly ProvisionalMoistureParameters Provisional =
        SessionBase.TableOf<VegetationParameters>(SessionFixture.Content).Get(0).ProvisionalMoisture;

    // SimCli --no-river.
    [Fact]
    public void ANewGameWithoutItsRiver_FeelsDryGroundEverywhereAndIsBare()
    {
        var session = GameSession.Build(SessionFixture.Request());

        CreateWithoutRiver(session);

        var grass = session.Vegetation.Grass;
        var states = CellsOf(session)
            .Select(cell => (grass.EffectiveMoisturePctAt(cell), grass.CoverAt(cell), grass.DryAt(cell)));
        Assert.Equal([(Provisional.DryGroundPct, 0, 0)], states.Distinct());
    }

    [Fact]
    public void ANewGame_StartsGreenByTheWaterItHasAndNotFarFromIt()
    {
        var session = GameSession.Build(SessionFixture.Request());
        FillThePond(session);

        CreateWithoutRiver(session);

        var grass = session.Vegetation.Grass;
        Assert.Equal(0, session.World.StepCount);
        Assert.Equal(
            (Provisional.NearWaterPct, HerbaceousLayer.FullCover, 0),
            (grass.EffectiveMoisturePctAt(ByThePond), grass.CoverAt(ByThePond), grass.DryAt(ByThePond)));
        Assert.Equal((0, 0), (grass.CoverAt(TwelveMetresAway), grass.CoverAt(Pond)));
    }

    [Fact]
    public void TheFirstGrass_WithARealMoisture_FeelsItAndMakesNoDistanceToTheWater()
    {
        var request = SessionFixture.Request();
        var session = GameSession.Build(
            request with { Ports = request.Ports with { CellMoisture = new EvenMoisture() } });
        FillThePond(session);

        CreateWithoutRiver(session);

        Assert.Null(session.Vegetation.Proximity);
        Assert.Equal(RealPct, session.Vegetation.Grass.EffectiveMoisturePctAt(TwelveMetresAway));
        Assert.Equal(HerbaceousLayer.FullCover, session.Vegetation.Grass.CoverAt(TwelveMetresAway));
    }

    [Fact]
    public void TheFirstGrass_WithoutARealMoisture_FeelsTheDistanceToTheWater()
    {
        var session = GameSession.Build(SessionFixture.Request());
        FillThePond(session);

        CreateWithoutRiver(session);

        var proximity = Assert.IsType<WaterProximityMoisture>(session.Vegetation.Proximity);
        Assert.Equal(Provisional.NearWaterPct, proximity.PercentAt(ByThePond));
        Assert.All(CellsOf(session), cell => Assert.Equal(
            proximity.PercentAt(cell), session.Vegetation.Grass.EffectiveMoisturePctAt(cell), 0.001));
    }

    // Saved without it, so that a load that gave it again would show.
    [Fact]
    public void ALoadedGame_IsNotGivenItsFirstGrassAgain()
    {
        var bare = GameSession.Build(SessionFixture.Request());
        var started = GameSession.Build(SessionFixture.Request());
        CreateWithoutRiver(started);

        var (loadedBare, loadedStarted) = (SavedAndLoaded(bare), SavedAndLoaded(started));

        Assert.Equal(0, loadedBare.Vegetation.Grass.EffectiveMoisturePctAt(ByThePond));
        Assert.Equal(
            Provisional.DryGroundPct, loadedStarted.Vegetation.Grass.EffectiveMoisturePctAt(ByThePond));
        Assert.Equal(started.World.ComputeHash().Total, loadedStarted.World.ComputeHash().Total);
    }

    [Fact]
    public void StartingTheGrassOfAGameThatHasRunAStep_IsRefusedAndChangesNothing()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.Run(session, 1);
        var before = session.World.ComputeHash().Total;

        var refusal = Record.Exception(session.StartGrass);

        Assert.IsType<InvalidOperationException>(refusal);
        Assert.Equal(before, session.World.ComputeHash().Total);
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static CellIndex[] CellsOf(GameSession session) =>
        [.. Enumerable.Range(0, session.Terrain.Shape.CellCount).Select(cell => new CellIndex(cell))];

    // The settlement of the creation, which without its river asks nothing of its context.
    private static void CreateWithoutRiver(GameSession session) =>
        Assert.True(new SettlementStep(() => session, river: false).Run(null!).Succeeded);

    private static void FillThePond(GameSession session)
    {
        var water = new int[session.Terrain.Shape.CellCount];
        water[Pond.Value] = CellWaterStates.VisibleUnits(1);
        session.Water.CellStates.Evaluate(new WaterSheet(0, water), AbsentCellMoisture.Instance);
    }

    private static GameSession SavedAndLoaded(GameSession session)
    {
        var load = SessionLoad.Load(
            new MemoryStream(SessionContinuityTests.SaveFile(session)),
            _ => SessionFixture.Request(),
            new ContentAliasTable([]));
        Assert.Null(load.Result.Detail);

        return load.Session!;
    }

    private sealed class EvenMoisture : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => RealPct;
    }
}
