using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TheGrass.Content;
using TheGrass.Content.Saves;
using TheGrass.Presentation.Time;
using TheGrass.Presentation.Tools;
using TheGrass.Presentation.View;

// One by one: these are all that Game may name of the simulation besides publications and commands.
using GameSession = TheGrass.Simulation.Session.GameSession;
using SessionCreation = TheGrass.Simulation.Session.SessionCreation;
using ThreadedSimulationRunner = TheGrass.Simulation.Loop.ThreadedSimulationRunner;
using WaterSolverFactory = TheGrass.Simulation.Session.WaterSolverFactory;

namespace TheGrass.Game;

/// <summary>What the host gives a game to run on it.</summary>
/// <param name="Time">The real clock the steps are timed with.</param>
/// <param name="Water">The solver of the water, such as that of the GPU (hydrology 029e); null for the CPU twin.</param>
/// <param name="CloseRenderThread">Ends every wait of a step for the render thread; null if none waits.</param>
/// <param name="Recording">Where the game is recorded; null for a game that is not.</param>
public sealed record HostServices(
    IRealTimeSource Time,
    WaterSolverFactory? Water = null,
    Action? CloseRenderThread = null,
    RecordingPlace? Recording = null);

/// <summary>Where the recording of a game goes (story montaje 046).</summary>
/// <param name="Folder">Its absolute path; it is made if it does not exist.</param>
/// <param name="Name">The name of the file without its extension; it sorts by age, as a date does.</param>
public sealed record RecordingPlace(string Folder, string Name);

/// <summary>
/// A game as the host holds it: created and on the runner with a thread, with no step authorised, which is how it
/// is paused (ADR-0024 D5). No engine types: tests compile this file.
/// </summary>
public sealed class HostedGame : IDisposable
{
    // Technical value: the seed of development runs, until the creation screen proposes one (ADR-0024 D7).
    public const string DevelopmentSeed = "development";

    private const string SeedOption = "--seed";

    private readonly GameRecordingWriter? _recording;
    private readonly WaterDiagnosticsLog? _waterLog;
    private readonly string? _recordingRefusal;
    private readonly string? _waterLogRefusal;
    private bool _hasToldOfTheRecording;
    private bool _hasToldOfTheWaterLog;

    private HostedGame(
        GameSession session, LoadedContent content, TerrainHeightLayout terrainLayout, StepPlanner planner, HostServices host)
    {
        // Before the runner exists, so that no order can come first.
        (_recording, _waterLog, _recordingRefusal, _waterLogRefusal) = Record(session, content, host.Recording);
        (Session, Content, TerrainLayout) = (session, content, terrainLayout);
        var planning = session.RoadPlanning;
        RoadWorld = new RoadToolWorld(
            planning.Rules, planning.ReadersOf, planning.Shape, planning.MaxBatterWidthM);
        Runner = new ThreadedSimulationRunner(session.World);
        var steps = new StepClock(planner, Runner, host.Time, session.Calendar);
        Clock = new GameClock(steps, Runner, host.CloseRenderThread ?? NoRenderThread);
    }

    public GameSession Session { get; }

    /// <summary>The file this game is recorded in; null if it is not recorded.</summary>
    public string? RecordingPath => _recording?.Path;

    /// <summary>Why the orders of the game are not recorded, or no longer are; null if there is nothing to tell.</summary>
    public string? RecordingFailure => _recordingRefusal ?? _recording?.Failure;

    /// <summary>Why the water of a recorded game is not written beside it, or no longer is; null while it is.</summary>
    public string? WaterLogFailure => _waterLogRefusal ?? _waterLog?.Failure;

    /// <summary>
    /// The next failure of the recording or of its water that has not been told yet, worded for the log; null, as
    /// nearly always, if there is none. Cheap enough to ask every frame.
    /// </summary>
    public string? TakeRecordingWarning()
    {
        if (!_hasToldOfTheRecording && RecordingFailure is { } ofTheGame)
        {
            _hasToldOfTheRecording = true;
            return $"recording: the game is not recorded: {ofTheGame}";
        }

        if (!_hasToldOfTheWaterLog && WaterLogFailure is { } ofTheWater)
        {
            _hasToldOfTheWaterLog = true;
            return $"recording: the water is not written beside the game: {ofTheWater}";
        }

        return null;
    }

    /// <summary>The content the game was created with, presentation data included; nothing reads data/ again.</summary>
    public LoadedContent Content { get; }

    /// <summary>The map as the view draws it.</summary>
    public TerrainHeightLayout TerrainLayout { get; }

    /// <summary>What the roads tool evaluates a plan with: the rules of this game and the readers of a capture.</summary>
    public RoadToolWorld RoadWorld { get; }

    public ThreadedSimulationRunner Runner { get; }

    /// <summary>What the main thread drives once per frame; it never waits for the simulation.</summary>
    public GameClock Clock { get; }

    /// <summary>Takes seconds: the whole valley is generated, so it does not belong on the main thread.</summary>
    /// <exception cref="ContentLoadException">The data folder has errors, its time and control data among them.</exception>
    public static HostedGame Create(string dataFolder, string seed, HostServices host)
    {
        ArgumentNullException.ThrowIfNull(host);
        var loaded = BaseGameContent.LoadWithPresentation(dataFolder);
        ControlsBootstrap.Validate(loaded);
        var planner = new StepPlanner(
            TimeSettingsBootstrap.Settings(loaded), BaseGameContent.Time(loaded).WorldStepSeconds);
        var request = BaseGameContent.NewGame(loaded.Content, seed) with { WaterSolver = host.Water };
        var created = SessionCreation.Create(request);
        var session = created.Session
            ?? throw new InvalidOperationException($"No game was created: reason {created.Rejection}.");

        // A new game waits in pause once the valley has settled (ADR-0024 D5).
        planner.FinishSettling();
        return new HostedGame(session, loaded, ValleyTerrainFeed.LayoutOf(request.MapSizeM), planner, host);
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

    /// <summary>
    /// Closes the render thread first, so that a step waiting for it ends, then the runner, and the recording last:
    /// the thread of the runner writes it.
    /// </summary>
    public void Dispose()
    {
        Clock.Dispose();
        try
        {
            _waterLog?.Dispose();
        }
        finally
        {
            _recording?.Dispose();
        }
    }

    // A recording is a help for the developer: a folder that cannot be written does not keep anyone from playing.
    private static (GameRecordingWriter? Game, WaterDiagnosticsLog? Water, string? GameRefusal, string? WaterRefusal) Record(
        GameSession session, LoadedContent content, RecordingPlace? place)
    {
        if (place is null)
        {
            return (null, null, null, null);
        }

        GameRecordingWriter? recording = null;
        try
        {
            var parameters = BaseGameContent.Recording(content);
            recording = GameRecordingWriter.Create(
                place.Folder, place.Name, HeaderOf(session, content), parameters.RecordingsKept);
            session.RecordOrders(recording.Write);
            var water = WaterDiagnosticsLog.Start(recording.CompanionPath, session, parameters.WaterReportIntervalSteps);
            return (recording, water, null, null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Without the log of the water, the orders are recorded all the same.
            return recording is null ? (null, null, error.Message, null) : (recording, null, null, error.Message);
        }
    }

    private static GameRecordingHeader HeaderOf(GameSession session, LoadedContent content) => new(
        session.Seed,
        content.Content.Hash,
        typeof(HostedGame).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown",
        [.. session.Mods.Select(mod => $"{mod.Id}@{mod.Version}")]);

    // With the water on the processor no step waits for the render thread.
    private static void NoRenderThread()
    {
    }
}
