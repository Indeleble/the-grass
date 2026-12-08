using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class OrderLogTests
{
    private const long StepK = 40;
    private const int WorldStepSeconds = 60;

    private static readonly ReasonCode MissingNode = new(1);
    private static readonly ReasonCode OwnerRefused = new(2);
    private static readonly OrderResult Accepted = new(true, ReasonCode.None, 0);

    // CA-C008-1 (CA-15b)
    [Fact]
    public void Apply_OrdersAndCommandsOfASystemAndAMod_LogsOnlyTheOrdersWithStepSequenceAndResult()
    {
        var game = new FakeGame();
        game.Mod.Emit(new CreateNode(1));
        game.Inbox.Submit(new CreateNode(2));
        game.System.Emit(new CreateNode(3));
        game.Queue.ApplyPending(StepK);
        game.Inbox.Submit(new JoinNode(9));

        game.Queue.ApplyPending(StepK + 1);

        Assert.Equal(
            [
                new LoggedOrder<CreateNode>(StepK, 1, new CreateNode(2), new OrderResult(true, ReasonCode.None, 2)),
                new LoggedOrder<JoinNode>(StepK + 1, 2, new JoinNode(9), new OrderResult(false, MissingNode, 0)),
            ],
            game.Log);
    }

    // CA-23h (c1)
    [Fact]
    public void Apply_ASystemCommandThatAppliesAndOneThatIsRejected_LogsNeither()
    {
        var game = new FakeGame();
        game.System.Emit(new CreateNode(1));
        game.System.Emit(new JoinNode(9));

        game.Queue.ApplyPending(StepK);

        Assert.Empty(game.Log);
    }

    // CA-C008-2 (CA-15f a1, a2)
    [Fact]
    public void Apply_AnOrderThatDependsOnAFailedOne_LogsBothAsRejectedInOrderAndChangesNothing()
    {
        var game = new FakeGame { Refused = 5 };
        game.Inbox.Submit(new CreateNode(5));
        game.Inbox.Submit(new JoinNode(5));

        game.Queue.ApplyPending(StepK);

        Assert.Empty(game.State);
        Assert.Equal(
            [
                new LoggedOrder<CreateNode>(StepK, 1, new CreateNode(5), new OrderResult(false, OwnerRefused, 0)),
                new LoggedOrder<JoinNode>(StepK, 2, new JoinNode(5), new OrderResult(false, MissingNode, 0)),
            ],
            game.Log);
    }

    // CA-C008-2 (CA-15f e): the sequence logged is the one of the key, not the number of the ticket.
    [Fact]
    public void Apply_WithTheFirstOrderWithdrawn_LogsOnlyTheSecondWithTheSequenceOfItsKey()
    {
        var game = new FakeGame { Refused = 5 };
        var first = game.Inbox.Submit(new CreateNode(5));
        game.Inbox.Submit(new JoinNode(5));
        game.Inbox.TryWithdraw(first);

        game.Queue.ApplyPending(StepK);

        Assert.Equal(
            [new LoggedOrder<JoinNode>(StepK, 1, new JoinNode(5), new OrderResult(false, MissingNode, 0))],
            game.Log);
    }

    [Fact]
    public void Apply_AnOrderDiscardedWithItsTrip_LogsItAsRejected()
    {
        var game = new FakeGame();
        var broken = new Transfer(1_000, new TripId(1), 9);
        var discarded = new Transfer(2_000, new TripId(1), 9);
        game.Inbox.Submit(broken);
        game.Inbox.Submit(discarded);

        game.Queue.ApplyPending(StepK);

        Assert.Equal(
            [
                new LoggedOrder<Transfer>(StepK, 1, broken, new OrderResult(false, MissingNode, 0)),
                new LoggedOrder<Transfer>(
                    StepK, 2, discarded, new OrderResult(false, RejectionReasons.TripDiscarded, 0)),
            ],
            game.Log);
    }

    // The terrain stage applies first, but a replay has to give the orders back as they were given.
    [Fact]
    public void Apply_OrdersOfBothStagesInOneStep_LogsThemInTheOrderGiven()
    {
        var game = new FakeGame();
        game.Inbox.Submit(new CreateNode(1));
        game.Inbox.Submit(new Dig(2));
        game.Inbox.Submit(new CreateNode(3));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["dig 2", "create 1", "create 3"], game.State);
        Assert.Equal([1L, 2L, 3L], game.Log.Select(order => order.Sequence));
    }

    // CA-C008-3 (CA-15, CA-15b, CA-15f c)
    [Fact]
    public void Replay_FromTheSameInitialState_AppliesEachOrderInItsStepWithTheSameResult()
    {
        var original = new FakeGame { Refused = 5 };
        RunWithAMod(original, step =>
        {
            if (step == StepK + 1)
            {
                original.Inbox.Submit(new CreateNode(5));
                original.Inbox.Submit(new JoinNode(5));
                var withdrawn = original.Inbox.Submit(new CreateNode(6));
                original.Inbox.Submit(new CreateNode(7));
                original.Inbox.Submit(new Dig(8));
                original.Inbox.TryWithdraw(withdrawn);
            }
            else if (step == StepK + 3)
            {
                original.Inbox.Submit(new JoinNode(7));
            }
        });
        var repeated = new FakeGame { Refused = 5 };
        var replay = new OrderLogReplay(original.Log);

        RunWithAMod(repeated, step => replay.FeedStep(step, repeated.Inbox));

        Assert.Equal(5, original.Log.Count);
        Assert.Equal(original.Log, repeated.Log);
        Assert.Equal(original.State, repeated.State);
    }

    // Value type
    [Theory]
    [InlineData(StepK - 1, 3)]
    [InlineData(StepK, 2)]
    [InlineData(StepK + 1, 1)]
    public void Replay_ALogWhoseStepGoesBackOrSequenceDoesNotGrow_IsRefused(long step, long sequence)
    {
        LoggedOrder[] orders = [Logged(StepK, 2), Logged(step, sequence)];

        Assert.Throws<InvalidOperationException>(() => new OrderLogReplay(orders));
    }

    [Fact]
    public void Replay_AnEmptyLog_GivesNoOrder()
    {
        var game = new FakeGame();
        var replay = new OrderLogReplay([]);

        replay.FeedStep(StepK, game.Inbox);

        Assert.Equal(0, game.Inbox.QueuedCount);
    }

    // Otherwise the order would wait for ever and the replay would drift in silence.
    [Fact]
    public void FeedStep_PastTheStepOfAnOrderNeverFed_Throws()
    {
        var game = new FakeGame();
        var replay = new OrderLogReplay([Logged(StepK, 1)]);

        Assert.Throws<InvalidOperationException>(() => replay.FeedStep(StepK + 1, game.Inbox));
        Assert.Equal(0, game.Inbox.QueuedCount);
    }

    private static LoggedOrder<CreateNode> Logged(long step, long sequence) =>
        new(step, sequence, new CreateNode(1), Accepted);

    // The mod sends one command per step in every run, and none of them is in the log.
    private static void RunWithAMod(FakeGame game, Action<long> beforeStep)
    {
        for (var step = StepK; step <= StepK + 4; step++)
        {
            beforeStep(step);
            game.Queue.ApplyPending(step);
            game.Mod.Emit(new CreateNode(100 + game.State.Count));
        }
    }

    private sealed class FakeOwner;

    private readonly record struct CreateNode(int Node) : ICommand<FakeOwner>;

    private readonly record struct JoinNode(int Node) : ICommand<FakeOwner>;

    private readonly record struct Dig(int Cell) : ICommand<FakeOwner>;

    private readonly record struct Transfer(int InstantMs, TripId Trip, int Node)
        : ICommand<FakeOwner>, ITimedCommand;

    private sealed class FakeGame
        : ICommandHandler<CreateNode>, ICommandHandler<JoinNode>, ICommandHandler<Dig>, ICommandHandler<Transfer>
    {
        private readonly HashSet<int> _nodes = [];

        public FakeGame()
        {
            var types = new CommandTypeRegistry(WorldStepSeconds);
            types.Register<CreateNode, FakeOwner>(Declaration("roads.create_node"), (in CreateNode _) => null);
            types.Register<JoinNode, FakeOwner>(Declaration("roads.join_node"), (in JoinNode _) => null);
            types.Register<Dig, FakeOwner>(Declaration("terrain.dig", ApplyStage.Terrain), (in Dig _) => null);
            types.Register<Transfer, FakeOwner>(Declaration("resources.transfer"), (in Transfer _) => null);
            types.Close();

            Queue = new CommandQueue(types, new EmitterTable(["roads"], ["a_mod"]));
            Queue.RegisterHandler<CreateNode>(this);
            Queue.RegisterHandler<JoinNode>(this);
            Queue.RegisterHandler<Dig>(this);
            Queue.RegisterHandler<Transfer>(this);
        }

        public CommandQueue Queue { get; }

        public IPlayerCommandInbox Inbox => Queue.PlayerInbox;

        public ICommandSink System => Queue.SinkForSystem("roads");

        public ICommandSink Mod => Queue.SinkForMod("a_mod");

        public IReadOnlyList<LoggedOrder> Log => Queue.OrderLog.Orders;

        public int? Refused { get; init; }

        // What changed, in the order it changed.
        public List<string> State { get; } = [];

        public CommandResult Validate(in CreateNode command, in CommandContext context) =>
            command.Node == Refused ? new CommandResult(false, OwnerRefused) : new CommandResult(true, ReasonCode.None);

        public long Apply(in CreateNode command, in CommandContext context)
        {
            _nodes.Add(command.Node);
            State.Add($"create {command.Node}");
            return command.Node;
        }

        public CommandResult Validate(in JoinNode command, in CommandContext context) => Existing(command.Node);

        public long Apply(in JoinNode command, in CommandContext context)
        {
            State.Add($"join {command.Node}");
            return 0;
        }

        public CommandResult Validate(in Dig command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Dig command, in CommandContext context)
        {
            State.Add($"dig {command.Cell}");
            return 0;
        }

        public CommandResult Validate(in Transfer command, in CommandContext context) => Existing(command.Node);

        public long Apply(in Transfer command, in CommandContext context) => 0;

        private CommandResult Existing(int node) =>
            _nodes.Contains(node) ? new CommandResult(true, ReasonCode.None) : new CommandResult(false, MissingNode);

        private static CommandDeclaration Declaration(string textId, ApplyStage stage = ApplyStage.General) =>
            new(textId, 1, stage, [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);
    }
}
