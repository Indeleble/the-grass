using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using TheGrass.Content;
using TheGrass.Game;
using TheGrass.Presentation.Tests.Time;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Presentation.Tests.Hosting;

internal static class RepositoryData
{
    internal static string Find()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TheGrass.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, "data");
    }
}

/// <summary>What the host holds after starting (story montaje 013).</summary>
public sealed class HostedGameTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    // CA-MON013-1
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_HandsOverAGamePublishedWholeAndPausedAtStepZero()
    {
        using var game = Create();

        Assert.Equal(GameStatus.InProgress, game.Session.View.GameState.Status);
        Assert.True(game.Session.View.TryTakeNext(out var publication));
        game.Session.View.Release(publication);
        Assert.False(game.Runner.TryTakeResult(out _));
        Assert.Equal(0, game.Session.World.StepCount);
    }

    // CA-H019a-1: the content the game was created with, so that the view reads the presentation data from it.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_ExposesTheContentItWasCreatedWith()
    {
        using var game = Create();

        Assert.NotNull(game.Content);
        Assert.Equal(
            BaseGameContent.TerrainView(BaseGameContent.LoadWithPresentation(RepositoryData.Find())).UploadsPerFrameMax,
            BaseGameContent.TerrainView(game.Content).UploadsPerFrameMax);
    }

    // The map the view draws: square, with the cells of the grid and the chunks of the publication.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_ExposesTheLayoutOfTheMapTheViewDraws()
    {
        using var game = Create();
        var mapSizeM = Only<MapGenerationData>(game.Content.Content, MapGenerationBinding.Name).River.MapSizeM;
        var cells = mapSizeM * 1_000 / GridResolve.CellSizeMm;

        Assert.Equal(new TerrainHeightLayout(cells, cells, 16, GridResolve.CellSizeMm / 1_000f), game.TerrainLayout);
    }

    // CA-H025-1: the roads tool evaluates with the rules of the game, without reading data/ again.
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_ExposesTheRulesAndTheMapForTheRoadsTool()
    {
        using var game = Create();

        Assert.Same(game.Session.RoadPlanning.Rules, game.RoadWorld.Rules);
        Assert.Equal(game.Session.RoadPlanning.Shape, game.RoadWorld.Shape);
    }

    // CA-H007-1 and CA-H007-5: paused, the frames authorize nothing; resumed, the steps due at 1x are published.
    [Trait("Category", "Slow")]
    [Fact]
    public void Frames_AdvanceTheGameOnlyOnceResumed()
    {
        var time = new ManualTime();
        using var game = Create(time);
        for (var frame = 0; frame < 120; frame++)
        {
            time.Now += TimeSpan.FromSeconds(1);
            Assert.Empty(game.Clock.Frame());
        }

        game.Clock.Resume();
        var published = 0L;
        var watch = Stopwatch.StartNew();
        while (published < 3 && watch.Elapsed < Patience)
        {
            time.Now += TimeSpan.FromSeconds(1);
            published += game.Clock.Frame().Count;
            Thread.Sleep(10);
        }

        Assert.True(published >= 3, $"published {published} steps");
        Assert.True(game.Session.World.StepCount >= published);
    }

    // CA-H007-6: the clock of steps reads the calendar of the session, which starts at the start time of data/.
    [Trait("Category", "Slow")]
    [Fact]
    public void TheSession_OffersItsCalendar()
    {
        using var game = Create();

        Assert.Equal(6 * 3_600, game.Session.Calendar.DateAt(0).SecondOfDay);
    }

    // CA-MON013-4
    [Trait("Category", "Slow")]
    [Fact]
    public void Dispose_ClosesTheRunnerAndCanBeRepeated()
    {
        var game = Create();

        game.Dispose();
        game.Dispose();

        Assert.Throws<ObjectDisposedException>(() => game.Runner.Authorize(1));
    }

    // CA-HID045-3 (TD-515): the game closes the render thread while its runner is still open, so that a step waiting
    // for the render thread ends before the runner waits for it.
    [Trait("Category", "Slow")]
    [Fact]
    public void Dispose_ClosesTheRenderThreadBeforeTheRunner()
    {
        HostedGame? game = null;
        bool? runnerOpenAtClose = null;
        game = HostedGame.Create(
            RepositoryData.Find(), "1", new HostServices(new ManualTime(), CloseRenderThread: () => runnerOpenAtClose = IsOpen(game!.Runner)));

        game.Dispose();

        Assert.True(runnerOpenAtClose);
    }

    // CA-MON013-2: the schedule SimCli refuses is refused here with the same errors.
    [Fact]
    public void Create_WithAScheduleOffTheDayBands_FailsWithTheErrorsOfTheContent()
    {
        var folder = Directory.CreateTempSubdirectory("thegrass-host-");
        try
        {
            DataCopy.Of(RepositoryData.Find(), folder.FullName);
            var schedule = Path.Combine(folder.FullName, NeedsDefinitionValidator.ScheduleDataPath);
            File.WriteAllText(schedule, File.ReadAllText(schedule).Replace("17:00", "16:00", StringComparison.Ordinal));
            var expected = Assert.Throws<ContentLoadException>(() => BaseGameContent.Load(folder.FullName));

            var failure = Assert.Throws<ContentLoadException>(() => HostedGame.Create(folder.FullName, "1", new(new ManualTime())));

            Assert.Equal(expected.Errors.Select(error => $"error: {error}"), HostedGame.Describe(failure));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void Describe_AFailureThatIsNotOfTheContent_GivesItsMessage() =>
        Assert.Equal(["error: broken"], HostedGame.Describe(new InvalidOperationException("broken")));

    // The arguments are separated by '|'.
    [Theory]
    [InlineData("--seed|river", "river")]
    [InlineData("--pseudo|--seed| river ", "river")]
    [InlineData("", HostedGame.DevelopmentSeed)]
    [InlineData("--seed", HostedGame.DevelopmentSeed)]
    [InlineData("--seed|  ", HostedGame.DevelopmentSeed)]
    public void SeedFrom_TakesTheSeedOfTheCommandLineOrThatOfDevelopment(string arguments, string seed) =>
        Assert.Equal(seed, HostedGame.SeedFrom(arguments.Split('|')));

    // What each host would otherwise read from data/ on its own.
    [Fact]
    public void NewGame_AsksForTheMapSizeAndTheWaterDelayOfTheData()
    {
        var content = BaseGameContent.Load(RepositoryData.Find());

        var request = BaseGameContent.NewGame(content, "river");

        Assert.Equal("river", request.Seed);
        Assert.Same(content, request.Content);
        Assert.Equal(Only<MapGenerationData>(content, MapGenerationBinding.Name).River.MapSizeM, request.MapSizeM);
        Assert.Equal(
            Only<WaterCoreParameters>(content, WaterCoreBinding.Name).ReadDelaySteps, request.DeferredDelaySteps);
    }

    private static HostedGame Create(ManualTime? time = null) =>
        HostedGame.Create(RepositoryData.Find(), "1", new HostServices(time ?? new ManualTime()));

    private static bool IsOpen(ThreadedSimulationRunner runner)
    {
        try
        {
            runner.TryTakeResult(out _);
            return true;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private static T Only<T>(ContentSet content, string table)
        where T : class, IContentRecord
    {
        var records = (IContentTable<T>)content.Tables[table];
        return records.Get(records.IdOf(table));
    }
}
