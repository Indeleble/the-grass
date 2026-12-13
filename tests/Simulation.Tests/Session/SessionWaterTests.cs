using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The water mounted by the root (story montaje-018).</summary>
public sealed class SessionWaterTests
{
    private const int StepsPerDay = 1_440;

    // CA-MON018-1
    [Fact]
    public void Build_MountsTheWaterProcessesInTheirPhases()
    {
        var session = GameSession.Build(SessionFixture.Request());

        var water = session.Processes.Select(process => process.Descriptor)
            .Where(descriptor => descriptor.Id.StartsWith("water.", System.StringComparison.Ordinal))
            .Select(descriptor => (descriptor.Id, descriptor.Phase, descriptor.Cadence))
            .Order();

        Assert.Equal(
            [
                ("water.cell_states", StepPhase.Daily, Cadence.DeferredDayClose),
                ("water.inputs", StepPhase.PerStep, Cadence.EveryStep),
                ("water.publish", StepPhase.PerStep, Cadence.EveryStep),
                ("water.step", StepPhase.PerStep, Cadence.EveryStep),
            ],
            water);
    }

    // CA-MON018-1 and CA-MON018-5: another solver comes in through the port, made on the terrain with data/.
    [Fact]
    public void Build_MakesTheSolverThroughThePortOnTheTerrainWithTheParametersOfData()
    {
        var request = SessionFixture.Request();
        var made = new List<(GridShape Shape, Elevation[] Bed, WaterSolverParameters Parameters)>();
        var cpu = request.Ports.WaterSolver;
        var ports = request.Ports with
        {
            WaterSolver = (shape, bed, parameters) =>
            {
                made.Add((shape, [.. bed], parameters));
                return cpu(shape, bed, parameters);
            },
        };

        GameSession.Build(request with { Ports = ports });

        var (madeShape, madeBed, madeParameters) = Assert.Single(made);
        Assert.Equal(request.Terrain.Shape, madeShape);
        Assert.Equal(request.Terrain.Surface.ToArray().Select(units => new Elevation(units)), madeBed);
        Assert.Equal(ParametersOfData(), madeParameters);
    }

    // CA-MON018-2: the river flows in from the first step on, and three days run.
    [Fact]
    public void ThreeDaysWithTheRiver_RunAndLeaveWaterOnTheMap()
    {
        var session = GameSession.Build(SessionFixture.Request());

        SessionFixture.Run(session, 3 * StepsPerDay);

        var summary = session.Water.Publication.Summary;
        Assert.NotNull(summary);
        Assert.Contains(
            Enumerable.Range(0, summary.ChunkCount), chunk => summary.At(new TerrainChunk(chunk)).WetCells > 0);
    }

    // CA-MON018-3
    [Fact]
    public void TheWater_IsInTheHashAndInTheSave()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.Contains("water", session.World.ComputeHash().Systems.Select(system => system.SystemId));
        Assert.Contains("water", session.World.SavableStates().Select(state => state.SystemId));
    }

    // CA-MON018-3
    [Fact]
    public void SavedAtADayBoundaryAndLoaded_GoesOnWithTheHashOfTheGameNeverSaved()
    {
        var continuous = PlayedADay();
        var loaded = Loaded(SessionContinuityTests.SaveFile(PlayedADay()));

        SessionFixture.Run(continuous, StepsPerDay / 4);
        SessionFixture.Run(loaded, StepsPerDay / 4);

        Assert.Equal(continuous.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON018-4: a wet chunk has its ceiling in a publication between steps.
    [Fact]
    public void ADayWithTheRiver_PublishesTheCeilingOfTheWetChunksBetweenSteps()
    {
        var session = PlayedADay();

        var rows = CeilingBetweenSteps(session);

        var summary = session.Water.Publication.Summary!;
        var expected = Enumerable.Range(0, summary.ChunkCount)
            .Select(chunk => (Chunk: chunk, Water: summary.At(new TerrainChunk(chunk))))
            .Where(chunk => chunk.Water.WetCells > 0)
            .Select(chunk => new ChunkWaterCeilingRow(chunk.Chunk, chunk.Water.MaxSurface.Units));
        Assert.NotEmpty(rows);
        Assert.Equal(expected, rows);
    }

    // CA-MON018-4: a game that has not run a step publishes the summary it starts with (render 021).
    [Fact]
    public void ANewGame_IsDeliveredWithTheCeilingOfTheWaterItStartsWith()
    {
        var session = GameSession.Build(SessionFixture.Request());

        session.Deliver();

        Assert.True(session.View.TryTakeNext(out var publication));
        Assert.Empty(publication.Rows<ChunkWaterCeilingRow>().ToArray());
        session.View.Release(publication);
    }

    // CA-MON018-4: a loaded game is delivered with the ceiling of the saved one.
    [Fact]
    public void ALoadedGame_IsDeliveredWithTheCeilingOfTheSavedOne()
    {
        var saved = PlayedADay();
        var loaded = Loaded(SessionContinuityTests.SaveFile(saved));

        Assert.True(loaded.View.TryTakeNext(out var publication));
        var delivered = publication.Rows<ChunkWaterCeilingRow>().ToArray();
        loaded.View.Release(publication);

        Assert.NotEmpty(delivered);
        Assert.Equal(CeilingBetweenSteps(saved), delivered);
    }

    // CA-MON018-6
    [Fact]
    public void TheNeutralsOfTheWater_SayThereIsNothing()
    {
        Assert.False(AbsentRain.Instance.TryGetStormStep(1, out _));
        Assert.Equal(YearType.Normal, AbsentYearType.Instance.CurrentYearType);
        Assert.Equal(0, AbsentCellMoisture.Instance.PercentAt(new CellIndex(0)));
    }

    // CA-MON018-6: "water" was the source of drinking water of needs, which is still neutral.
    [Fact]
    public void AbsentSystems_NameTheClimateTheSoilMoistureAndTheWaterSourceOfNeeds()
    {
        var absent = new SessionPorts().AbsentSystems;

        Assert.Contains("climate", absent);
        Assert.Contains("soil_moisture", absent);
        Assert.Contains("needs_water_source", absent);
        Assert.DoesNotContain("water", absent);
    }

    // CA-MON018-6
    [Fact]
    public void AbsentSystems_WithTheWaterPortsReplaced_NoLongerListThem()
    {
        var withClimate = new SessionPorts { Rain = new NoRain(), YearTypes = new DryYears() };
        var withMoisture = new SessionPorts { CellMoisture = new HalfMoisture() };

        Assert.Contains("climate", new SessionPorts { Rain = new NoRain() }.AbsentSystems);
        Assert.DoesNotContain("climate", withClimate.AbsentSystems);
        Assert.DoesNotContain("soil_moisture", withMoisture.AbsentSystems);
    }

    // CA-MON018-7
    [Fact]
    public void ThePurposesOfHydrology_AreThoseOfTheRoot()
    {
        var purposes = GameSession.ValidatePurposes();

        foreach (var textId in HydrologyRollPurposes.TextIds)
        {
            Assert.Null(Record.Exception(() => purposes.Get(textId)));
        }
    }

    private static WaterSolverParameters ParametersOfData()
    {
        var core = SessionBase.TableOf<WaterCoreParameters>(SessionFixture.Content).Get(0);
        var hydrology = SessionBase.TableOf<HydrologyParameters>(SessionFixture.Content).Get(0);
        return new WaterSolverParameters
        {
            StepSeconds = SessionBase.TableOf<WorldTimeParameters>(SessionFixture.Content).Get(0).WorldStepSeconds,
            CflAlpha = core.CflAlpha,
            CflSurfaceFactor = core.CflSurfaceFactor,
            MinSubsteps = core.MinSubsteps,
            ActivationPeriodSubsteps = core.ActivationPeriodSubsteps,
            DiffusionTheta = core.DiffusionTheta,
            ManningRoughness = hydrology.Settlement.ManningN,
            MinFlowDepthMetres = core.MinFlowDepthMetres,
        };
    }

    private static GameSession PlayedADay()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.Run(session, StepsPerDay);
        return session;
    }

    private static GameSession Loaded(byte[] save)
    {
        var load = SessionLoad.Load(new MemoryStream(save), _ => SessionFixture.Request(), new ContentAliasTable([]));

        Assert.Null(load.Result.Detail);
        return load.Session!;
    }

    private static ChunkWaterCeilingRow[] CeilingBetweenSteps(GameSession session)
    {
        while (session.View.TryTakeNext(out var old))
        {
            session.View.Release(old);
        }

        session.View.SetInterest(new ViewInterest([], NeedsFullSnapshot: true));
        Assert.True(session.Publishers.PublishBetweenSteps());
        Assert.True(session.View.TryTakeNext(out var publication));
        var rows = publication.Rows<ChunkWaterCeilingRow>().ToArray();
        session.View.Release(publication);
        return rows;
    }

    private sealed class NoRain : IRainSource
    {
        public bool TryGetStormStep(long worldStep, out StormStep storm)
        {
            storm = default;
            return false;
        }
    }

    private sealed class DryYears : IYearTypeSource
    {
        public YearType CurrentYearType => YearType.Dry;
    }

    private sealed class HalfMoisture : ICellMoisture
    {
        public double PercentAt(CellIndex cell) => 50;
    }
}
