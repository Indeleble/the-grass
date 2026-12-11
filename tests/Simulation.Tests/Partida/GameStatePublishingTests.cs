using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;

namespace TheGrass.Simulation.Tests.Partida;

public sealed class GameStatePublishingTests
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

    // Every row of the table of transitions, in an order that can be walked.
    private static readonly GameStatus[] AllTransitions =
    [
        GameStatus.Creating,
        GameStatus.NoGame,
        GameStatus.Creating,
        GameStatus.InProgress,
        GameStatus.NoGame,
        GameStatus.Creating,
        GameStatus.InProgress,
        GameStatus.Finished,
        GameStatus.Creating,
        GameStatus.InProgress,
        GameStatus.Finished,
        GameStatus.NoGame,
    ];

    private readonly GameStateChannel _channel = new();

    [Fact]
    public void Every_transition_is_in_the_channel_when_the_change_returns()
    {
        var machine = Publishing();

        foreach (var next in AllTransitions)
        {
            Change(machine, next);

            Assert.Equal(next, _channel.Current.Status);
            Assert.Same(machine.Summary, _channel.Current.Summary);
        }
    }

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.InProgress)]
    public void A_rejected_change_publishes_nothing(GameStatus next)
    {
        var machine = Publishing();
        var before = _channel.Current;

        Assert.False(machine.TryChangeTo(next));
        Assert.False(machine.TryFinish(Summary));

        Assert.Same(before, _channel.Current);
    }

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.Creating)]
    [InlineData(GameStatus.InProgress)]
    [InlineData(GameStatus.Finished)]
    public void A_loaded_game_is_in_the_channel(GameStatus status)
    {
        var saved = new GameStateMachine();
        foreach (var next in AllTransitions.Take(8).TakeWhile(_ => saved.Status != status))
        {
            Change(saved, next);
        }

        var machine = Publishing();
        Change(machine, GameStatus.Creating);
        Change(machine, GameStatus.InProgress);

        Load(machine, SavableStateRoundTrip.Exported(saved));

        Assert.Equal(status, _channel.Current.Status);
        Assert.Same(machine.Summary, _channel.Current.Summary);
    }

    [Fact]
    public void A_failed_load_publishes_nothing()
    {
        var machine = Publishing();
        Change(machine, GameStatus.Creating);
        var before = _channel.Current;

        Assert.Throws<InvalidDataException>(() => Load(machine, [byte.MaxValue, 0]));

        Assert.Same(before, _channel.Current);
    }

    [Fact]
    public void The_state_written_for_the_hash_is_the_same_with_and_without_readers()
    {
        var quiet = new GameStateMachine();
        var watched = Publishing();

        foreach (var next in AllTransitions)
        {
            Change(quiet, next);
            Change(watched, next);

            Assert.Equal(next, _channel.Current.Status);
            Assert.Equal(
                SavableStateRoundTrip.Hashed(quiet),
                SavableStateRoundTrip.Hashed(watched));
        }
    }

    private GameStateMachine Publishing() => new(new GameStatePublisher(_channel));

    private static void Change(GameStateMachine machine, GameStatus next) =>
        Assert.True(next == GameStatus.Finished ? machine.TryFinish(Summary) : machine.TryChangeTo(next));

    private static void Load(GameStateMachine machine, byte[] saved)
    {
        machine.ImportState(new CanonicalReader(saved), machine.StateVersion, null!);
        machine.RebuildDerived(null!);
    }
}
