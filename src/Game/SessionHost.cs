using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using TheGrass.Content;
using TheGrass.Game.Text;
using TheGrass.WaterGpu;

namespace TheGrass.Game;

/// <summary>
/// The autoload that mounts the game and keeps it (ADR-0029, D21): the engine side of <see cref="HostedGame"/>.
/// The water of the game runs on the GPU, its calls on the render thread (hydrology 029e).
/// </summary>
public partial class SessionHost : Node
{
    private const int FailureExitCode = 1;

    // Technical value: a read of the device arrives within the frames it keeps in flight (2 or 3); far more than
    // that means a lost device, and quitting is not held for it.
    private const int FramesToSettleTheWater = 30;

    // Part of the layout on disk, beside the saves of ADR-0025 D1: not a design value.
    private const string RecordingsFolderPath = "user://recordings";

    private readonly GpuRenderThread _renderThread = new();
    private GpuWaterPort? _water;
    private Task<HostedGame>? _creation;

    // None until the game is created: the pump then runs a substep a frame, if there is any.
    private double _solverBudgetMs;

    /// <summary>The game once it is created, paused; null until then.</summary>
    public HostedGame? Game { get; private set; }

    /// <summary>The texture of the water of the game to draw (render 026); null without GPU water.</summary>
    public WaterSurfaceTexture? WaterSurface => _water?.Surface;

    public override void _Ready()
    {
        var dataFolder = GameTexts.DataFolder();
        var seed = HostedGame.SeedFrom([.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()]);
        GD.Print($"session: creating, seed '{seed}'");

        // Off the main thread so that the window stays alive (ADR-0024 D3); the GPU solver is made on the render
        // thread meanwhile.
        var water = new GpuWaterPort(_renderThread, splitsSteps: true);
        _water = water;
        var host = new HostServices(new EngineRealTime(), water.Solver, _renderThread.Close, NewRecording());
        _creation = Task.Run(() => HostedGame.Create(dataFolder, seed, host));
    }

    /// <summary>Resumes the game; for now by this method, until the pause key arrives (herramientas 018).</summary>
    public void Resume() => Game?.Clock.Resume();

    /// <summary>Pauses the game; for now by this method, until the pause key arrives (herramientas 018).</summary>
    public void Pause() => Game?.Clock.Pause();

    public override void _Process(double delta)
    {
        if (Game is not null)
        {
            Advance(Game);
            WarnOfTheRecording(Game);

            // The substeps of the water that fit in the frame (hydrology 046b), before they are painted.
            _water?.Pump(_solverBudgetMs);

            // Once per frame, not per step: at 50x a frame runs several steps and the render shows one (render 024).
            _water?.RefreshSurface();
        }
        else if (_creation is { IsCompleted: true })
        {
            TakeTheCreatedGame(_creation);
        }
        else
        {
            // A creation that waited for the water would otherwise never end.
            _water?.Pump(_solverBudgetMs);
        }
    }

    public override void _ExitTree()
    {
        // First, so that a step or a creation waiting for the render thread, which is this one, ends.
        _renderThread.Close();
        if (Game is not null)
        {
            Game.Dispose();
            WarnOfTheRecording(Game);
            ReleaseTheWater();
            SettleTheWater();
            GD.Print("session: released");
            return;
        }

        // Quitting while the game is being created: it is released if it gets to exist.
        _creation?.ContinueWith(
            creation => creation.Result.Dispose(),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
        SettleTheWater();
    }

    // The clock never waits for the simulation (TD-484); a step that failed stops the game, as SimCli does.
    private void Advance(HostedGame game)
    {
        try
        {
            game.Clock.Frame();
        }
        catch (InvalidOperationException failure)
        {
            SetProcess(false);
            Fail(failure.InnerException ?? failure);
        }
    }

    private void TakeTheCreatedGame(Task<HostedGame> creation)
    {
        if (creation.Exception is { } failure)
        {
            SetProcess(false);
            Fail(failure.GetBaseException());
            return;
        }

        Game = creation.Result;
        _solverBudgetMs = BaseGameContent.WaterView(Game.Content).SolverGpuBudgetMsPerFrame;
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"session: created and paused at step {Game.Session.World.StepCount}"));
        TellTheRecording(Game);
        WarnIfTheWaterIsOnTheProcessor();
    }

    // The date sorts the files by age, down to the second; ':' is not valid in a file name.
    private static RecordingPlace NewRecording() => new(
        ProjectSettings.GlobalizePath(RecordingsFolderPath),
        Time.GetDatetimeStringFromSystem().Replace(":", "-", StringComparison.Ordinal));

    private static void TellTheRecording(HostedGame game)
    {
        if (game.RecordingPath is { } path)
        {
            GD.Print($"recording: {path}");
        }
    }

    // In the frame a failure appears, and not only on quitting: a game that crashes would never tell it.
    private static void WarnOfTheRecording(HostedGame game)
    {
        while (game.TakeRecordingWarning() is { } warning)
        {
            GD.PushWarning(warning);
        }
    }

    // D71 and D80: without a GPU that can compute the water, the game goes on with the twin and says so.
    // [PREGUNTA: aplicada la recomendada: the text of GpuWaterSolver in an alert, as Fail does, until there is a
    // screen of warnings with its texts in data/locale (ADR-0027)]
    private void WarnIfTheWaterIsOnTheProcessor()
    {
        if (_water?.Warning is { } warning)
        {
            GD.PushWarning($"water: on the processor: {warning}");
            OS.Alert(warning);
        }
    }

    // On the render thread, the main one by default; with a render thread of its own, closed by now, the GPU
    // solver is left to the engine.
    private void ReleaseTheWater()
    {
        try
        {
            _water?.Dispose();
        }
        catch (OperationCanceledException)
        {
            GD.PushWarning("water: the GPU solver was not released, its render thread was closed");
        }
    }

    // TD-514: a call the engine makes into the water after it has shut .NET down ends the process with an access
    // violation, so every call it owes is made now.
    private void SettleTheWater()
    {
        if (_water is { } water && !water.SettleOwedCalls(FramesToSettleTheWater))
        {
            GD.PushWarning($"water: the engine still owes {water.OwedCalls} calls to the GPU water on quitting");
        }
    }

    private void Fail(Exception failure)
    {
        var lines = HostedGame.Describe(failure);
        foreach (var line in lines)
        {
            GD.PushError(line);
        }

        OS.Alert(string.Join('\n', lines));
        GetTree().Quit(FailureExitCode);
    }
}
