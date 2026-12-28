using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

/// <summary>The orders told as they apply, and a replay compared with its log (story montaje 044).</summary>
public sealed class OrderRecordingTests
{
    private const long Step = 7;
    private const int Broken = 13;

    // CA-H044M-1
    [Fact]
    public void Apply_AnOrder_IsRecordedBeforeItsOwnerIsAskedAndAgainWithItsResult()
    {
        var game = new Game();
        game.Queue.PlayerInbox.Submit(new Plant(3));

        game.Queue.ApplyPending(Step);

        Assert.Equal(["recorded", "asked", "recorded"], game.Events);
        Assert.Equal(
            [
                new LoggedOrder<Plant>(Step, 1, new Plant(3), OrderResult.Unknown),
                new LoggedOrder<Plant>(Step, 1, new Plant(3), new OrderResult(true, ReasonCode.None, 3)),
            ],
            game.Recorded);
    }

    // CA-H044M-1 (TD-257)
    [Fact]
    public void Apply_AnOrderWhoseOwnerThrows_IsAlreadyRecorded()
    {
        var game = new Game();
        game.Queue.PlayerInbox.Submit(new Plant(Broken));

        Assert.Throws<InvalidOperationException>(() => game.Queue.ApplyPending(Step));

        Assert.Equal([new LoggedOrder<Plant>(Step, 1, new Plant(Broken), OrderResult.Unknown)], game.Recorded);
    }

    // CA-H044M-2
    [Fact]
    public void Apply_CommandsOfASystemAndAMod_AreNotRecorded()
    {
        var game = new Game();
        game.Queue.PlayerInbox.Submit(new Plant(1));
        game.Queue.SinkForSystem("fields").Emit(new Plant(2));
        game.Queue.SinkForMod("a_mod").Emit(new Plant(3));

        game.Queue.ApplyPending(Step);

        Assert.Equal(2, game.Recorded.Count);
        Assert.All(game.Recorded, order => Assert.Equal(new Plant(1), ((LoggedOrder<Plant>)order).Command));
    }

    // CA-H044M-4 (TD-258)
    [Fact]
    public void Differences_OfAReplayThatGivesTheSame_AreNone()
    {
        var log = LogOf(new OrderResult(true, ReasonCode.None, 5));

        var (replay, replayed) = Replayed(log);

        Assert.Empty(replay.DifferencesIn(replayed));
        Assert.Equal((1, 0), (replay.FedCount, replay.LeftCount));
    }

    // CA-H044M-4
    [Fact]
    public void Differences_OfAnOrderWithAnotherResult_NameItAndBothResults()
    {
        var recorded = new OrderResult(false, new ReasonCode(4), 0);

        var (replay, replayed) = Replayed(LogOf(recorded));

        Assert.Equal(
            [new OrderDifference(Step, 1, recorded, new OrderResult(true, ReasonCode.None, 5))],
            replay.DifferencesIn(replayed));
    }

    // CA-H044M-4: an order fed that never applied.
    [Fact]
    public void Differences_OfAnOrderThatIsNotInTheReplayedLog_HaveNoReplayedResult()
    {
        var recorded = new OrderResult(true, ReasonCode.None, 5);
        var (replay, _) = Replayed(LogOf(recorded));

        Assert.Equal([new OrderDifference(Step, 1, recorded, null)], replay.DifferencesIn(new Game().Queue.OrderLog));
    }

    // An order of a later step has not been asked for yet.
    [Fact]
    public void Differences_OfAnOrderNotFedYet_AreNone()
    {
        var replay = new OrderLogReplay(LogOf(OrderResult.Unknown));

        Assert.Empty(replay.DifferencesIn(new Game().Queue.OrderLog));
        Assert.Equal((0, 1, 0), (replay.FedCount, replay.LeftCount, replay.WithoutResultCount));
    }

    // The game ended between the two times the order was recorded: nobody knows what it gave.
    [Fact]
    public void Differences_OfAnOrderRecordedWithoutItsResult_AreNoneAndItIsCounted()
    {
        var (replay, replayed) = Replayed(LogOf(OrderResult.Unknown));

        Assert.Empty(replay.DifferencesIn(replayed));
        Assert.Equal((1, 1), (replay.FedCount, replay.WithoutResultCount));
    }

    // Even without a result to compare, an order that was fed has to be in the other log.
    [Fact]
    public void Differences_OfAnOrderWithoutItsResultThatIsNotInTheReplayedLog_NameIt()
    {
        var (replay, _) = Replayed(LogOf(OrderResult.Unknown));

        Assert.Equal(
            [new OrderDifference(Step, 1, OrderResult.Unknown, null)],
            replay.DifferencesIn(new Game().Queue.OrderLog));
    }

    private static LoggedOrder[] LogOf(OrderResult result) => [new LoggedOrder<Plant>(Step, 1, new Plant(5), result)];

    private static (OrderLogReplay Replay, OrderLog Replayed) Replayed(LoggedOrder[] log)
    {
        var game = new Game();
        var replay = new OrderLogReplay(log);
        replay.FeedStep(Step, game.Queue.PlayerInbox);
        game.Queue.ApplyPending(Step);
        return (replay, game.Queue.OrderLog);
    }

    private sealed class Field;

    private readonly record struct Plant(int Cell) : ICommand<Field>;

    private sealed class Game : ICommandHandler<Plant>
    {
        public Game()
        {
            var types = new CommandTypeRegistry(worldStepSeconds: 60);
            types.Register<Plant, Field>(
                new CommandDeclaration(
                    "fields.plant", 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]),
                (in Plant _) => null);
            types.Close();
            Queue = new CommandQueue(types, new EmitterTable(["fields"], ["a_mod"]))
            {
                OrderRecorder = order =>
                {
                    Events.Add("recorded");
                    Recorded.Add(order);
                },
            };
            Queue.RegisterHandler(this);
        }

        public CommandQueue Queue { get; }

        public List<string> Events { get; } = [];

        public List<LoggedOrder> Recorded { get; } = [];

        public CommandResult Validate(in Plant command, in CommandContext context)
        {
            Events.Add("asked");
            return command.Cell == Broken
                ? throw new InvalidOperationException("broken")
                : new CommandResult(true, ReasonCode.None);
        }

        public long Apply(in Plant command, in CommandContext context) => command.Cell;
    }
}
