using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

// Layout of the state: player counter; counters of systems and then of mods (count, text id, last sequence), by
// text id; pending commands in key order (count; origin, emitter text id, sequence, command).
public class CommandQueueStateTests
{
    private const long StepK = 40;
    private const int WorldStepSeconds = 60;

    // CA-C013-2
    [Fact]
    public void WriteState_NothingEverSent_WritesZeroCountersAndNoCommand()
    {
        var writer = new CanonicalWriter();
        writer.Write(0L);
        writer.WriteCount(0);
        writer.WriteCount(0);
        writer.WriteCount(0);

        Assert.Equal(writer.WrittenBytes.ToArray(), new FakeGame().Bytes());
    }

    // CA-C013-2
    [Fact]
    public void WriteState_PendingCommandsAndSealedOrders_WritesCountersAndThenCommandsInKeyOrder()
    {
        var game = new FakeGame(mods: ["a_mod"]);
        game.Inbox.Submit(new CreateNode(1));
        game.Queue.ApplyPending(StepK);
        game.Mod("a_mod").Emit(new CreateNode(2));
        game.System("water").Emit(new CreateNode(3));
        game.System("roads").Emit(new Transfer(500, new TripId(1), 4));
        game.System("roads").Emit(new CreateNode(5));

        var reader = new CanonicalReader(game.Bytes());

        Assert.Equal(1L, reader.ReadInt64());
        Assert.Equal([("roads", 2L), ("water", 1L)], ReadCounters(reader));
        Assert.Equal([("a_mod", 1L)], ReadCounters(reader));
        Assert.Equal(
            [
                (CommandOrigin.System, "roads", 2L, (object)new CreateNode(5)),
                (CommandOrigin.System, "water", 1L, new CreateNode(3)),
                (CommandOrigin.Mod, "a_mod", 1L, new CreateNode(2)),
                (CommandOrigin.System, "roads", 1L, new Transfer(500, new TripId(1), 4)),
            ],
            ReadPending(reader, game.Codecs));
    }

    // CA-C013-2
    [Fact]
    public void Hash_OfTwoRunsAlike_IsTheSame() => Assert.Equal(Busy(5, 6).Hash(), Busy(5, 6).Hash());

    // CA-C013-2
    [Fact]
    public void Hash_WithAFieldOfAPendingCommandChanged_Differs() =>
        Assert.NotEqual(Busy(5, 6).Hash(), Busy(5, 7).Hash());

    // CA-C013-2
    [Fact]
    public void Hash_WithOnlyASequenceChanged_Differs()
    {
        var once = new FakeGame();
        once.System("roads").Emit(new CreateNode(1));
        var twice = new FakeGame();
        twice.System("roads").Emit(new CreateNode(1));
        twice.Queue.ApplyPending(StepK);
        twice.System("roads").Emit(new CreateNode(1));

        Assert.NotEqual(once.Hash(), twice.Hash());
    }

    // CA-C013-2: the counter of the player, which moves only when an order is sealed.
    [Fact]
    public void Hash_AfterAnOrderOfThePlayerIsSealed_Differs()
    {
        var game = new FakeGame();
        var before = game.Hash();
        game.Inbox.Submit(new CreateNode(1));
        game.Queue.ApplyPending(StepK);

        Assert.NotEqual(before, game.Hash());
    }

    // Queued orders come from outside, at any moment of real time; they are exported by comandos 014.
    [Fact]
    public void WriteState_WithOrdersStillQueued_IsAsIfNoneHadBeenGiven()
    {
        var game = new FakeGame();
        game.Inbox.Submit(new CreateNode(1));

        Assert.Equal(new FakeGame().Bytes(), game.Bytes());
    }

    // TD-172: a pending command has no step yet.
    [Fact]
    public void WriteState_PendingCommandsLeftAfterDifferentSteps_WritesTheSameBytes()
    {
        var early = new FakeGame();
        early.Queue.ApplyPending(1);
        early.System("roads").Emit(new CreateNode(1));
        var late = new FakeGame();
        late.Queue.ApplyPending(900);
        late.System("roads").Emit(new CreateNode(1));

        Assert.Equal(early.Bytes(), late.Bytes());
    }

    [Fact]
    public void WriteState_AfterAModCallThatWasDiscarded_IsAsBeforeIt()
    {
        var game = new FakeGame(mods: ["a_mod"]);
        var before = game.Bytes();
        using (ModCommandScope.Open(game.Queue, game.Types, "a_mod"))
        {
            game.Mod("a_mod").Emit(new CreateNode(1));
        }

        Assert.Equal(before, game.Bytes());
    }

    [Fact]
    public void WriteState_AfterAModCallThatWasCommitted_IsAsIfSentDirectly()
    {
        var committed = new FakeGame(mods: ["a_mod"]);
        using (var call = ModCommandScope.Open(committed.Queue, committed.Types, "a_mod"))
        {
            committed.Mod("a_mod").Emit(new CreateNode(1));
            call.Commit();
        }

        var direct = new FakeGame(mods: ["a_mod"]);
        direct.Mod("a_mod").Emit(new CreateNode(1));

        Assert.Equal(direct.Bytes(), committed.Bytes());
    }

    // CA-15e of partida/tiempo (TD-159): what arrives first does not matter, not even a thousand steps later.
    [Fact]
    public void Hash_AThousandStepsAfterThreeOriginsArrivedInEitherOrder_IsTheSame()
    {
        Action<FakeGame>[] arrivals =
        [
            game => game.Inbox.Submit(new CreateNode(1)),
            game => game.System("roads").Emit(new CreateNode(2)),
            game => game.Mod("a_mod").Emit(new CreateNode(3)),
        ];

        var first = AThousandStepsAfter(arrivals);
        var reversed = AThousandStepsAfter(arrivals.Reverse());
        var different = AThousandStepsAfter(arrivals.Take(2));

        Assert.Equal(first, reversed);
        Assert.NotEqual(first, different);
    }

    private static ulong AThousandStepsAfter(IEnumerable<Action<FakeGame>> arrivals)
    {
        const int later = 1_000;
        var game = new FakeGame(mods: ["a_mod"]);
        foreach (var arrive in arrivals)
        {
            arrive(game);
        }

        // Each step sends something that depends on all that applied before and on its order.
        for (var step = StepK; step <= StepK + later; step++)
        {
            game.Queue.ApplyPending(step);
            game.System("water").Emit(new CreateNode(game.Nodes));
        }

        return new StateHasher([game.State, game]).Compute().Total;
    }

    // CA-C013-5 (TD-158): with one mod more, the index of b_mod moves and nothing written does.
    [Fact]
    public void WriteState_OfTheSameModWithAnotherSetOfMods_WritesTheSameBytes()
    {
        var alone = new FakeGame(mods: ["b_mod"]);
        var accompanied = new FakeGame(mods: ["a_mod", "b_mod"]);
        foreach (var game in new[] { alone, accompanied })
        {
            game.Mod("b_mod").Emit(new CreateNode(1));
        }

        var reader = new CanonicalReader(accompanied.Bytes());
        reader.ReadInt64();
        ReadCounters(reader);

        Assert.Equal(alone.Bytes(), accompanied.Bytes());
        Assert.Equal([("b_mod", 1L)], ReadCounters(reader));
    }

    // CA-C013-1: found out when the state is first written, whether or not a command of the type is pending.
    [Fact]
    public void WriteState_WithAHandledTypeWithoutACodec_ThrowsNamingIt()
    {
        var game = new FakeGame(withTransferCodec: false);

        var error = Assert.Throws<InvalidOperationException>(() => game.Bytes());

        Assert.Contains("test.transfer", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SystemId_IsCommands() => Assert.Equal("commands", new FakeGame().State.SystemId);

    private static FakeGame Busy(int systemNode, int modNode)
    {
        var game = new FakeGame(mods: ["a_mod"]);
        game.Inbox.Submit(new CreateNode(1));
        game.Queue.ApplyPending(StepK);
        game.System("roads").Emit(new CreateNode(systemNode));
        game.Mod("a_mod").Emit(new CreateNode(modNode));
        return game;
    }

    private static (string, long)[] ReadCounters(CanonicalReader reader)
    {
        var counters = new (string, long)[reader.ReadCount()];
        for (var index = 0; index < counters.Length; index++)
        {
            counters[index] = (reader.ReadString(), reader.ReadInt64());
        }

        return counters;
    }

    private static List<(CommandOrigin, string, long, object)> ReadPending(
        CanonicalReader reader, CommandCodecs codecs) =>
        [.. Enumerable.Range(0, reader.ReadCount()).Select(_ =>
            ((CommandOrigin)reader.ReadByte(), reader.ReadString(), reader.ReadInt64(), codecs.Read(reader)))];

    private sealed class FakeOwner;

    private readonly record struct CreateNode(int Node) : ICommand<FakeOwner>;

    private readonly record struct Transfer(int InstantMs, TripId Trip, int Node)
        : ICommand<FakeOwner>, ITimedCommand;

    private sealed class CreateNodeCodec : ICommandCodec<CreateNode>
    {
        public void Write(in CreateNode command, ICanonicalWriter writer) => writer.Write(command.Node);

        public CreateNode Read(ICanonicalReader reader, int version) => new(reader.ReadInt32());
    }

    private sealed class TransferCodec : ICommandCodec<Transfer>
    {
        public void Write(in Transfer command, ICanonicalWriter writer)
        {
            writer.Write(command.InstantMs);
            writer.Write(command.Trip.Value);
            writer.Write(command.Node);
        }

        public Transfer Read(ICanonicalReader reader, int version) =>
            new(reader.ReadInt32(), new TripId(reader.ReadInt64()), reader.ReadInt32());
    }

    private sealed class FakeGame : ICommandHandler<CreateNode>, ICommandHandler<Transfer>, IHashableState
    {
        public FakeGame(string[]? mods = null, bool withTransferCodec = true)
        {
            Types = new CommandTypeRegistry(WorldStepSeconds);
            Types.Register<CreateNode, FakeOwner>(Declaration("test.create_node"), (in CreateNode _) => null);
            Types.Register<Transfer, FakeOwner>(Declaration("test.transfer"), (in Transfer _) => null);
            Types.Close();

            Queue = new CommandQueue(Types, new EmitterTable(["water", "roads"], mods ?? []));
            Queue.RegisterHandler<CreateNode>(this);
            Queue.RegisterHandler<Transfer>(this);

            Codecs = new CommandCodecs(Types);
            Codecs.Add(new CreateNodeCodec());
            if (withTransferCodec)
            {
                Codecs.Add(new TransferCodec());
            }

            State = new CommandQueueState(Queue, Codecs);
        }

        public CommandTypeRegistry Types { get; }

        public CommandQueue Queue { get; }

        public CommandCodecs Codecs { get; }

        public CommandQueueState State { get; }

        /// <summary>A digest of the nodes created, which depends on their order.</summary>
        public int Nodes { get; private set; }

        public string SystemId => "test.nodes";

        public void WriteState(ICanonicalWriter writer) => writer.Write(Nodes);

        public IPlayerCommandInbox Inbox => Queue.PlayerInbox;

        public ICommandSink System(string textId) => Queue.SinkForSystem(textId);

        public ICommandSink Mod(string textId) => Queue.SinkForMod(textId);

        public byte[] Bytes()
        {
            var writer = new CanonicalWriter();
            State.WriteState(writer);
            return writer.WrittenBytes.ToArray();
        }

        public ulong Hash() => new StateHasher([State]).Compute().Total;

        public CommandResult Validate(in CreateNode command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in CreateNode command, in CommandContext context) =>
            Nodes = unchecked((Nodes * 31) + command.Node);

        public CommandResult Validate(in Transfer command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Transfer command, in CommandContext context) => 0;

        private static CommandDeclaration Declaration(string textId) =>
            new(textId, 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);
    }
}
