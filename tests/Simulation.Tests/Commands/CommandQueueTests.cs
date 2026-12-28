using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandQueueTests
{
    private const int NodeN = 7;
    private const int OtherNode = 8;
    private const long StepK = 40;
    private static readonly ReasonCode NodeMissing = new(1);

    [Fact]
    public void Emit_InStepK_AppliesInPhaseOneOfTheNextStepAndOnlyThere()
    {
        var game = new FakeGame();
        game.Queue.ApplyPending(StepK);

        game.System("roads").Emit(new Note(1));
        Assert.Empty(game.Applied);
        game.Queue.ApplyPending(StepK + 1);
        game.Queue.ApplyPending(StepK + 2);

        var applied = Assert.Single(game.Applied);
        Assert.Equal("note 1", applied.What);
        Assert.Equal(StepK + 1, applied.Key.Step);
    }

    [Fact]
    public void Emit_FromAHandlerDuringPhaseOne_AppliesInTheFollowingStep()
    {
        var game = new FakeGame();
        game.System("roads").Emit(new Countdown(2));

        game.Queue.ApplyPending(StepK);
        Assert.Equal(["countdown 2"], game.Log());
        game.Queue.ApplyPending(StepK + 1);
        Assert.Equal(["countdown 2", "countdown 1"], game.Log());
        game.Queue.ApplyPending(StepK + 2);
        game.Queue.ApplyPending(StepK + 3);

        Assert.Equal(["countdown 2", "countdown 1", "countdown 0"], game.Log());
    }

    [Fact]
    public void ApplyPending_FromInsideAHandler_Throws()
    {
        var game = new FakeGame();
        game.System("roads").Emit(new Reenter(StepK));

        Assert.Throws<InvalidOperationException>(() => game.Queue.ApplyPending(StepK));
    }

    [Fact]
    public void ApplyPending_AfterAHandlerThrew_SaysSoAndKeepsWhatItThrew()
    {
        var game = new FakeGame();
        game.System("roads").Emit(new Broken(1));
        var thrown = Assert.Throws<InvalidTimeZoneException>(() => game.Queue.ApplyPending(StepK));

        var later = Assert.Throws<InvalidOperationException>(() => game.Queue.ApplyPending(StepK + 1));

        Assert.Same(thrown, later.InnerException);
        Assert.DoesNotContain("within another", later.Message, StringComparison.Ordinal);
    }

    // The creation of a game applies commands before any step has started (ADR-0024 D2).
    [Fact]
    public void ApplyWithoutAStep_LeavesThePlayersOrdersForTheFirstStep()
    {
        var game = new FakeGame();
        game.Queue.PlayerInbox.Submit(new Note(1));
        game.System("roads").Emit(new Note(2));

        Assert.True(PendingCommandApplier.Apply(game.Queue, 0, () => { }));

        Assert.Equal(["note 2"], game.Log());
        Assert.Equal(1, game.Queue.PlayerInbox.QueuedCount);
        game.Queue.ApplyPending(1);
        Assert.Equal(["note 2", "note 1"], game.Log());
        Assert.Equal(1, Assert.Single(game.Queue.OrderLog.Orders).Step);
    }

    [Fact]
    public void Apply_CommandThatTheOneBeforeInvalidated_IsRejectedWithoutChangingTheState()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        roads.Emit(new RemoveNode(NodeN));
        roads.Emit(new ConnectPath(NodeN));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["remove 7"], game.Log());
        Assert.Equal([OtherNode], game.Nodes);
        Assert.Empty(game.Paths);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Apply_TwoEmittersAskedForOrInvokedInAnyOrder_GivesTheSameResult(
        bool askForTheSecondFirst, bool invokeTheSecondFirst)
    {
        var game = new FakeGame();
        var early = askForTheSecondFirst ? null : game.System("demolition");
        var late = game.System("roads");
        early ??= game.System("demolition");

        if (invokeTheSecondFirst)
        {
            late.Emit(new ConnectPath(NodeN));
        }

        early.Emit(new RemoveNode(NodeN));
        if (!invokeTheSecondFirst)
        {
            late.Emit(new ConnectPath(NodeN));
        }

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["remove 7"], game.Log());
        Assert.Empty(game.Paths);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_SystemAndModArrivingInEitherOrder_AppliesTheSystemFirst(bool modArrivesFirst)
    {
        var game = new FakeGame();
        var mod = game.Mod("author.mod");
        var system = game.System("roads");

        if (modArrivesFirst)
        {
            mod.Emit(new Note(2));
        }

        system.Emit(new Note(1));
        if (!modArrivesFirst)
        {
            mod.Emit(new Note(2));
        }

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1", "note 2"], game.Log());
    }

    [Fact]
    public void Apply_DifferentTypesFromOneEmitter_FollowTheSequence()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        roads.Emit(new Note(1));
        roads.Emit(new RemoveNode(NodeN));
        roads.Emit(new Note(2));
        roads.Emit(new RemoveNode(OtherNode));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1", "remove 7", "note 2", "remove 8"], game.Log());
    }

    [Fact]
    public void Apply_TerrainStage_GoesBeforeEveryGeneralCommand()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        roads.Emit(new Note(1));
        roads.Emit(new Dig(3));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["dig 3", "note 1"], game.Log());
        Assert.Equal(ApplyStage.Terrain, game.Applied[0].Key.Stage);
    }

    // CA-C016-1: the birth is emitted first by an earlier emitter and still applies last.
    [Fact]
    public void Apply_BirthsStage_GoesAfterEveryGeneralCommandWhateverTheEmissionOrder()
    {
        var game = new FakeGame();
        var lifecycle = game.System("roads");
        var needs = game.System("demolition");
        lifecycle.Emit(new Birth(4));
        needs.Emit(new Note(1));
        needs.Emit(new Dig(3));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["dig 3", "note 1", "birth 4"], game.Log());
        Assert.Equal(ApplyStage.Births, game.Applied[2].Key.Stage);
    }

    [Fact]
    public void Emit_AcrossSteps_NumbersEachEmitterFromOneWithoutRestarting()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        var demolition = game.System("demolition");

        var first = roads.Emit(new Note(1));
        var second = roads.Emit(new Note(2));
        var other = demolition.Emit(new Note(3));
        game.Queue.ApplyPending(StepK);
        game.Queue.ApplyPending(StepK + 1);
        var third = roads.Emit(new Note(4));

        Assert.Equal([1L, 2L, 3L], [first.Sequence, second.Sequence, third.Sequence]);
        Assert.Equal(1L, other.Sequence);
        Assert.NotEqual(default, first);
    }

    [Fact]
    public void Emit_ThroughASink_SignsTheCommandWithItsOwnEmitter()
    {
        var game = new FakeGame();
        var systemTicket = game.System("roads").Emit(new Note(1));
        var modTicket = game.Mod("author.mod").Emit(new Note(2));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(new CommandTicket(CommandOrigin.System, game.Emitters.OfSystem("roads"), 1), systemTicket);
        Assert.Equal(new CommandTicket(CommandOrigin.Mod, game.Emitters.OfMod("author.mod"), 1), modTicket);
        Assert.Equal(
            new CommandKey(StepK, ApplyStage.General, 0, CommandOrigin.System, systemTicket.Emitter, 1),
            game.Applied[0].Key);
        Assert.Equal(
            new CommandKey(StepK, ApplyStage.General, 0, CommandOrigin.Mod, modTicket.Emitter, 1),
            game.Applied[1].Key);
    }

    [Fact]
    public void SinkFor_TheSameEmitterTwice_SharesOneCounter()
    {
        var game = new FakeGame();

        var first = game.System("roads").Emit(new Note(1));
        var second = game.System("roads").Emit(new Note(2));

        Assert.Equal(first.Sequence + 1, second.Sequence);
    }

    [Fact]
    public void SinkFor_UnlistedEmitter_Throws()
    {
        var game = new FakeGame();

        Assert.Throws<KeyNotFoundException>(() => game.System("nobody"));
        Assert.Throws<KeyNotFoundException>(() => game.Mod("roads"));
    }

    [Fact]
    public void Emit_OriginNotAllowed_ThrowsAndSpendsNoSequence()
    {
        var game = new FakeGame();
        var mod = game.Mod("author.mod");

        Assert.Throws<ArgumentException>(() => mod.Emit(new RemoveNode(NodeN)));
        var next = mod.Emit(new Note(1));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(1L, next.Sequence);
        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void Emit_TypeWithoutHandler_ThrowsAndSpendsNoSequence()
    {
        var game = new FakeGame();
        var roads = game.System("roads");

        Assert.Throws<InvalidOperationException>(() => roads.Emit(new Orphan(1)));

        Assert.Equal(1L, roads.Emit(new Note(1)).Sequence);
    }

    [Fact]
    public void Emit_PastTheLastSequence_ThrowsOverflowAndEnqueuesNothing()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        SetLastSequence(roads, long.MaxValue - 1);

        Assert.Equal(long.MaxValue, roads.Emit(new Note(1)).Sequence);
        Assert.Throws<OverflowException>(() => roads.Emit(new Note(2)));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void RegisterHandler_Twice_Throws()
    {
        var game = new FakeGame();

        Assert.Throws<InvalidOperationException>(() => game.Queue.RegisterHandler<Note>(game));
    }

    [Fact]
    public void RequireHandlers_WithATypeThatHasNone_ThrowsNamingOnlyIt()
    {
        var error = Assert.Throws<InvalidOperationException>(new FakeGame().Queue.RequireHandlers);

        Assert.Contains("'journal.orphan'", error.Message, StringComparison.Ordinal);
        Assert.Equal(1, error.Message.Count(letter => letter == '\'') / 2);
    }

    [Fact]
    public void RegisterHandler_UnregisteredType_Throws()
    {
        var queue = new CommandQueue(new CommandTypeRegistry(), new EmitterTable([], []));

        Assert.Throws<KeyNotFoundException>(() => queue.RegisterHandler<Note>(new FakeGame()));
    }

    // Reflection, because restoring a saved counter belongs to the save story (comandos 014).
    private static void SetLastSequence(ICommandSink sink, long value) =>
        sink.GetType().GetField("_lastSequence", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(sink, value);

    private sealed class FakeOwner;

    private readonly record struct Note(int Value) : ICommand<FakeOwner>;

    private readonly record struct Dig(int Depth) : ICommand<FakeOwner>;

    private readonly record struct Birth(int Child) : ICommand<FakeOwner>;

    private readonly record struct Countdown(int Left) : ICommand<FakeOwner>;

    private readonly record struct Reenter(long Step) : ICommand<FakeOwner>;

    private readonly record struct Broken(int Value) : ICommand<FakeOwner>;

    private readonly record struct RemoveNode(int Node) : ICommand<FakeOwner>;

    private readonly record struct ConnectPath(int Node) : ICommand<FakeOwner>;

    private readonly record struct Orphan(int Value) : ICommand<FakeOwner>;

    private sealed class FakeGame :
        ICommandHandler<Note>,
        ICommandHandler<Dig>,
        ICommandHandler<Birth>,
        ICommandHandler<Countdown>,
        ICommandHandler<Reenter>,
        ICommandHandler<Broken>,
        ICommandHandler<RemoveNode>,
        ICommandHandler<ConnectPath>
    {
        public FakeGame()
        {
            var types = new CommandTypeRegistry();
            Declare<Note>(types, "journal.note", CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod);
            Declare<Dig>(types, "terrain.dig", ApplyStage.Terrain, CommandOrigin.System);
            Declare<Birth>(types, "lifecycle.give_birth", ApplyStage.Births, CommandOrigin.System);
            Declare<Countdown>(types, "journal.count_down", CommandOrigin.System);
            Declare<Reenter>(types, "journal.reenter", CommandOrigin.System);
            Declare<Broken>(types, "journal.broken", CommandOrigin.System);
            Declare<RemoveNode>(types, "roads.remove_node", CommandOrigin.System);
            Declare<ConnectPath>(types, "roads.connect_path", CommandOrigin.System);
            Declare<Orphan>(types, "journal.orphan", CommandOrigin.System);
            types.Close();

            Emitters = new EmitterTable(["roads", "demolition"], ["author.mod"]);
            Queue = new CommandQueue(types, Emitters);
            Queue.RegisterHandler<Note>(this);
            Queue.RegisterHandler<Dig>(this);
            Queue.RegisterHandler<Birth>(this);
            Queue.RegisterHandler<Countdown>(this);
            Queue.RegisterHandler<Reenter>(this);
            Queue.RegisterHandler<Broken>(this);
            Queue.RegisterHandler<RemoveNode>(this);
            Queue.RegisterHandler<ConnectPath>(this);
        }

        public EmitterTable Emitters { get; }

        public CommandQueue Queue { get; }

        public List<(string What, CommandKey Key)> Applied { get; } = [];

        public List<int> Nodes { get; } = [NodeN, OtherNode];

        public List<int> Paths { get; } = [];

        public ICommandSink System(string textId) => Queue.SinkForSystem(textId);

        public ICommandSink Mod(string textId) => Queue.SinkForMod(textId);

        public List<string> Log() => Applied.ConvertAll(entry => entry.What);

        public CommandResult Validate(in Note command, in CommandContext context) => Valid();

        public long Apply(in Note command, in CommandContext context) => Record($"note {command.Value}", context);

        public CommandResult Validate(in Dig command, in CommandContext context) => Valid();

        public long Apply(in Dig command, in CommandContext context) => Record($"dig {command.Depth}", context);

        public CommandResult Validate(in Birth command, in CommandContext context) => Valid();

        public long Apply(in Birth command, in CommandContext context) => Record($"birth {command.Child}", context);

        public CommandResult Validate(in Countdown command, in CommandContext context) => Valid();

        public long Apply(in Countdown command, in CommandContext context)
        {
            if (command.Left > 0)
            {
                System("roads").Emit(new Countdown(command.Left - 1));
            }

            return Record($"countdown {command.Left}", context);
        }

        public CommandResult Validate(in Reenter command, in CommandContext context) => Valid();

        public long Apply(in Reenter command, in CommandContext context)
        {
            Queue.ApplyPending(command.Step);
            return 0;
        }

        // Of a type that nothing else throws.
        public CommandResult Validate(in Broken command, in CommandContext context) =>
            throw new InvalidTimeZoneException("broken");

        public long Apply(in Broken command, in CommandContext context) => 0;

        public CommandResult Validate(in RemoveNode command, in CommandContext context) => NodeExists(command.Node);

        public long Apply(in RemoveNode command, in CommandContext context)
        {
            Nodes.Remove(command.Node);
            return Record($"remove {command.Node}", context);
        }

        public CommandResult Validate(in ConnectPath command, in CommandContext context) => NodeExists(command.Node);

        public long Apply(in ConnectPath command, in CommandContext context)
        {
            Paths.Add(command.Node);
            return Record($"connect {command.Node}", context);
        }

        private static CommandResult Valid() => new(true, ReasonCode.None);

        private CommandResult NodeExists(int node) =>
            Nodes.Contains(node) ? Valid() : new CommandResult(false, NodeMissing);

        private long Record(string what, in CommandContext context)
        {
            Applied.Add((what, context.Key));
            return 0;
        }

        private static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, params CommandOrigin[] origins)
            where TCommand : struct, ICommand<FakeOwner> =>
            Declare<TCommand>(types, textId, ApplyStage.General, origins);

        private static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, ApplyStage stage, params CommandOrigin[] origins)
            where TCommand : struct, ICommand<FakeOwner> =>
            types.Register<TCommand, FakeOwner>(
                new CommandDeclaration(textId, 1, stage, [.. origins]), (in TCommand _) => null);
    }
}
