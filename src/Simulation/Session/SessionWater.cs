using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Session;

/// <summary>Makes the solver of the water on the bed of the terrain (ADR-0001 "Interfaces"; ADR-0029 D7).</summary>
/// <param name="shape">The grid of the terrain.</param>
/// <param name="bed">The effective bed of every cell when the game is mounted.</param>
/// <param name="parameters">Those of data/ and the clock.</param>
public delegate IWaterSolver WaterSolverFactory(
    GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters);

/// <summary>The water of a game: its processes and state, and the ceiling it publishes for the camera.</summary>
internal sealed record MountedWater(WaterProcesses Processes, WaterCeilingPublisher Ceiling);

/// <summary>
/// The water of a game, as the root mounts it (story montaje-018). It starts empty: the settled water of a new
/// game is of the creation of the game, and that of a load comes in its section.
/// </summary>
internal static class SessionWater
{
    /// <summary>The CPU twin, the solver of a game unless the host gives another.</summary>
    // One thread: a host that wants more gives its own; the count never changes the result (ADR-0002 D6). A runner
    // of one thread starts none, so there is nothing for it to release.
#pragma warning disable CA2000 // Dispose objects before losing scope
    public static IWaterSolver CpuSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        new CpuWaterSolver(shape, bed, parameters, new PartitionRunner(1));
#pragma warning restore CA2000

    /// <summary>The partitions of the CPU twin a game gets unless its host gives another solver.</summary>
    internal static PooledPartitionRunner CpuPartitions() => throw new System.NotImplementedException();

    public static MountedWater Mount(SessionBase game, TerrainGrid terrain)
    {
        var hydrology = game.Table<HydrologyParameters>().Get(0);
        var bed = Enumerable.Range(0, terrain.Shape.CellCount)
            .Select(cell => terrain.Effective(new CellIndex(cell)))
            .ToArray();
        var parameters = SolverParameters(game, hydrology);
        var solver = game.Request.Ports.WaterSolver(terrain.Shape, bed, parameters);
        var simulation = new WaterSimulation(solver, parameters, Start(game.Request, terrain.Shape, bed));
        var processes = new WaterProcesses(
            simulation,
            Sources(game, terrain, hydrology),
            new CellWaterStates(
                terrain.Shape,
                hydrology.Surface.VisibleMinDepthM,
                hydrology.Surface.DryMaxMoisturePct,
                hydrology.Flood.MudStripDays),
            game.Request.Ports.CellMoisture);

        // Until the first step, the summary the first step plans with (render 021).
        var ceiling = new WaterCeilingPublisher(
            () => processes.Publication.Summary ?? simulation.Export().PendingSummaries[0]);
        return new MountedWater(processes, ceiling);
    }

    // Manning is that of the settlement, so that settling and stepping share one roughness (montaje 029).
    private static WaterSolverParameters SolverParameters(SessionBase game, HydrologyParameters hydrology)
    {
        var core = game.Table<WaterCoreParameters>().Get(0);
        return new WaterSolverParameters
        {
            StepSeconds = game.Time.WorldStepSeconds,
            CflAlpha = core.CflAlpha,
            CflSurfaceFactor = core.CflSurfaceFactor,
            MinSubsteps = core.MinSubsteps,
            ActivationPeriodSubsteps = core.ActivationPeriodSubsteps,
            DiffusionTheta = core.DiffusionTheta,
            ManningRoughness = hydrology.Settlement.ManningN,
            MinFlowDepthMetres = core.MinFlowDepthMetres,
        };
    }

    // The first step of the world is the next one, and its R first steps plan with the water it starts with. R is
    // that of the deferred day close, so that the photo of a day is published when its states are evaluated.
    private static WaterSnapshot Start(SessionRequest request, GridShape shape, Elevation[] bed)
    {
        var state = new WaterState(shape);
        var bedUnits = bed.Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit)
            .ToArray();
        var summary = new WaterChunkSummary(
            request.CompletedSteps, WaterChunkSummarizer.Summarize(state, bedUnits));
        return new WaterSnapshot(
            request.CompletedSteps + 1, state, Enumerable.Repeat(summary, request.DeferredDelaySteps).ToArray());
    }

    private static WaterInputSources Sources(SessionBase game, TerrainGrid terrain, HydrologyParameters hydrology)
    {
        var ports = game.Request.Ports;
        var peak = new FloodPeak(
            game.Random, new HydrologyRollPurposes(game.Purposes), hydrology.Flood, game.Time.DaysPerSeason);
        var river = new RiverInflow(
            hydrology.Inflow, peak, new RiverClock(game.Calendar.Factor, game.Time.WorldStepSeconds), ports.YearTypes);
        var boundary = new RiverBoundary(game.Request.Terrain.RiverInlets, game.Request.Terrain.RiverOutlets);
        return new WaterInputSources(terrain, terrain.ChangeRecorder.Changes, ports.Rain, river, boundary);
    }
}
