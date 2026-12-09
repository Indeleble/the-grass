using System;
using System.Collections.Generic;
using TheGrass.ModApi;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Mods;
using Xunit;

namespace TheGrass.Simulation.Tests.Mods;

public class ModCommandBridgeTests
{
    private const string ModA = "author.alpha";
    private const string ModB = "author.beta";
    private const long StepK = 40;
    private const int NoRoom = 7;
    private const string NoRoomId = "no_room";

    [Fact]
    public void Emit_InsideACall_HoldsTheCommandAndSendsItAsTheModOnCommit()
    {
        var game = new FakeGame();
        ModCommandTicket ticket;

        using (var call = game.Open(ModB))
        {
            ticket = game.Bridge(ModB).Emit(new Order(0, 1));
            game.Queue.ApplyPending(StepK);
            Assert.Empty(game.Applied);
            call.Commit();
        }

        game.Queue.ApplyPending(StepK + 1);

        var emitter = game.Emitters.OfMod(ModB);
        var key = new CommandKey(StepK + 1, ApplyStage.General, 0, CommandOrigin.Mod, emitter, ticket.Sequence);
        Assert.Equal([key], game.Applied);
        Assert.Equal(ModB, ticket.ModId);
    }

    [Fact]
    public void Emit_SeveralTimes_GivesADifferentTicketEachTime()
    {
        var game = new FakeGame();
        var tickets = new HashSet<ModCommandTicket>();

        game.Call(ModA, mod =>
        {
            tickets.Add(mod.Emit(new Order(0, 1)));
            tickets.Add(mod.Emit(new Order(0, 1)));
        });
        game.Call(ModA, mod => tickets.Add(mod.Emit(new Order(0, 1))));
        game.Call(ModB, mod => tickets.Add(mod.Emit(new Order(0, 1))));

        Assert.Equal(4, tickets.Count);
    }

    [Fact]
    public void TryGet_AppliedCommand_GivesItsResultOnlyDuringTheStepItApplies()
    {
        var game = new FakeGame();
        game.Queue.ApplyPending(StepK);

        var ticket = game.Send(ModA, new Order(0, 25));
        var before = game.Read(ModA, ticket);
        game.Queue.ApplyPending(StepK + 1);
        var during = game.Read(ModA, ticket);
        game.Queue.ApplyPending(StepK + 2);
        var after = game.Read(ModA, ticket);

        Assert.Null(before);
        Assert.Equal(new ModCommandResult(true, string.Empty, 25), during);
        Assert.Null(after);
    }

    [Theory]
    [InlineData(NoRoom, NoRoomId)]
    [InlineData(-1, "result_changed")]
    [InlineData(-2, "trip_discarded")]
    public void TryGet_RejectedCommand_GivesTheTextIdOfTheReason(int reason, string reasonId)
    {
        var game = new FakeGame();

        var ticket = game.Send(ModA, new Order(reason, 25));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(new ModCommandResult(false, reasonId, 0), game.Read(ModA, ticket));
    }

    [Fact]
    public void TryGet_ReasonThatTheGameDidNotDeclare_Throws()
    {
        var game = new FakeGame();

        var ticket = game.Send(ModA, new Order(99, 25));
        game.Queue.ApplyPending(StepK);

        Assert.Throws<InvalidOperationException>(() => game.Read(ModA, ticket));
    }

    [Fact]
    public void TryGet_CommandOfADiscardedCall_GivesFalse()
    {
        var game = new FakeGame();
        ModCommandTicket ticket;

        using (game.Open(ModA))
        {
            ticket = game.Bridge(ModA).Emit(new Order(0, 1));
        }

        game.Queue.ApplyPending(StepK);

        Assert.Null(game.Read(ModA, ticket));
    }

    [Fact]
    public void TryGet_TicketOfAnotherMod_GivesFalse()
    {
        var game = new FakeGame();

        var own = game.Send(ModA, new Order(0, 1));
        var foreign = game.Send(ModB, new Order(0, 2));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(own.Sequence, foreign.Sequence);
        Assert.Null(game.Read(ModA, foreign));
        Assert.Equal(1, game.Read(ModA, own)?.ResultValue);
    }

    [Fact]
    public void TryGet_DefaultTicket_GivesFalse()
    {
        var game = new FakeGame();
        game.Send(ModA, new Order(0, 1));
        game.Queue.ApplyPending(StepK);

        Assert.Null(game.Read(ModA, default));
    }

    [Fact]
    public void Emit_OutsideACall_ThrowsAndSpendsNoSequence()
    {
        var game = new FakeGame();
        var bridge = game.Bridge(ModA);

        Assert.Throws<InvalidOperationException>(() => bridge.Emit(new Order(0, 1)));
        var first = game.Send(ModA, new Order(0, 1));
        Assert.Throws<InvalidOperationException>(() => bridge.Emit(new Order(0, 1)));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(1L, first.Sequence);
        Assert.Single(game.Applied);
    }

    [Fact]
    public void TryGet_OutsideACall_Throws()
    {
        var game = new FakeGame();
        var ticket = game.Send(ModA, new Order(0, 1));
        game.Queue.ApplyPending(StepK);

        Assert.Throws<InvalidOperationException>(() => game.Bridge(ModA).TryGet(ticket, out _));
    }

    [Fact]
    public void Calls_InTwoRunsAndInEitherOrderOfTheMods_GiveTheSameTicketsAndResults()
    {
        var first = Run([ModA, ModB]);
        var again = Run([ModA, ModB]);
        var reversed = Run([ModB, ModA]);

        Assert.Equal(first, again);
        Assert.Equal(first, reversed);
        Assert.Equal(8, first.Count);
    }

    private static SortedDictionary<(string, long), ModCommandResult?> Run(string[] callOrder)
    {
        var game = new FakeGame();
        var results = new SortedDictionary<(string, long), ModCommandResult?>();
        for (var step = 0; step < 4; step++)
        {
            var tickets = new List<ModCommandTicket>();
            foreach (var modId in callOrder)
            {
                tickets.Add(game.Send(modId, new Order(step % 2 == 0 ? 0 : NoRoom, step)));
            }

            game.Queue.ApplyPending(StepK + step);
            foreach (var ticket in tickets)
            {
                results.Add((ticket.ModId, ticket.Sequence), game.Read(ticket.ModId, ticket));
            }
        }

        return results;
    }

    private sealed class FakeOwner;

    // Rejected with Reason unless it is 0; applied, it gives back Value.
    private readonly record struct Order(int Reason, long Value) : ICommand<FakeOwner>;

    private sealed class FakeGame : ICommandHandler<Order>
    {
        private readonly CommandTypeRegistry _types = new();
        private readonly Dictionary<string, ModCommandBridge> _bridges = [];

        public FakeGame()
        {
            _types.Register<Order, FakeOwner>(
                new CommandDeclaration("journal.order", 1, ApplyStage.General, [CommandOrigin.Mod]),
                (in Order _) => null);
            _types.Close();

            Emitters = new EmitterTable([], [ModB, ModA]);
            Queue = new CommandQueue(_types, Emitters);
            Queue.RegisterHandler(this);

            var reasonIds = new Dictionary<ReasonCode, string> { [new ReasonCode(NoRoom)] = NoRoomId };
            _bridges.Add(ModA, new ModCommandBridge(Queue, ModA, reasonIds));
            _bridges.Add(ModB, new ModCommandBridge(Queue, ModB, reasonIds));
        }

        public EmitterTable Emitters { get; }

        public CommandQueue Queue { get; }

        public List<CommandKey> Applied { get; } = [];

        public ModCommandBridge Bridge(string modId) => _bridges[modId];

        public ModCommandScope Open(string modId) => ModCommandScope.Open(Queue, _types, modId);

        // The fake host: the call is committed only if the mod returns.
        public void Call(string modId, Action<ModCommandBridge> mod)
        {
            using var call = Open(modId);
            mod(Bridge(modId));
            call.Commit();
        }

        public ModCommandTicket Send(string modId, Order command)
        {
            ModCommandTicket ticket = default;
            Call(modId, mod => ticket = mod.Emit(command));
            return ticket;
        }

        // Reading is a call of the host too; null when there is no result.
        public ModCommandResult? Read(string modId, ModCommandTicket ticket)
        {
            ModCommandResult? found = null;
            Call(modId, mod => found = mod.TryGet(ticket, out var result) ? result : null);
            return found;
        }

        public CommandResult Validate(in Order command, in CommandContext context) =>
            new(command.Reason == 0, new ReasonCode(command.Reason));

        public long Apply(in Order command, in CommandContext context)
        {
            Applied.Add(context.Key);
            return command.Value;
        }
    }
}
