using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class PlayerCommandInboxTests
{
    private const long StepK = 40;
    private const int Malformed = -1;
    private static readonly ReasonCode Refused = new(1);

    // CA-C007-1 (CA-15c)
    [Fact]
    public void Withdraw_TheMiddleOfThreeQueuedOrders_AppliesTheOtherTwoInOrderSealedWithTheNextStep()
    {
        var game = new FakeGame();
        game.Queue.ApplyPending(StepK);
        var first = game.Inbox.Submit(new Order(1));
        var second = game.Inbox.Submit(new Order(2));
        var third = game.Inbox.Submit(new Order(3));

        Assert.True(game.Inbox.TryWithdraw(second));
        game.Queue.ApplyPending(StepK + 1);

        Assert.Equal([1, 3], game.Values());
        Assert.All(game.Applied, applied => Assert.Equal(StepK + 1, applied.Key.Step));
        Assert.Equal([first.Sequence, first.Sequence + 1], game.Applied.Select(applied => applied.Key.Sequence));
        Assert.Equal(third, game.OutcomeOf(third).Ticket);
        Assert.False(game.Queue.Outcomes.TryGet(second, out _));
    }

    // CA-C007-1: withdrawing leaves no trace in the state.
    [Fact]
    public void Withdraw_AnOrder_LeavesTheStateOfNeverHavingGivenIt()
    {
        var withdrawing = new FakeGame();
        withdrawing.Inbox.Submit(new Order(1));
        withdrawing.Inbox.TryWithdraw(withdrawing.Inbox.Submit(new Order(2)));
        withdrawing.Inbox.Submit(new Order(3));
        var never = new FakeGame();
        never.Inbox.Submit(new Order(1));
        never.Inbox.Submit(new Order(3));

        withdrawing.Queue.ApplyPending(StepK);
        never.Queue.ApplyPending(StepK);

        Assert.Equal(never.Values(), withdrawing.Values());
    }

    // CA-15c: the player's counter is part of what is saved, so a withdrawn order must not move it. It shows in
    // the key of the next order.
    [Fact]
    public void Withdraw_AnOrder_LeavesTheKeysAndTheCounterOfNeverHavingGivenIt()
    {
        var withdrawing = new FakeGame();
        withdrawing.Inbox.Submit(new Order(1));
        var withdrawn = withdrawing.Inbox.Submit(new Order(2));
        withdrawing.Inbox.Submit(new Order(3));
        withdrawing.Inbox.TryWithdraw(withdrawn);
        var never = new FakeGame();
        never.Inbox.Submit(new Order(1));
        never.Inbox.Submit(new Order(3));

        foreach (var game in new[] { withdrawing, never })
        {
            game.Queue.ApplyPending(StepK);
            game.Inbox.Submit(new Order(4));
            game.Queue.ApplyPending(StepK + 1);
        }

        Assert.Equal(never.Applied, withdrawing.Applied);
    }

    // CA-C007-2 (CA-15g)
    [Fact]
    public void Submit_DuringStepK_StaysQueuedAndWithdrawableUntilTheNextStepStarts()
    {
        var game = new FakeGame();
        var given = default(CommandTicket);
        game.WhileApplying = () => given = game.Inbox.Submit(new Order(2));
        game.Inbox.Submit(new Order(1));

        game.Queue.ApplyPending(StepK);

        Assert.Equal([1], game.Values());
        Assert.Equal(1, game.Inbox.QueuedCount);
        game.WhileApplying = null;
        game.Queue.ApplyPending(StepK + 1);
        Assert.Equal([1, 2], game.Values());
        Assert.Equal(StepK + 1, game.Applied[1].Key.Step);
        Assert.Equal(0, game.Inbox.QueuedCount);
        Assert.False(game.Inbox.TryWithdraw(given));
    }

    // CA-C007-2: sealed means from the start of its step, not from the moment it has applied.
    [Fact]
    public void Withdraw_AnOrderAlreadySealedButNotYetApplied_ReturnsFalse()
    {
        var game = new FakeGame();
        game.Inbox.Submit(new Order(1));
        var second = game.Inbox.Submit(new Order(2));
        var answers = new List<bool>();
        game.WhileApplying = () => answers.Add(game.Inbox.TryWithdraw(second));

        game.Queue.ApplyPending(StepK);

        Assert.Equal([false, false], answers);
        Assert.Equal([1, 2], game.Values());
    }

    [Fact]
    public void Submit_AfterASystemSentItsCommand_StillAppliesFirstAsThePlayer()
    {
        var game = new FakeGame();
        game.Queue.SinkForSystem("roads").Emit(new Order(1));
        var ticket = game.Inbox.Submit(new Order(2));

        game.Queue.ApplyPending(StepK);

        Assert.Equal([2, 1], game.Values());
        Assert.Equal(new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1), ticket);
    }

    [Fact]
    public void Apply_ARejectedPlayerOrder_GivesItsOutcomeAndCountsNothing()
    {
        var game = new FakeGame();
        var ticket = game.Inbox.Submit(new Order(FakeGame.Unwanted));

        game.Queue.ApplyPending(StepK);

        Assert.True(game.Queue.Outcomes.TryGet(ticket, out var outcome));
        Assert.Equal(new CommandOutcome(ticket, false, Refused, 0), outcome);
        Assert.Empty(game.Queue.Rejections.Entries());
    }

    // CA-C007-3
    [Fact]
    public void Deliver_ABatch_GivesConsecutiveSequencesAndOneOutcomeEach()
    {
        var game = new FakeGame();
        game.Inbox.Submit(new Order(1));
        var batch = game.Inbox.BeginBatch();
        batch.Add(new Order(2));
        batch.Add(new Order(FakeGame.Unwanted));
        batch.Add(new Order(4));
        Assert.Equal(1, game.Inbox.QueuedCount);

        var tickets = batch.Deliver();

        Assert.Equal(4, game.Inbox.QueuedCount);
        Assert.Equal([2L, 3L, 4L], tickets.Select(ticket => ticket.Sequence));
        game.Queue.ApplyPending(StepK);
        Assert.Equal([1, 2, 4], game.Values());
        Assert.Equal([true, false, true], tickets.Select(ticket => game.OutcomeOf(ticket).Applied));
    }

    // CA-C007-3: the invariant must hold however the two threads interleave.
    [Fact]
    public void Deliver_WhileAnotherThreadDrainsTheInbox_NeverSplitsABatchBetweenSteps()
    {
        // Large batches: with small ones the cut almost never falls inside one, and a split would go unnoticed.
        const int Batches = 50;
        const int BatchSize = 4_096;
        var game = new FakeGame();
        var delivered = new List<CommandTicket>();
        using var start = new Barrier(2);
        Exception? failure = null;
        var presentation = new Thread(() =>
        {
            start.SignalAndWait();

            // Kept for the test thread: an exception that escapes a thread takes the whole test run down.
            failure = Record.Exception(() =>
            {
                for (var index = 0; index < Batches; index++)
                {
                    var batch = game.Inbox.BeginBatch();
                    for (var order = 0; order < BatchSize; order++)
                    {
                        batch.Add(new Order(1));
                    }

                    delivered.AddRange(batch.Deliver());
                }
            });
        });
        var stepOf = new Dictionary<long, long>();
        var step = StepK;
        void RunStep()
        {
            var before = game.Applied.Count;
            game.Queue.ApplyPending(++step);
            foreach (var (_, key) in game.Applied.Skip(before))
            {
                var ticket = new CommandTicket(key.Origin, key.Emitter, key.Sequence);
                Assert.True(game.Queue.Outcomes.TryGet(ticket, out _));
                stepOf.Add(key.Sequence, key.Step);
            }
        }

        presentation.Start();
        start.SignalAndWait(TestContext.Current.CancellationToken);
        while (presentation.IsAlive)
        {
            RunStep();
        }

        presentation.Join();
        Assert.Null(failure);
        RunStep();

        Assert.Equal(Batches * BatchSize, stepOf.Count);
        Assert.All(delivered.Chunk(BatchSize), batch =>
        {
            Assert.Equal(batch[0].Sequence + BatchSize - 1, batch[^1].Sequence);
            Assert.Single(batch.Select(ticket => stepOf[ticket.Sequence]).Distinct());
        });
    }

    // CA-C007-4
    [Fact]
    public void Withdraw_TheDefaultTicketOrTheSameOneTwice_ReturnsFalse()
    {
        var game = new FakeGame();
        Assert.False(game.Inbox.TryWithdraw(default));
        var ticket = game.Inbox.Submit(new Order(1));

        Assert.False(game.Inbox.TryWithdraw(default));
        Assert.True(game.Inbox.TryWithdraw(ticket));
        Assert.False(game.Inbox.TryWithdraw(ticket));
        Assert.Equal(0, game.Inbox.QueuedCount);
    }

    [Fact]
    public void Withdraw_ASystemTicketWithAQueuedSequence_ReturnsFalse()
    {
        var game = new FakeGame();
        var ticket = game.Inbox.Submit(new Order(1));

        Assert.False(game.Inbox.TryWithdraw(ticket with { Origin = CommandOrigin.System }));
        Assert.Equal(1, game.Inbox.QueuedCount);
    }

    [Fact]
    public void Batch_AlreadyDelivered_RefusesMoreOrdersAndASecondDelivery()
    {
        var game = new FakeGame();
        var batch = game.Inbox.BeginBatch();
        batch.Add(new Order(1));
        batch.Deliver();

        Assert.Throws<InvalidOperationException>(() => batch.Add(new Order(2)));
        Assert.Throws<InvalidOperationException>(() => batch.Deliver());
        Assert.Equal(1, game.Inbox.QueuedCount);
    }

    [Fact]
    public void Deliver_AnEmptyBatch_LeavesNothingAndSpendsNoSequence()
    {
        var game = new FakeGame();

        var tickets = game.Inbox.BeginBatch().Deliver();

        Assert.Empty(tickets);
        Assert.Equal(0, game.Inbox.QueuedCount);
        Assert.Equal(1L, game.Inbox.Submit(new Order(1)).Sequence);
    }

    [Fact]
    public void Submit_AnOrderThatCannotBeSent_ThrowsAndSpendsNoSequence()
    {
        var game = new FakeGame();

        Assert.Throws<ArgumentException>(() => game.Inbox.Submit(new Order(Malformed)));
        Assert.Throws<ArgumentException>(() => game.Inbox.Submit(new SystemOnly(1)));
        Assert.Throws<InvalidOperationException>(() => game.Inbox.Submit(new Orphan(1)));

        Assert.Equal(0, game.Inbox.QueuedCount);
        Assert.Equal(1L, game.Inbox.Submit(new Order(1)).Sequence);
    }

    [Fact]
    public void Batch_WithAMalformedOrder_IsNeverDelivered()
    {
        var game = new FakeGame();
        var batch = game.Inbox.BeginBatch();
        batch.Add(new Order(1));

        Assert.Throws<ArgumentException>(() => batch.Add(new Order(Malformed)));

        Assert.Throws<InvalidOperationException>(() => batch.Add(new Order(2)));
        Assert.Throws<InvalidOperationException>(() => batch.Deliver());
        game.Queue.ApplyPending(StepK);
        Assert.Empty(game.Applied);
        Assert.Equal(1L, game.Inbox.Submit(new Order(3)).Sequence);
    }

    private sealed class FakeOwner;

    private readonly record struct Order(int Value) : ICommand<FakeOwner>;

    private readonly record struct SystemOnly(int Value) : ICommand<FakeOwner>;

    private readonly record struct Orphan(int Value) : ICommand<FakeOwner>;

    private sealed class FakeGame : ICommandHandler<Order>, ICommandHandler<SystemOnly>
    {
        public const int Unwanted = 999;

        public FakeGame()
        {
            var types = new CommandTypeRegistry();
            types.Register<Order, FakeOwner>(
                Declaration("journal.order", CommandOrigin.Player, CommandOrigin.System),
                (in Order order) => order.Value == Malformed ? "negative value" : null);
            types.Register<SystemOnly, FakeOwner>(
                Declaration("journal.system_only", CommandOrigin.System), (in SystemOnly _) => null);
            types.Register<Orphan, FakeOwner>(
                Declaration("journal.orphan", CommandOrigin.Player), (in Orphan _) => null);
            types.Close();

            Queue = new CommandQueue(types, new EmitterTable(["roads"], []));
            Queue.RegisterHandler<Order>(this);
            Queue.RegisterHandler<SystemOnly>(this);
        }

        public CommandQueue Queue { get; }

        public IPlayerCommandInbox Inbox => Queue.PlayerInbox;

        public List<(int Value, CommandKey Key)> Applied { get; } = [];

        public Action? WhileApplying { get; set; }

        public List<int> Values() => Applied.ConvertAll(applied => applied.Value);

        public CommandOutcome OutcomeOf(CommandTicket ticket)
        {
            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public CommandResult Validate(in Order command, in CommandContext context) =>
            command.Value == Unwanted ? new CommandResult(false, Refused) : new CommandResult(true, ReasonCode.None);

        public long Apply(in Order command, in CommandContext context)
        {
            Applied.Add((command.Value, context.Key));
            WhileApplying?.Invoke();
            return 0;
        }

        public CommandResult Validate(in SystemOnly command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in SystemOnly command, in CommandContext context) => 0;

        private static CommandDeclaration Declaration(string textId, params CommandOrigin[] origins) =>
            new(textId, 1, ApplyStage.General, [.. origins]);
    }
}
