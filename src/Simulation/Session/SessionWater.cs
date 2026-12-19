using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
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
internal sealed record MountedWater(
    WaterSimulation Simulation, WaterProcesses Processes, WaterCeilingPublisher Ceiling);

/// <summary>
/// The water of a game, as the root mounts it (story montaje-018). It starts empty: the settled water of a new
/// game is of the creation of the game, and that of a load comes in its section.
/// </summary>
internal static class SessionWater
{
    /// <summary>The CPU twin, the solver of a game unless the host gives another.</summary>
    public static IWaterSolver CpuSolver(
        GridShape shape, IReadOnlyList<Elevation> bed, WaterSolverParameters parameters) =>
        new CpuWaterSolver(shape, bed, parameters, CpuPartitions());

    /// <summary>The partitions of the CPU twin a game gets unless its host gives another solver.</summary>
    // Every core (D79): the count never changes the result (ADR-0002 D6). On the pool, so that a game, which nobody
    // disposes, leaves no thread behind.
    internal static PooledPartitionRunner CpuPartitions() => new(System.Environment.ProcessorCount);

    /// <summary>The solver of <paramref name="solver"/> fed every input of a step but the river (D104).</summary>
    public static WaterSolverFactory WithoutRiver(WaterSolverFactory solver) =>
        (shape, bed, parameters) => new RiverlessWaterSolver(solver(shape, bed, parameters));

    public static MountedWater Mount(SessionBase game, TerrainGrid terrain)
    {
        var hydrology = game.Table<HydrologyParameters>().Get(0);
        var bed = BedOf(terrain);
        var parameters = SolverParameters(game, hydrology);
        var solver = game.Request.Ports.WaterSolver(terrain.Shape, bed, parameters);
        var simulation = new WaterSimulation(
            solver, parameters, Start(game.Request, new WaterState(terrain.Shape), bed));
        var processes = new WaterProcesses(
            simulation,
            Sources(game, terrain, hydrology, bed),
            new CellWaterStates(
                terrain.Shape,
                hydrology.Surface.VisibleMinDepthM,
                hydrology.Surface.DryMaxMoisturePct,
                hydrology.Flood.MudStripDays),
            game.Request.Ports.CellMoisture);

        // Until the first step, the summary the first step plans with (render 021).
        var ceiling = new WaterCeilingPublisher(
            () => processes.Publication.Summary ?? simulation.Export().PendingSummaries[0]);
        return new MountedWater(simulation, processes, ceiling);
    }

    /// <summary>The effective bed of every cell, the one the solver and the settlement work on.</summary>
    internal static Elevation[] BedOf(TerrainGrid terrain) => Enumerable.Range(0, terrain.Shape.CellCount)
        .Select(cell => terrain.Effective(new CellIndex(cell)))
        .ToArray();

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
    internal static WaterSnapshot Start(SessionRequest request, WaterState state, Elevation[] bed)
    {
        var bedUnits = bed.Select(elevation => elevation.Units * WaterKernelCoefficients.UnitsPerElevationUnit)
            .ToArray();
        var summary = new WaterChunkSummary(
            request.CompletedSteps, WaterChunkSummarizer.Summarize(state, bedUnits));
        return new WaterSnapshot(
            request.CompletedSteps + 1, state, Enumerable.Repeat(summary, request.DeferredDelaySteps).ToArray());
    }

    private static WaterInputSources Sources(
        SessionBase game, TerrainGrid terrain, HydrologyParameters hydrology, Elevation[] bed)
    {
        var ports = game.Request.Ports;
        var peak = new FloodPeak(
            game.Random, new HydrologyRollPurposes(game.Purposes), hydrology.Flood, game.Time.DaysPerSeason);
        var river = new RiverInflow(
            hydrology.Inflow, peak, new RiverClock(game.Calendar.Factor, game.Time.WorldStepSeconds), ports.YearTypes);
        var boundary = new RiverBoundary(game.Request.Terrain.RiverInlets, game.Request.Terrain.RiverOutlets);
        return new WaterInputSources(terrain, terrain.ChangeRecorder.Changes, ports.Rain, river, boundary, bed);
    }
}

/// <summary>
/// A solver whose river brings no water (D104). The river is dropped at the solver, so that its clock, its peaks
/// and their draws go on as in a game with it: only the water that would enter the map is missing.
/// </summary>
internal sealed class RiverlessWaterSolver(IWaterSolver solver) : IWaterSolver
{
    public void Load(WaterState state) => solver.Load(state);

    public void BeginStep(long worldStep, WaterStepInput input, int substeps) => solver.BeginStep(
        worldStep,
        new WaterStepInput
        {
            ElevationEdits = input.ElevationEdits,
            Withdrawals = input.Withdrawals,
            Transfers = input.Transfers,
            Deposits = input.Deposits,
            Rain = input.Rain,
            Outlets = input.Outlets,
        },
        substeps);

    public int Advance(int maxSubsteps) => solver.Advance(maxSubsteps);

    public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
        solver.TryTakeSummary(worldStep, out summary);

    public WaterChunkSummary WaitSummary(long worldStep) => solver.WaitSummary(worldStep);

    public void RequestSheet(long worldStep) => solver.RequestSheet(worldStep);

    public bool TryTakeSheet(out WaterSheet sheet) => solver.TryTakeSheet(out sheet);

    public WaterSheet WaitSheet(long worldStep) => solver.WaitSheet(worldStep);

    public WaterState ExportState() => solver.ExportState();

    public void Dispose() => solver.Dispose();
}
