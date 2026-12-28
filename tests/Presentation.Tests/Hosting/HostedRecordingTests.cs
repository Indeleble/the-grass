using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using TheGrass.Content;
using TheGrass.Content.Saves;
using TheGrass.Game;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Presentation.Tests.Hosting;

/// <summary>The host records the game it creates (story montaje 046).</summary>
public sealed class HostedRecordingTests : IDisposable
{
    private const string Seed = "river";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("thegrass-hosted-recording-");

    public void Dispose() => _folder.Delete(recursive: true);

    // CA-H046M-1 and 2: one game, as each takes seconds to create.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_StartsARecordingThatHoldsEachOrderWhileTheGameRuns()
    {
        var time = new ManualTime();
        using var game = Create(time, Path.Combine(_folder.FullName, "recordings"));

        Assert.Equal(Path.Combine(_folder.FullName, "recordings", "now.tgrec"), game.RecordingPath);
        Assert.Null(game.RecordingFailure);
        Assert.Null(game.WaterLogFailure);
        Assert.Null(game.TakeRecordingWarning());
        var started = GameRecording.Read(game.RecordingPath!);
        Assert.Equal((Seed, BaseGameContent.Load(RepositoryData.Find()).Hash), (started.Header.Seed, started.Header.DataHash));
        Assert.NotEmpty(started.Header.Build);
        Assert.Empty(started.Orders);

        game.Session.PlayerInbox.Submit(new SetWorkdayCommand(1, 8 * 3_600, 16 * 3_600));
        RunAStep(game, time);

        Assert.NotEmpty(GameRecording.Read(game.RecordingPath!).Orders);

        // CA-H047M-6: the log of the water is beside it from the start.
        Assert.True(File.Exists(Path.Combine(_folder.FullName, "recordings", "now.water.log")));
    }

    // CA-H046M-5: a file where the folder should be.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_WhereNothingCanBeWritten_GivesTheGameAndSaysWhy()
    {
        var taken = Path.Combine(_folder.FullName, "taken");
        File.WriteAllText(taken, string.Empty);

        using var game = Create(new ManualTime(), taken);

        Assert.Null(game.RecordingPath);
        Assert.NotNull(game.RecordingFailure);
        Assert.Null(game.WaterLogFailure);
        Assert.Equal($"recording: the game is not recorded: {game.RecordingFailure}", game.TakeRecordingWarning());
        Assert.Null(game.TakeRecordingWarning());
        Assert.Equal(0, game.Session.World.StepCount);
    }

    // CA-H046M-5: a folder where the file of the water should be. The orders are recorded all the same.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_WhereOnlyTheWaterCannotBeWritten_RecordsTheGameAndTellsOfTheWaterOnce()
    {
        Directory.CreateDirectory(Path.Combine(_folder.FullName, "now.water.log"));

        using var game = Create(new ManualTime(), _folder.FullName);

        Assert.NotNull(game.RecordingPath);
        Assert.Null(game.RecordingFailure);
        Assert.NotNull(game.WaterLogFailure);
        Assert.Equal(
            $"recording: the water is not written beside the game: {game.WaterLogFailure}", game.TakeRecordingWarning());
        Assert.Null(game.TakeRecordingWarning());
    }

    private static HostedGame Create(ManualTime time, string folder) =>
        HostedGame.Create(
            RepositoryData.Find(), Seed, new HostServices(time, Recording: new RecordingPlace(folder, "now")));

    private static void RunAStep(HostedGame game, ManualTime time)
    {
        game.Clock.Resume();
        var watch = Stopwatch.StartNew();
        while (game.Session.World.StepCount == 0 && watch.Elapsed < Patience)
        {
            time.Now += TimeSpan.FromSeconds(1);
            game.Clock.Frame();
            Thread.Sleep(10);
        }

        Assert.NotEqual(0, game.Session.World.StepCount);
    }
}
