using System;
using System.IO;
using System.Linq;
using TheGrass.Content;
using TheGrass.Game;
using TheGrass.Simulation.Content;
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
    // CA-MON013-1
    [Trait("Category", "Slow")]
    [Fact]
    public void Create_HandsOverAGamePublishedWholeAndPausedAtStepZero()
    {
        using var game = HostedGame.Create(RepositoryData.Find(), "1");

        Assert.Equal(GameStatus.InProgress, game.Session.View.GameState.Status);
        Assert.True(game.Session.View.TryTakeNext(out var publication));
        game.Session.View.Release(publication);
        Assert.False(game.Runner.TryTakeResult(out _));
        Assert.Equal(0, game.Session.World.StepCount);
    }

    // CA-MON013-4
    [Trait("Category", "Slow")]
    [Fact]
    public void Dispose_ClosesTheRunnerAndCanBeRepeated()
    {
        var game = HostedGame.Create(RepositoryData.Find(), "1");

        game.Dispose();
        game.Dispose();

        Assert.Throws<ObjectDisposedException>(() => game.Runner.Authorize(1));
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

            var failure = Assert.Throws<ContentLoadException>(() => HostedGame.Create(folder.FullName, "1"));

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

    private static T Only<T>(ContentSet content, string table)
        where T : class, IContentRecord
    {
        var records = (IContentTable<T>)content.Tables[table];
        return records.Get(records.IdOf(table));
    }
}
