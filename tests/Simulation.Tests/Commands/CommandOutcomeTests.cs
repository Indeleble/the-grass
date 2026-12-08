using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class CommandOutcomeTests
{
    private const long StepK = 40;
    private const int NodeN = 7;
    private const int OtherNode = 8;
    private const int StartedPlan = 1;
    private const int UntouchedPlan = 2;
    private const long Applied = 25;
    private static readonly ReasonCode NodeMissing = new(1);
    private static readonly ReasonCode PlanStarted = new(2);

    [Fact]
    public void TryGet_DuringTheStepOfTheCommand_GivesTheResultValueOrTheReason()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        var applied = roads.Emit(new Amend(Applied));
        var rejected = roads.Emit(new ConnectPath(NodeN + OtherNode));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(new CommandOutcome(applied, true, ReasonCode.None, Applied), game.OutcomeOf(applied));
        Assert.Equal(new CommandOutcome(rejected, false, NodeMissing, 0), game.OutcomeOf(rejected));
    }

    [Fact]
    public void TryGet_InTheNextStep_ReturnsFalse()
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        var applied = roads.Emit(new Amend(Applied));
        var rejected = roads.Emit(new ConnectPath(NodeN + OtherNode));
        game.Queue.ApplyPending(StepK);

        game.Queue.ApplyPending(StepK + 1);

        Assert.False(game.Queue.Outcomes.TryGet(applied, out var outcome));
        Assert.Equal(default, outcome);
        Assert.False(game.Queue.Outcomes.TryGet(rejected, out _));
    }

    [Fact]
    public void TryGet_BeforeTheCommandApplies_ReturnsFalse()
    {
        var game = new FakeGame();
        var pending = game.System("roads").Emit(new Amend(Applied));

        Assert.False(game.Queue.Outcomes.TryGet(pending, out _));
        Assert.False(game.Queue.Outcomes.TryGet(default, out _));
    }

    [Fact]
    public void TryGet_EmittersWithTheSameSequence_GivesEachItsOwn()
    {
        var game = new FakeGame();
        var system = game.System("demolition").Emit(new Amend(1));
        var mod = game.Mod("author.mod").Emit(new Amend(2));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(1, game.OutcomeOf(system).ResultValue);
        Assert.Equal(2, game.OutcomeOf(mod).ResultValue);
    }

    [Fact]
    public void Rejections_OfASystemCommand_CountOnlyTheEmitterThatSentIt()
    {
        var game = new FakeGame();
        game.System("demolition").Emit(new RemoveNode(NodeN));
        var rejected = game.System("roads").Emit(new ConnectPath(NodeN));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(
            [new RejectionCount("roads.connect_path", CommandOrigin.System, rejected.Emitter, 1)],
            game.Queue.Rejections.Entries());
    }

    [Fact]
    public void Rejections_ByTypeAndEmitter_AccumulateAcrossStepsInAStableOrder()
    {
        var game = new FakeGame();
        var mod = game.Mod("author.mod");
        var demolition = game.System("demolition");
        mod.Emit(new ConnectPath(NodeN + OtherNode));
        demolition.Emit(new RemoveNode(NodeN + OtherNode));
        demolition.Emit(new ConnectPath(NodeN + OtherNode));
        game.Queue.ApplyPending(StepK);
        demolition.Emit(new ConnectPath(NodeN + OtherNode));

        game.Queue.ApplyPending(StepK + 1);

        // The mod and the system share the emitter index 0: only the origin tells them apart.
        Assert.Equal(
            [
                new RejectionCount("roads.connect_path", CommandOrigin.System, new EmitterId(0), 2),
                new RejectionCount("roads.connect_path", CommandOrigin.Mod, new EmitterId(0), 1),
                new RejectionCount("roads.remove_node", CommandOrigin.System, new EmitterId(0), 1),
            ],
            game.Queue.Rejections.Entries());
    }

    [Fact]
    public void Rejections_OfAPlayerCommand_AreNotCounted()
    {
        var game = new FakeGame();
        var ticket = game.Player(new ConnectPath(NodeN + OtherNode));

        game.Queue.ApplyPending(StepK);

        Assert.False(game.OutcomeOf(ticket).Applied);
        Assert.Empty(game.Queue.Rejections.Entries());
    }

    [Fact]
    public void Cancel_PlanAlreadyStarted_IsRejectedWithoutChangingTheState()
    {
        var game = new FakeGame();
        var ticket = game.Player(new CancelPlan(StartedPlan));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(new CommandOutcome(ticket, false, PlanStarted, 0), game.OutcomeOf(ticket));
        Assert.Equal([StartedPlan, UntouchedPlan], game.Plans);
    }

    [Fact]
    public void Cancel_PlanNotStarted_IsApplied()
    {
        var game = new FakeGame();
        var ticket = game.Player(new CancelPlan(UntouchedPlan));

        game.Queue.ApplyPending(StepK);

        Assert.True(game.OutcomeOf(ticket).Applied);
        Assert.Equal([StartedPlan], game.Plans);
    }

    [Fact]
    public void Apply_WithOrWithoutReadingOutcomesAndCounters_GivesTheSameState()
    {
        var silent = Play(consult: false);
        var consulted = Play(consult: true);

        Assert.Equal(silent.Log, consulted.Log);
        Assert.Equal(silent.Nodes, consulted.Nodes);
    }

    private static FakeGame Play(bool consult)
    {
        var game = new FakeGame();
        var roads = game.System("roads");
        for (var step = StepK; step < StepK + 3; step++)
        {
            var removal = roads.Emit(new RemoveNode(NodeN));
            roads.Emit(new Amend(step));
            game.Queue.ApplyPending(step);
            if (consult)
            {
                game.Queue.Outcomes.TryGet(removal, out _);
                game.Queue.Rejections.Entries();
            }
        }

        return game;
    }

    private sealed class FakeOwner;

    private readonly record struct Amend(long Amount) : ICommand<FakeOwner>;

    private readonly record struct RemoveNode(int Node) : ICommand<FakeOwner>;

    private readonly record struct ConnectPath(int Node) : ICommand<FakeOwner>;

    private readonly record struct CancelPlan(int Plan) : ICommand<FakeOwner>;

    private sealed class FakeGame :
        ICommandHandler<Amend>,
        ICommandHandler<RemoveNode>,
        ICommandHandler<ConnectPath>,
        ICommandHandler<CancelPlan>
    {
        private long _playerSequence;

        public FakeGame()
        {
            var types = new CommandTypeRegistry();
            Declare<Amend>(types, "soil.amend", CommandOrigin.System, CommandOrigin.Mod);
            Declare<RemoveNode>(types, "roads.remove_node", CommandOrigin.System);
            Declare<ConnectPath>(
                types, "roads.connect_path", CommandOrigin.Player, CommandOrigin.System, CommandOrigin.Mod);
            Declare<CancelPlan>(types, "plans.cancel", CommandOrigin.Player);
            types.Close();

            Queue = new CommandQueue(types, new EmitterTable(["roads", "demolition"], ["author.mod"]));
            Queue.RegisterHandler<Amend>(this);
            Queue.RegisterHandler<RemoveNode>(this);
            Queue.RegisterHandler<ConnectPath>(this);
            Queue.RegisterHandler<CancelPlan>(this);
        }

        public CommandQueue Queue { get; }

        public List<string> Log { get; } = [];

        public List<int> Nodes { get; } = [NodeN, OtherNode];

        public List<int> Plans { get; } = [StartedPlan, UntouchedPlan];

        public ICommandSink System(string textId) => Queue.SinkForSystem(textId);

        public ICommandSink Mod(string textId) => Queue.SinkForMod(textId);

        // Straight into the queue, because the player's inbox belongs to comandos 007.
        public CommandTicket Player<TCommand>(in TCommand command)
            where TCommand : struct
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), ++_playerSequence);
            Queue.Enqueue(ticket, in command);
            return ticket;
        }

        public CommandOutcome OutcomeOf(CommandTicket ticket)
        {
            Assert.True(Queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }

        public CommandResult Validate(in Amend command, in CommandContext context) => Valid();

        public long Apply(in Amend command, in CommandContext context)
        {
            Log.Add($"amend {command.Amount}");
            return command.Amount;
        }

        public CommandResult Validate(in RemoveNode command, in CommandContext context) => NodeExists(command.Node);

        public long Apply(in RemoveNode command, in CommandContext context)
        {
            Nodes.Remove(command.Node);
            Log.Add($"remove {command.Node}");
            return 0;
        }

        public CommandResult Validate(in ConnectPath command, in CommandContext context) => NodeExists(command.Node);

        public long Apply(in ConnectPath command, in CommandContext context)
        {
            Log.Add($"connect {command.Node}");
            return 0;
        }

        // Plan StartedPlan stands for a blueprint whose work has begun.
        public CommandResult Validate(in CancelPlan command, in CommandContext context) =>
            command.Plan == StartedPlan ? new CommandResult(false, PlanStarted) : Valid();

        public long Apply(in CancelPlan command, in CommandContext context)
        {
            Plans.Remove(command.Plan);
            return 0;
        }

        private static CommandResult Valid() => new(true, ReasonCode.None);

        private CommandResult NodeExists(int node) =>
            Nodes.Contains(node) ? Valid() : new CommandResult(false, NodeMissing);

        private static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, params CommandOrigin[] origins)
            where TCommand : struct, ICommand<FakeOwner> =>
            types.Register<TCommand, FakeOwner>(
                new CommandDeclaration(textId, 1, ApplyStage.General, [.. origins]), (in TCommand _) => null);
    }
}
