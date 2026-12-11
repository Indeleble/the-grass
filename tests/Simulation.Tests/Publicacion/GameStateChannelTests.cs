using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Session;
using Xunit;

namespace TheGrass.Simulation.Tests.Publicacion;

public sealed class GameStateChannelTests
{
    private static readonly GameSummary Summary = new()
    {
        Seed = "Río Seco 7",
        MapSizeM = 4_096,
        ExtinctionDate = default,
        DaysLived = 400,
        PeakPopulation = 31,
        Born = 19,
        Dead = 31,
        LastSettlerName = "Itzel",
        LastSettlerAgeYears = 61,
    };

    [Fact]
    public void A_new_channel_reads_no_game_with_nothing_else()
    {
        var read = new PublisherRegistry().View.GameState;

        Assert.Equal(GameStatus.NoGame, read.Status);
        Assert.Null(read.CreationPhase);
        Assert.Equal(new Ratio(0, 1), read.Progress);
        Assert.Null(read.Error);
        Assert.Null(read.Summary);
    }

    [Fact]
    public void The_view_reads_a_state_published_without_any_step_and_an_earlier_read_does_not_change()
    {
        var channel = new GameStateChannel();
        var view = new PublisherRegistry(gameState: channel).View;
        var before = view.GameState;

        channel.Publish(new GameStatePublication(GameStatus.Creating)
        {
            CreationPhase = "terrain",
            Progress = new Ratio(1, 4),
            Error = "creation.failed",
        });

        var after = view.GameState;
        Assert.Equal(GameStatus.Creating, after.Status);
        Assert.Equal("terrain", after.CreationPhase);
        Assert.Equal(new Ratio(1, 4), after.Progress);
        Assert.Equal("creation.failed", after.Error);
        Assert.Equal(GameStatus.NoGame, before.Status);
        Assert.Null(before.CreationPhase);
    }

    [Fact]
    public void A_finished_state_gives_the_same_summary_instance_on_every_read()
    {
        var channel = new GameStateChannel();

        channel.Publish(new GameStatePublication(GameStatus.Finished, Summary));

        Assert.Same(Summary, channel.Current.Summary);
        Assert.Same(channel.Current.Summary, channel.Current.Summary);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    public void The_bounds_of_the_progress_are_valid(long numerator, long denominator)
    {
        var publication = new GameStatePublication(GameStatus.Creating)
        {
            Progress = new Ratio(numerator, denominator),
        };

        Assert.Equal(new Ratio(numerator, denominator), publication.Progress);
    }

    [Theory]
    [InlineData(-1, 1_000)]
    [InlineData(1_001, 1_000)]
    public void A_progress_outside_zero_to_one_is_rejected(long numerator, long denominator) =>
        Assert.ThrowsAny<ArgumentException>(() => new GameStatePublication(GameStatus.Creating)
        {
            Progress = new Ratio(numerator, denominator),
        });

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.Creating)]
    [InlineData(GameStatus.InProgress)]
    public void A_summary_outside_a_finished_game_is_rejected(GameStatus status) =>
        Assert.ThrowsAny<ArgumentException>(() => new GameStatePublication(status, Summary));
}
