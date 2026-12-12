using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using TheGrass.Game.Text;

namespace TheGrass.Game;

/// <summary>
/// The autoload that mounts the game and keeps it (ADR-0029, D21): the engine side of <see cref="HostedGame"/>.
/// </summary>
public partial class SessionHost : Node
{
    private const int FailureExitCode = 1;

    private Task<HostedGame>? _creation;

    /// <summary>The game once it is created, paused; null until then.</summary>
    public HostedGame? Game { get; private set; }

    public override void _Ready()
    {
        var dataFolder = GameTexts.DataFolder();
        var seed = HostedGame.SeedFrom([.. OS.GetCmdlineArgs(), .. OS.GetCmdlineUserArgs()]);
        GD.Print($"session: creating, seed '{seed}'");

        // Off the main thread so that the window stays alive (ADR-0024 D3).
        _creation = Task.Run(() => HostedGame.Create(dataFolder, seed));
    }

    public override void _Process(double delta)
    {
        if (_creation is not { IsCompleted: true })
        {
            return;
        }

        SetProcess(false);
        if (_creation.Exception is { } failure)
        {
            Fail(failure.GetBaseException());
            return;
        }

        Game = _creation.Result;
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"session: created and paused at step {Game.Session.World.StepCount}"));
    }

    public override void _ExitTree()
    {
        if (Game is not null)
        {
            Game.Dispose();
            GD.Print("session: released");
            return;
        }

        // Quitting while the game is being created: it is released if it gets to exist.
        _creation?.ContinueWith(
            creation => creation.Result.Dispose(),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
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
