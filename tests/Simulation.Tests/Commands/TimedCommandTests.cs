using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Tests.Support;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class TimedCommandTests
{
    private const int WorldStepSeconds = 60;
    private const int LastInstant = 59_999;
    private const long StepK = 40;
    private const int MeasuredSteps = 100;
    private static readonly ReasonCode SourceEmpty = new(1);

    // "first" has the lower emitter index in ordinal order, "second" the higher one.
    private const string First = "first";
    private const string Second = "second";
    private const string ModId = "author.mod";

    [Fact]
    public void Apply_TimedAndUntimed_AppliesInstantZeroFirstAndThenByInstant()
    {
        var game = new FakeGame();
        game.System(First).Emit(Transfer("late", 20_000));
        game.System(Second).Emit(Transfer("early", 10_000));
        game.System(Second).Emit(new Note("note"));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note", "early", "late"], game.Log);
        Assert.Equal([0, 10_000, 20_000], game.Instants);
    }

    [Fact]
    public void Apply_TerrainStage_StillGoesBeforeEverything()
    {
        var game = new FakeGame();
        game.System(First).Emit(new Note("note"));
        game.System(First).Emit(Transfer("transfer", 1));
        game.System(Second).Emit(new Dig("dig"));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["dig", "note", "transfer"], game.Log);
    }

    [Fact]
    public void Apply_SecondTransferOfATripRejected_DiscardsTheThirdAndNotTheOtherTrips()
    {
        var game = new FakeGame();
        var settlers = game.System(First);
        var one = settlers.Emit(Transfer("one", 1_000, trip: 1));
        var two = settlers.Emit(Transfer("two", 2_000, trip: 1, isPossible: false));
        var three = settlers.Emit(Transfer("three", 3_000, trip: 1));
        settlers.Emit(Transfer("other", 4_000, trip: 2));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["one", "other"], game.Log);
        Assert.DoesNotContain("three", game.Validated);
        Assert.True(OutcomeOf(game, one).Applied);
        Assert.Equal(SourceEmpty, OutcomeOf(game, two).Reason);
        Assert.Equal(new CommandOutcome(three, false, RejectionReasons.TripDiscarded, 0), OutcomeOf(game, three));
    }

    [Fact]
    public void Rejections_OfABrokenTrip_CountOnlyTheTransferThatBrokeIt()
    {
        var game = new FakeGame();
        var settlers = game.System(First);
        settlers.Emit(Transfer("one", 1_000, trip: 1, isPossible: false));
        settlers.Emit(Transfer("two", 2_000, trip: 1));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(
            [new RejectionCount("resources.transfer", CommandOrigin.System, new EmitterId(0), 1)],
            game.Queue.Rejections.Entries());
    }

    [Fact]
    public void Apply_SameTripNumberOfAnotherEmitter_IsAnotherTrip()
    {
        var game = new FakeGame();
        game.System(First).Emit(Transfer("broken", 1_000, trip: 1, isPossible: false));
        game.System(Second).Emit(Transfer("system", 2_000, trip: 1));
        game.Mod(ModId).Emit(Transfer("mod", 3_000, trip: 1));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["system", "mod"], game.Log);
    }

    [Fact]
    public void Apply_RejectedTransferOfNoTrip_DiscardsNothing()
    {
        var game = new FakeGame();
        var settlers = game.System(First);
        settlers.Emit(Transfer("broken", 1_000, isPossible: false));
        settlers.Emit(Transfer("alone", 2_000));

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["alone"], game.Log);
    }

    [Fact]
    public void Apply_TripBrokenInTheStepBefore_StartsAfresh()
    {
        var game = new FakeGame();
        var settlers = game.System(First);
        settlers.Emit(Transfer("broken", 1_000, trip: 1, isPossible: false));
        game.Queue.ApplyPending(StepK);

        settlers.Emit(Transfer("replanned", 1_000, trip: 1));
        game.Queue.ApplyPending(StepK + 1);

        Assert.Equal(["replanned"], game.Log);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(LastInstant)]
    public void Emit_InstantWithinTheStep_IsAccepted(int instantMs)
    {
        var game = new FakeGame();

        game.System(First).Emit(Transfer("transfer", instantMs));
        game.Queue.ApplyPending(StepK);

        Assert.Equal([instantMs], game.Instants);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(LastInstant + 1)]
    public void Emit_InstantOutsideTheStep_ThrowsAndLeavesNothingBehind(int instantMs)
    {
        var game = new FakeGame();
        var settlers = game.System(First);

        Assert.Throws<ArgumentOutOfRangeException>(() => settlers.Emit(Transfer("wrong", instantMs)));
        var next = settlers.Emit(new Note("note"));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(1L, next.Sequence);
        Assert.Equal(["note"], game.Log);
    }

    [Fact]
    public void Emit_InstantOutsideTheStepFromAModCall_ThrowsInsideTheCall()
    {
        var game = new FakeGame();
        using var call = ModCommandScope.Open(game.Queue, game.Types, ModId);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => game.Mod(ModId).Emit(Transfer("wrong", LastInstant + 1)));
    }

    [Fact]
    public void Commit_TimedCommandsOfAModCall_KeepTheirInstant()
    {
        var game = new FakeGame();
        using (var call = ModCommandScope.Open(game.Queue, game.Types, ModId))
        {
            game.Mod(ModId).Emit(Transfer("late", 2_000));
            game.Mod(ModId).Emit(Transfer("early", 1_000));
            call.Commit();
        }

        game.Queue.ApplyPending(StepK);

        Assert.Equal([1_000, 2_000], game.Instants);
    }

    [Fact]
    public void Apply_CommandThatIsNotTimed_HasInstantZeroEvenWithAFieldOfThatName()
    {
        var game = new FakeGame();
        game.System(First).Emit(new Untimed(5_000));

        game.Queue.ApplyPending(StepK);

        Assert.Equal([0], game.Instants);
    }

    [Fact]
    public void Register_TimedTypeWithoutTheWorldStep_Throws()
    {
        var types = new CommandTypeRegistry();

        Assert.Throws<InvalidOperationException>(() => FakeGame.Declare<Move>(types, "resources.transfer"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Apply_EmittersInEitherOrder_GivesTheSameSequence(bool secondEmitsFirst)
    {
        var game = new FakeGame();
        void EmitFirst()
        {
            game.System(First).Emit(Transfer("a", 5_000, trip: 1));
            game.System(First).Emit(Transfer("c", 30_000, trip: 1));
        }

        void EmitSecond()
        {
            game.System(Second).Emit(Transfer("b", 5_000, trip: 2));
            game.System(Second).Emit(Transfer("d", 30_000, trip: 2));
        }

        if (secondEmitsFirst)
        {
            EmitSecond();
            EmitFirst();
        }
        else
        {
            EmitFirst();
            EmitSecond();
        }

        game.Queue.ApplyPending(StepK);

        Assert.Equal(["a", "b", "c", "d"], game.Log);
    }

    [Fact]
    public void EmitAndApplyTimed_InTheSteadyState_AllocatesNothing()
    {
        var game = new FakeGame(records: false);
        var settlers = game.System(First);

        var allocated = AllocationProbe.SteadyStateBytes(MeasuredSteps, step =>
        {
            settlers.Emit(Transfer("broken", 1_000, trip: 1, isPossible: false));
            settlers.Emit(Transfer("discarded", 2_000, trip: 1));
            settlers.Emit(Transfer("applied", 3_000, trip: 2));
            game.Queue.ApplyPending(step);
        });

        Assert.Equal(0, allocated);
    }

    private static Move Transfer(string name, int instantMs, long trip = 0, bool isPossible = true) =>
        new(name, instantMs, new TripId(trip), isPossible);

    private static CommandOutcome OutcomeOf(FakeGame game, CommandTicket ticket)
    {
        Assert.True(game.Queue.Outcomes.TryGet(ticket, out var outcome));
        return outcome;
    }

    private sealed class FakeOwner;

    private readonly record struct Move(string Name, int InstantMs, TripId Trip, bool IsPossible)
        : ICommand<FakeOwner>, ITimedCommand;

    private readonly record struct Note(string Name) : ICommand<FakeOwner>;

    private readonly record struct Dig(string Name) : ICommand<FakeOwner>;

    private readonly record struct Untimed(int InstantMs) : ICommand<FakeOwner>;

    private sealed class FakeGame :
        ICommandHandler<Move>,
        ICommandHandler<Note>,
        ICommandHandler<Dig>,
        ICommandHandler<Untimed>
    {
        // Off while measuring allocations, so that only the queue's own show.
        private readonly bool _records;

        public FakeGame(bool records = true)
        {
            _records = records;
            Types = new CommandTypeRegistry(WorldStepSeconds);
            Declare<Move>(Types, "resources.transfer");
            Declare<Note>(Types, "journal.note");
            Declare<Dig>(Types, "terrain.dig", ApplyStage.Terrain);
            Declare<Untimed>(Types, "journal.untimed");
            Types.Close();

            Queue = new CommandQueue(Types, new EmitterTable([First, Second], [ModId]));
            Queue.RegisterHandler<Move>(this);
            Queue.RegisterHandler<Note>(this);
            Queue.RegisterHandler<Dig>(this);
            Queue.RegisterHandler<Untimed>(this);
        }

        public CommandTypeRegistry Types { get; }

        public CommandQueue Queue { get; }

        public List<string> Validated { get; } = [];

        public List<string> Log { get; } = [];

        public List<int> Instants { get; } = [];

        public static void Declare<TCommand>(
            CommandTypeRegistry types, string textId, ApplyStage stage = ApplyStage.General)
            where TCommand : struct, ICommand<FakeOwner> =>
            types.Register<TCommand, FakeOwner>(
                new CommandDeclaration(textId, 1, stage, [CommandOrigin.System, CommandOrigin.Mod]),
                (in TCommand _) => null);

        public ICommandSink System(string textId) => Queue.SinkForSystem(textId);

        public ICommandSink Mod(string textId) => Queue.SinkForMod(textId);

        public CommandResult Validate(in Move command, in CommandContext context)
        {
            if (_records)
            {
                Validated.Add(command.Name);
            }

            return command.IsPossible ? Valid() : new CommandResult(false, SourceEmpty);
        }

        public long Apply(in Move command, in CommandContext context) => Record(command.Name, context);

        public CommandResult Validate(in Note command, in CommandContext context) => Valid();

        public long Apply(in Note command, in CommandContext context) => Record(command.Name, context);

        public CommandResult Validate(in Dig command, in CommandContext context) => Valid();

        public long Apply(in Dig command, in CommandContext context) => Record(command.Name, context);

        public CommandResult Validate(in Untimed command, in CommandContext context) => Valid();

        public long Apply(in Untimed command, in CommandContext context) => Record("untimed", context);

        private static CommandResult Valid() => new(true, ReasonCode.None);

        private long Record(string name, in CommandContext context)
        {
            if (_records)
            {
                Log.Add(name);
                Instants.Add(context.Key.InstantMs);
            }

            return 0;
        }
    }
}
