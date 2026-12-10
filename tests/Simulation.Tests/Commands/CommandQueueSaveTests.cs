using System;
using System.Collections.Generic;
using System.IO;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

// Exported layout: what is hashed (see CommandQueueStateTests) and then the orders still queued (count, commands).
public class CommandQueueSaveTests
{
    private const long StepK = 40;
    private const int StateVersion = 1;

    [Fact]
    public void RoundTrip_PassesTheContractOfASavableState()
    {
        var original = Busy();

        SavableStateRoundTrip.Check(
            original.State, new FakeGame().State, _ => original.System("roads").Emit(new CreateNode(99)));
    }

    // CA-C014-1
    [Fact]
    public void Import_IntoANewWorld_GivesTheSameHashAndTwoWithdrawableOrders()
    {
        var original = Busy();
        var loaded = new FakeGame();

        loaded.Load(original.Exported());

        Assert.Equal(original.Hash(), loaded.Hash());
        Assert.Equal(2, loaded.Inbox.QueuedCount);

        // A new inbox numbers the orders it takes in from 1.
        Assert.True(loaded.Inbox.TryWithdraw(new CommandTicket(CommandOrigin.Player, default, 1)));
        Assert.True(loaded.Inbox.TryWithdraw(new CommandTicket(CommandOrigin.Player, default, 2)));
        Assert.Equal(0, loaded.Inbox.QueuedCount);
    }

    // CA-C014-1: importing replaces, it does not add to what the target held.
    [Fact]
    public void Import_IntoAWorldThatWasUsed_ReplacesWhatItHeld()
    {
        var original = Busy();
        var used = new FakeGame();
        used.System("water").Emit(new CreateNode(50));
        used.Inbox.Submit(new CreateNode(51));
        used.Queue.ApplyPending(1);
        used.System("roads").Emit(new CreateNode(52));
        used.Inbox.Submit(new CreateNode(53));

        used.Load(original.Exported());

        Assert.Equal(original.Exported(), used.Exported());
        Assert.Equal(2, used.Inbox.QueuedCount);
        Assert.Equal(RunFrom(original), RunFrom(used));
    }

    // CA-C014-2 (CA-15d, with fakes)
    [Fact]
    public void ApplyPending_AfterLoading_IsAsInTheGameThatWasNotSaved()
    {
        var kept = Busy();
        var loaded = new FakeGame();
        loaded.Load(Busy().Exported());

        var applied = RunFrom(loaded);

        Assert.Equal(RunFrom(kept), applied);
        Assert.Equal([10, 11], applied.FindAll(node => node is 10 or 11));
        Assert.Equal(kept.Hash(), loaded.Hash());
        Assert.Equal(kept.Exported(), loaded.Exported());
    }

    // CA-C014-2: pending commands with an instant keep their place, which follows from the command itself.
    [Fact]
    public void ApplyPending_AfterLoadingTimedCommands_KeepsTheirOrder()
    {
        var kept = new FakeGame();
        kept.System("water").Emit(new Transfer(900, new TripId(1), 1));
        kept.System("roads").Emit(new Transfer(100, new TripId(2), 2));
        kept.System("roads").Emit(new CreateNode(3));
        var loaded = new FakeGame();

        loaded.Load(kept.Exported());

        Assert.Equal(RunFrom(kept), RunFrom(loaded));
        Assert.Equal([3, 2, 1], loaded.Applied);
    }

    // CA-C014-2: the counters go on from where they were, for sinks made before and after loading.
    [Fact]
    public void Emit_AfterLoading_TakesTheNextSequenceOfItsEmitter()
    {
        var kept = Busy();
        var loaded = new FakeGame();
        var early = loaded.System("roads");

        loaded.Load(kept.Exported());

        Assert.Equal(kept.System("roads").Emit(new CreateNode(1)), early.Emit(new CreateNode(1)));
        Assert.Equal(kept.System("water").Emit(new CreateNode(2)), loaded.System("water").Emit(new CreateNode(2)));
        Assert.Equal(kept.Hash(), loaded.Hash());
    }

    [Fact]
    public void ExportState_Twice_GivesTheSameBytes() => Assert.Equal(Busy().Exported(), Busy().Exported());

    // CA-C014-3
    [Theory]
    [InlineData(0)]
    [InlineData(StateVersion + 1)]
    public void ImportState_OfAnUnknownStateVersion_ThrowsAndChangesNothing(int version) =>
        AssertRejected(Busy().Exported(), version);

    // CA-C014-3
    [Fact]
    public void ImportState_OfDataCutShortAnywhere_ThrowsAndChangesNothing()
    {
        var exported = Busy().Exported();

        for (var length = 0; length < exported.Length; length++)
        {
            AssertRejected(exported[..length]);
        }
    }

    // CA-C014-3
    [Fact]
    public void ImportState_OfTheHandWrittenBaseline_IsAccepted()
    {
        var game = new FakeGame();

        game.Load(Saved(game, [("roads", 2)], [(CommandOrigin.System, "roads", 1), (CommandOrigin.System, "roads", 2)]));

        game.Queue.ApplyPending(StepK);
        Assert.Equal([1, 1], game.Applied);
    }

    // CA-C014-3: a pending sequence above the counter of its emitter, or of an emitter without a counter.
    [Theory]
    [InlineData("roads", 3L)]
    [InlineData("water", 1L)]
    [InlineData("roads", 0L)]
    public void ImportState_OfAPendingSequenceItsCounterDoesNotCover_Throws(string emitter, long sequence)
    {
        var game = new FakeGame();

        AssertRejected(Saved(game, [("roads", 2)], [(CommandOrigin.System, emitter, sequence)]));
    }

    // CA-C014-3: pending commands out of key order, or the same key twice.
    [Theory]
    [InlineData("water", 1L, "roads", 1L)]
    [InlineData("roads", 2L, "roads", 1L)]
    [InlineData("roads", 1L, "roads", 1L)]
    public void ImportState_OfPendingKeysOutOfOrder_Throws(
        string first, long firstSequence, string second, long secondSequence) =>
        AssertRejected(Saved(
            new FakeGame(),
            [("roads", 2), ("water", 1)],
            [(CommandOrigin.System, first, firstSequence), (CommandOrigin.System, second, secondSequence)]));

    // CA-C014-3: counters out of order, repeated or below the first sequence.
    [Theory]
    [InlineData("water", 1L, "roads", 1L)]
    [InlineData("roads", 1L, "roads", 2L)]
    [InlineData("roads", 0L, "water", 1L)]
    public void ImportState_OfCorruptCounters_Throws(string first, long last, string second, long otherLast) =>
        AssertRejected(Saved(new FakeGame(), [(first, last), (second, otherLast)], []));

    // CA-C014-3: the player is never pending between steps, and there is no fourth origin.
    [Theory]
    [InlineData((CommandOrigin)0)]
    [InlineData((CommandOrigin)200)]
    public void ImportState_OfAPendingCommandOfAnImpossibleOrigin_Throws(CommandOrigin origin)
    {
        Assert.Equal(CommandOrigin.Player, (CommandOrigin)0);

        AssertRejected(Saved(new FakeGame(), [("roads", 1)], [(origin, "roads", 1)]));
    }

    // CA-C014-3: a command its type would not have let out.
    [Fact]
    public void ImportState_OfAMalformedCommand_Throws()
    {
        var game = new FakeGame();

        AssertRejected(Saved(game, [("roads", 1)], [(CommandOrigin.System, "roads", 1)], node: -1));
    }

    // CA-C014-4 (TD-158)
    [Fact]
    public void Import_WithAModMore_KeepsEveryCommandAndCounterWithItsMod()
    {
        var original = new FakeGame(mods: ["b_mod"]);
        original.Mod("b_mod").Emit(new CreateNode(1));
        var loaded = new FakeGame(mods: ["a_mod", "b_mod"]);

        loaded.Load(original.Exported());

        Assert.Equal(original.Exported(), loaded.Exported());
        Assert.Equal(1L, loaded.Mod("a_mod").Emit(new CreateNode(2)).Sequence);
        Assert.Equal(2L, loaded.Mod("b_mod").Emit(new CreateNode(3)).Sequence);
    }

    // CA-C014-4 (TD-158): the commands of an absent mod go to nobody else.
    [Fact]
    public void ImportState_WithoutASavedMod_ThrowsNamingItAndChangesNothing()
    {
        var original = new FakeGame(mods: ["b_mod"]);
        original.Mod("b_mod").Emit(new CreateNode(1));

        var error = AssertRejected(original.Exported(), mods: ["a_mod", "c_mod"]);

        Assert.Contains("b_mod", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportState_WithoutASavedSystem_ThrowsNamingIt()
    {
        var error = AssertRejected(Saved(new FakeGame(), [("roots", 1)], []));

        Assert.Contains("roots", error.Message, StringComparison.Ordinal);
    }

    // O1 (10) and O2 (11) queued, system commands pending and counters of the player, systems and a mod behind.
    private static FakeGame Busy()
    {
        var game = new FakeGame();
        game.Inbox.Submit(new CreateNode(1));
        game.System("water").Emit(new CreateNode(2));
        game.Queue.ApplyPending(StepK - 1);
        game.System("water").Emit(new CreateNode(3));
        game.System("roads").Emit(new CreateNode(4));
        game.Inbox.Submit(new CreateNode(10));
        game.Inbox.Submit(new CreateNode(11));
        game.Applied.Clear();
        return game;
    }

    // What is applied in the next two steps.
    private static List<int> RunFrom(FakeGame game)
    {
        game.Applied.Clear();
        game.Queue.ApplyPending(StepK + 1);
        game.Queue.ApplyPending(StepK + 2);
        return [.. game.Applied];
    }

    private static InvalidDataException AssertRejected(
        byte[] saved, int version = StateVersion, string[]? mods = null)
    {
        var target = new FakeGame(mods);
        target.System("roads").Emit(new CreateNode(60));
        target.Inbox.Submit(new CreateNode(61));
        var before = target.Exported();

        // Not through Load, whose end marker would stand in for the bytes cut off. The queue asks nothing of the
        // load context.
        var error = Assert.Throws<InvalidDataException>(
            () => target.State.ImportState(new CanonicalReader(saved), version, context: null!));

        Assert.Equal(before, target.Exported());
        return error;
    }

    // A saved state written by hand: only system counters and pending commands, none queued.
    private static byte[] Saved(
        FakeGame game,
        (string Emitter, long Last)[] counters,
        (CommandOrigin Origin, string Emitter, long Sequence)[] pending,
        int node = 1) =>
        SavableStateRoundTrip.Written(writer =>
        {
            writer.Write(0L);
            writer.WriteCount(counters.Length);
            foreach (var (emitter, last) in counters)
            {
                writer.Write(emitter);
                writer.Write(last);
            }

            writer.WriteCount(0);
            writer.WriteCount(pending.Length);
            foreach (var (origin, emitter, sequence) in pending)
            {
                writer.Write((byte)origin);
                writer.Write(emitter);
                writer.Write(sequence);
                game.Codecs.Write(new CreateNode(node), writer);
            }

            writer.WriteCount(0);
        });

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

    private sealed class FakeGame : ICommandHandler<CreateNode>, ICommandHandler<Transfer>
    {
        private const int WorldStepSeconds = 60;

        public FakeGame(string[]? mods = null)
        {
            var types = new CommandTypeRegistry(WorldStepSeconds);
            types.Register<CreateNode, FakeOwner>(
                Declaration("test.create_node"),
                (in CreateNode command) => command.Node < 0 ? "negative node" : null);
            types.Register<Transfer, FakeOwner>(Declaration("test.transfer"), (in Transfer _) => null);
            types.Close();

            Queue = new CommandQueue(types, new EmitterTable(["water", "roads"], mods ?? []));
            Queue.RegisterHandler<CreateNode>(this);
            Queue.RegisterHandler<Transfer>(this);
            Codecs = new CommandCodecs(types);
            Codecs.Add(new CreateNodeCodec());
            Codecs.Add(new TransferCodec());
            State = new CommandQueueState(Queue, Codecs);
        }

        public CommandQueue Queue { get; }

        public CommandCodecs Codecs { get; }

        public CommandQueueState State { get; }

        public List<int> Applied { get; } = [];

        public IPlayerCommandInbox Inbox => Queue.PlayerInbox;

        public ICommandSink System(string textId) => Queue.SinkForSystem(textId);

        public ICommandSink Mod(string textId) => Queue.SinkForMod(textId);

        public byte[] Exported() => SavableStateRoundTrip.Exported(State);

        public ulong Hash() => new StateHasher([State]).Compute().Total;

        public void Load(byte[] saved, int version = StateVersion) =>
            SavableStateRoundTrip.Load(State, saved, version);

        public CommandResult Validate(in CreateNode command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in CreateNode command, in CommandContext context)
        {
            Applied.Add(command.Node);
            return 0;
        }

        public CommandResult Validate(in Transfer command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Transfer command, in CommandContext context)
        {
            Applied.Add(command.Node);
            return 0;
        }

        private static CommandDeclaration Declaration(string textId) =>
            new(textId, 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod]);
    }
}
