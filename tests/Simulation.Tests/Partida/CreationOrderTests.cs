using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Tests.Session;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Partida;

/// <summary>The orchestrator of the creation, with fake steps (ADR-0024; story estado-de-la-partida 004).</summary>
public class CreationOrderTests
{
    private const int ValleySizeM = 4000;
    private static readonly CreationRequest Request = new("valley", ValleySizeM);

    private static readonly CreationPhase[] InOrder =
    [
        CreationPhase.Validation,
        CreationPhase.Generation,
        CreationPhase.Settlement,
        CreationPhase.Campsite,
        CreationPhase.Founders,
    ];

    [Fact]
    public void Create_RunsTheStepsInOrderAtStepZeroAndDeliversOnce()
    {
        var game = new FakeWorld();
        var seen = new List<string>();
        var steps = Steps(phase => _ =>
        {
            seen.Add($"{phase} at {game.StepCount}");
            return Ran(phase);
        });
        game.OnDeliver = () => seen.Add($"delivery {game.Status.Status} at {game.StepCount}");

        var world = Orchestrator(steps, game).Create(Request);

        Assert.Same(game, world);
        Assert.Equal(
            [
                "Validation at 0",
                "Generation at 0",
                "Settlement at 0",
                "Campsite at 0",
                "Founders at 0",
                "delivery InProgress at 0",
            ],
            seen);
    }

    [Fact]
    public void Create_ARealWorld_HasTheStartingDateNoStepAndAnEmptyQueue()
    {
        var steps = Steps(phase => context =>
        {
            if (phase == CreationPhase.Founders)
            {
                context.Commands.Emit(new CreateFounderCommand(new Ratio(25, 1)));
            }

            return Ran(phase);
        });

        var session = RealOrchestrator(steps).Create(Request)!;

        var time = SessionBase.TableOf<WorldTimeParameters>(SessionFixture.Content).Get(0);
        var calendar = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay);
        var date = calendar.DateAt(session.World.StepCount);
        Assert.Equal(0, session.World.StepCount);
        Assert.Equal((1, Season.Spring, 1, time.StartSecondOfDay), (date.Year, date.Season, date.Day, date.SecondOfDay));
        Assert.Equal(default, NaturalDays.At(calendar, session.World.StepCount));
        Assert.Equal(GameStatus.InProgress, ((ICreationWorld)session).Status.Status);
        Assert.False(session.Commands.HasPending);
        Assert.Equal(1, session.Settlers.Count);
    }

    // Numbers, as the phases are internal: 0 validation, 1 generation, 2 settlement, 3 campsite, 4 founders.
    [Theory]
    [InlineData("")]
    [InlineData("0123")]
    [InlineData("0134")]
    [InlineData("012344")]
    [InlineData("01224")]
    [InlineData("01243")]
    public void Orchestrator_AnIncompleteRepeatedOrDisorderedList_IsRejectedBeforeAnyStep(string phases)
    {
        var steps = phases
            .Select(phase => (ICreationStep)new FakeStep(
                (CreationPhase)(phase - '0'), _ => throw new InvalidOperationException("ran")))
            .ToArray();

        Assert.Throws<ArgumentException>(() => Orchestrator(steps, new FakeWorld()));
    }

    [Fact]
    public void ApplyPending_AppliesInKeyOrderAtStepZeroAndTheStepReadsItsResultsMoreThanOnce()
    {
        var game = new FakeWorld();
        var read = new List<long>();
        var steps = At(CreationPhase.Campsite, context =>
        {
            var note = context.Commands.Emit(new Note(1));
            var early = context.Commands.Emit(new Early(2));
            Assert.Empty(game.Applied);
            Assert.True(context.ApplyPendingCommands());
            read.Add(ResultOf(context, note));
            read.Add(ResultOf(context, early));

            var later = context.Commands.Emit(new Note(3));
            Assert.True(context.ApplyPendingCommands());
            read.Add(ResultOf(context, later));
            return CreationStepResult.Done;
        });

        Orchestrator(steps, game).Create(Request);

        Assert.Equal(["early 2 at 0", "note 1 at 0", "note 3 at 0"], game.Applied);
        Assert.Equal([10L, 20L, 30L], read);
        Assert.Equal(0, game.StepCount);
    }

    [Fact]
    public void Create_ACommandSentByAHandler_AppliesInALaterRoundBeforeTheDelivery()
    {
        var game = new FakeWorld();
        var applied = 0;
        game.OnDeliver = () => applied = game.Applied.Count;

        // Nothing asks to apply it: the orchestrator drains the queue before delivering.
        var world = Orchestrator(
            At(CreationPhase.Founders, context => Send(context, new Chain(2))), game).Create(Request);

        Assert.NotNull(world);
        Assert.Equal(["chain 2 at 0", "chain 1 at 0", "chain 0 at 0"], game.Applied);
        Assert.Equal(3, applied);
    }

    [Fact]
    public void ApplyPending_ACommandThatNeverStopsSendingAnother_FailsTheCreation()
    {
        var game = new FakeWorld();
        var applied = true;
        var steps = At(CreationPhase.Campsite, context =>
        {
            context.Commands.Emit(new Forever(0));
            applied = context.ApplyPendingCommands();
            return CreationStepResult.Done;
        });

        var world = Orchestrator(steps, game).Create(Request);

        Assert.False(applied);
        Assert.Null(world);
        Assert.False(game.Delivered);
    }

    [Fact]
    public void ApplyPending_ARejectedCommand_GivesFalseAndThereIsNoDelivery()
    {
        var game = new FakeWorld();
        var applied = true;
        var later = false;
        var steps = At(CreationPhase.Campsite, context =>
        {
            context.Commands.Emit(new Refused(1));
            applied = context.ApplyPendingCommands();
            return CreationStepResult.Done;
        });
        steps[^1] = new FakeStep(CreationPhase.Founders, _ =>
        {
            later = true;
            return CreationStepResult.Done;
        });

        var world = Orchestrator(steps, game).Create(Request);

        Assert.False(applied);
        Assert.Null(world);
        Assert.False(game.Delivered);
        Assert.False(later);
    }

    [Fact]
    public void ApplyPending_ARejectionInARoundThatIsNotTheLast_StopsThereAndKeepsTheResultsOfTheStep()
    {
        var game = new FakeWorld();
        var applied = true;
        var read = 0L;
        var reason = ReasonCode.None;
        var steps = At(CreationPhase.Campsite, context =>
        {
            var chain = context.Commands.Emit(new Chain(2));
            var refused = context.Commands.Emit(new Refused(1));
            applied = context.ApplyPendingCommands();
            read = ResultOf(context, chain);
            Assert.True(context.Outcomes.TryGet(refused, out var outcome));
            reason = outcome.Reason;
            Assert.False(context.ApplyPendingCommands());
            return CreationStepResult.Done;
        });

        var world = Orchestrator(steps, game).Create(Request);

        Assert.False(applied);
        Assert.Null(world);
        Assert.Equal(["chain 2 at 0"], game.Applied);
        Assert.Equal(20L, read);
        Assert.Equal(FakeWorld.NotAllowed, reason);
    }

    [Fact]
    public void ApplyPending_TheResultsOfAFirstRoundOutliveTheLaterRounds()
    {
        var read = 0L;
        var steps = At(CreationPhase.Founders, context =>
        {
            var chain = context.Commands.Emit(new Chain(2));
            Assert.True(context.ApplyPendingCommands());
            read = ResultOf(context, chain);
            return CreationStepResult.Done;
        });

        Orchestrator(steps, new FakeWorld()).Create(Request);

        Assert.Equal(20L, read);
    }

    [Fact]
    public void Create_AFailedStep_MountsNothingAfterItAndDoesNotDeliver()
    {
        var game = new FakeWorld();
        var mounted = 0;
        var steps = At(CreationPhase.Validation, _ => CreationStepResult.Failed);
        var orchestrator = new CreationOrchestrator<FakeWorld>(steps, _ =>
        {
            mounted++;
            return game;
        });

        Assert.Null(orchestrator.Create(Request));
        Assert.Equal(0, mounted);
        Assert.False(game.Delivered);
    }

    [Fact]
    public void Create_AGenerationWithoutTerrain_Fails()
    {
        var game = new FakeWorld();
        var steps = At(CreationPhase.Generation, _ => CreationStepResult.Done);

        Assert.Null(Orchestrator(steps, game).Create(Request));
        Assert.False(game.Delivered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_CommandsBeforeTheWorldIsMounted_FailTheCreation(bool send)
    {
        var game = new FakeWorld();
        var steps = At(CreationPhase.Validation, context =>
        {
            if (send)
            {
                context.Commands.Emit(new Note(1));
            }
            else
            {
                Assert.False(context.ApplyPendingCommands());
            }

            return CreationStepResult.Done;
        });

        Assert.Null(Orchestrator(steps, game).Create(Request));
        Assert.False(game.Delivered);
    }

    [Fact]
    public void Create_MountsTheWorldOnceWithTheGeneratedTerrain_AndTheLaterStepsWriteOnIt()
    {
        var seen = new List<string>();
        var generated = SessionFixture.Request().Terrain;
        var steps = Steps(phase => context =>
        {
            seen.Add($"{phase}");
            if (phase is CreationPhase.Settlement or CreationPhase.Founders)
            {
                context.Commands.Emit(new CreateFounderCommand(new Ratio(25, 1)));
                Assert.True(context.ApplyPendingCommands());
            }

            return phase == CreationPhase.Generation
                ? CreationStepResult.Generated(generated)
                : CreationStepResult.Done;
        });
        var orchestrator = new CreationOrchestrator<GameSession>(steps, terrain =>
        {
            Assert.Same(generated, terrain);
            seen.Add("mount");
            return GameSession.Build(SessionFixture.Request());
        });

        var session = orchestrator.Create(Request)!;

        Assert.Equal(["Validation", "Generation", "mount", "Settlement", "Campsite", "Founders"], seen);
        Assert.Equal(2, session.Settlers.Count);
    }

    [Fact]
    public void Create_Twice_GivesTheSameSequenceOfCommandsAndTheSameHash()
    {
        var first = CreateWithFounders();
        var second = CreateWithFounders();

        Assert.Equal(first.Tickets, second.Tickets);
        Assert.Equal(first.Session.World.ComputeHash().Total, second.Session.World.ComputeHash().Total);
    }

    private static (GameSession Session, List<CommandTicket> Tickets) CreateWithFounders()
    {
        var tickets = new List<CommandTicket>();
        var steps = At(CreationPhase.Founders, context =>
        {
            tickets.Add(context.Commands.Emit(new CreateFounderCommand(new Ratio(25, 1))));
            tickets.Add(context.Commands.Emit(new CreateFounderCommand(new Ratio(40, 1))));
            return CreationStepResult.Done;
        });
        return (RealOrchestrator(steps).Create(Request)!, tickets);
    }

    private static long ResultOf(ICreationContext context, CommandTicket ticket)
    {
        Assert.True(context.Outcomes.TryGet(ticket, out var outcome));
        return outcome.ResultValue;
    }

    private static CreationStepResult Send<TCommand>(ICreationContext context, TCommand command)
        where TCommand : struct
    {
        context.Commands.Emit(command);
        return CreationStepResult.Done;
    }

    private static CreationStepResult Ran(CreationPhase phase) => phase == CreationPhase.Generation
        ? CreationStepResult.Generated(SessionFixture.Request().Terrain)
        : CreationStepResult.Done;

    private static ICreationStep[] Steps(Func<CreationPhase, Func<ICreationContext, CreationStepResult>> run) =>
        InOrder.Select(phase => (ICreationStep)new FakeStep(phase, run(phase))).ToArray();

    // Every step does nothing but the one of a phase.
    private static ICreationStep[] At(CreationPhase at, Func<ICreationContext, CreationStepResult> run) =>
        Steps(phase => phase == at ? run : _ => Ran(phase));

    private static CreationOrchestrator<FakeWorld> Orchestrator(ICreationStep[] steps, FakeWorld game) =>
        new(steps, _ => game);

    private static CreationOrchestrator<GameSession> RealOrchestrator(ICreationStep[] steps) =>
        new(steps, _ => GameSession.Build(SessionFixture.Request()));

    private sealed class FakeStep(CreationPhase phase, Func<ICreationContext, CreationStepResult> run) : ICreationStep
    {
        public CreationPhase Phase => phase;

        public CreationStepResult Run(ICreationContext context) => run(context);
    }

    private sealed class FakeOwner;

    private readonly record struct Note(int Value) : ICommand<FakeOwner>;

    private readonly record struct Early(int Value) : ICommand<FakeOwner>;

    private readonly record struct Chain(int Left) : ICommand<FakeOwner>;

    private readonly record struct Forever(int Value) : ICommand<FakeOwner>;

    private readonly record struct Refused(int Value) : ICommand<FakeOwner>;

    private sealed class FakeWorld :
        ICreationWorld,
        ICommandHandler<Note>,
        ICommandHandler<Early>,
        ICommandHandler<Chain>,
        ICommandHandler<Forever>,
        ICommandHandler<Refused>
    {
        public static readonly ReasonCode NotAllowed = new(1);

        public FakeWorld()
        {
            var types = new CommandTypeRegistry();
            Declare<Note>(types, "journal.note");

            // The terrain stage applies before the general one, so it shows the order of the keys.
            Declare<Early>(types, "terrain.early", ApplyStage.Terrain);
            Declare<Chain>(types, "journal.chain");
            Declare<Forever>(types, "journal.forever");
            Declare<Refused>(types, "journal.refused");
            types.Close();

            Commands = new CommandQueue(types, new EmitterTable(["game.creation"], []));
            Commands.RegisterHandler<Note>(this);
            Commands.RegisterHandler<Early>(this);
            Commands.RegisterHandler<Chain>(this);
            Commands.RegisterHandler<Forever>(this);
            Commands.RegisterHandler<Refused>(this);
        }

        public CommandQueue Commands { get; }

        public GameStateMachine Status { get; } = new();

        public long StepCount => 0;

        public List<string> Applied { get; } = [];

        public bool Delivered { get; private set; }

        public Action? OnDeliver { get; set; }

        public void Deliver()
        {
            Delivered = true;
            OnDeliver?.Invoke();
        }

        public CommandResult Validate(in Note command, in CommandContext context) => Valid();

        public long Apply(in Note command, in CommandContext context) => Record("note", command.Value, context);

        public CommandResult Validate(in Early command, in CommandContext context) => Valid();

        public long Apply(in Early command, in CommandContext context) => Record("early", command.Value, context);

        public CommandResult Validate(in Chain command, in CommandContext context) => Valid();

        public long Apply(in Chain command, in CommandContext context)
        {
            if (command.Left > 0)
            {
                Commands.SinkForSystem("game.creation").Emit(new Chain(command.Left - 1));
            }

            return Record("chain", command.Left, context);
        }

        public CommandResult Validate(in Forever command, in CommandContext context) => Valid();

        public long Apply(in Forever command, in CommandContext context)
        {
            Commands.SinkForSystem("game.creation").Emit(command);
            return 0;
        }

        public CommandResult Validate(in Refused command, in CommandContext context) => new(false, NotAllowed);

        public long Apply(in Refused command, in CommandContext context) => 0;

        private static CommandResult Valid() => new(true, ReasonCode.None);

        private static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, ApplyStage stage = ApplyStage.General)
            where TCommand : struct, ICommand<FakeOwner> =>
            types.Register<TCommand, FakeOwner>(
                new CommandDeclaration(textId, 1, stage, [CommandOrigin.System]), (in TCommand _) => null);

        private long Record(string what, int value, in CommandContext context)
        {
            Applied.Add($"{what} {value} at {context.Key.Step}");
            return value * 10;
        }
    }
}
