using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.View;

// One by one: these are all that Game may name of the simulation besides publications and commands.
using GridResolve = TheGrass.Simulation.Geometry.GridResolve;
using GameSession = TheGrass.Simulation.Session.GameSession;
using SessionCreation = TheGrass.Simulation.Session.SessionCreation;
using ThreadedSimulationRunner = TheGrass.Simulation.Loop.ThreadedSimulationRunner;
using WaterSolverFactory = TheGrass.Simulation.Session.WaterSolverFactory;

namespace TheGrass.Game;

/// <summary>What the host gives a game to run on it.</summary>
/// <param name="Time">The real clock the steps are timed with.</param>
/// <param name="Water">The solver of the water, such as that of the GPU (hydrology 029e); null for the CPU twin.</param>
/// <param name="CloseRenderThread">Ends every wait of a step for the render thread; null if none waits.</param>
public sealed record HostServices(IRealTimeSource Time, WaterSolverFactory? Water = null, Action? CloseRenderThread = null);

/// <summary>
/// A game as the host holds it: created and on the runner with a thread, with no step authorised, which is how it
/// is paused (ADR-0024 D5). No engine types: tests compile this file.
/// </summary>
public sealed class HostedGame : IDisposable
{
    // Technical value: the seed of development runs, until the creation screen proposes one (ADR-0024 D7).
    public const string DevelopmentSeed = "development";

    private const string SeedOption = "--seed";

    // Universal unit conversion, and the side of a published chunk (ADR-0008 D5).
    private const int MillimetresPerMetre = 1_000;
    private const int PublishedChunkSideCells = 16;

    private HostedGame(
        GameSession session, LoadedContent content, TerrainHeightLayout terrainLayout, StepPlanner planner, HostServices host)
    {
        (Session, Content, TerrainLayout) = (session, content, terrainLayout);
        Runner = new ThreadedSimulationRunner(session.World);
        var steps = new StepClock(planner, Runner, host.Time, session.Calendar);
        Clock = new GameClock(steps, Runner, host.CloseRenderThread ?? NoRenderThread);
    }

    public GameSession Session { get; }

    /// <summary>The content the game was created with, presentation data included; nothing reads data/ again.</summary>
    public LoadedContent Content { get; }

    /// <summary>The map as the view draws it.</summary>
    public TerrainHeightLayout TerrainLayout { get; }

    public ThreadedSimulationRunner Runner { get; }

    /// <summary>What the main thread drives once per frame; it never waits for the simulation.</summary>
    public GameClock Clock { get; }

    /// <summary>Takes seconds: the whole valley is generated, so it does not belong on the main thread.</summary>
    /// <exception cref="ContentLoadException">The data folder has errors, its time data among them.</exception>
    public static HostedGame Create(string dataFolder, string seed, HostServices host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var loaded = BaseGameContent.LoadWithPresentation(dataFolder);
        var planner = new StepPlanner(
            TimeSettingsBootstrap.Settings(loaded), BaseGameContent.Time(loaded).WorldStepSeconds);
        var request = BaseGameContent.NewGame(loaded.Content, seed) with { WaterSolver = host.Water };
        var created = SessionCreation.Create(request);
        var session = created.Session
            ?? throw new InvalidOperationException($"No game was created: reason {created.Rejection}.");

        // A new game waits in pause once the valley has settled (ADR-0024 D5).
        planner.FinishSettling();
        return new HostedGame(session, loaded, LayoutOf(request.MapSizeM), planner, host);
    }

    // The map is square, of whole cells; the chunk is that of the publication (ADR-0008 D5, technical).
    private static TerrainHeightLayout LayoutOf(int mapSizeM)
    {
        var cells = mapSizeM * MillimetresPerMetre / GridResolve.CellSizeMm;
        return new TerrainHeightLayout(cells, cells, PublishedChunkSideCells, (float)GridResolve.CellSizeMm / MillimetresPerMetre);
    }

    /// <returns>What follows '--seed' in the command line, or the seed of development.</returns>
    public static string SeedFrom(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var seed = arguments.SkipWhile(argument => argument != SeedOption).Skip(1).FirstOrDefault()?.Trim();
        return string.IsNullOrEmpty(seed) ? DevelopmentSeed : seed;
    }

    /// <returns>The lines that report why no game was created, worded as SimCli words them.</returns>
    public static IReadOnlyList<string> Describe(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return failure is ContentLoadException content
            ? [.. content.Errors.Select(error => $"error: {error}")]
            : [$"error: {failure.Message}"];
    }

    /// <summary>Closes the render thread first, so that a step waiting for it ends, and then the runner.</summary>
    public void Dispose() => Clock.Dispose();

    // With the water on the processor no step waits for the render thread.
    private static void NoRenderThread()
    {
    }
}
