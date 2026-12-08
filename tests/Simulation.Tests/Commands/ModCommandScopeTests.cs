using System;
using System.Collections.Generic;
using TheGrass.Simulation.Commands;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

public class ModCommandScopeTests
{
    private const string ModA = "author.alpha";
    private const string ModB = "author.beta";
    private const long StepK = 40;

    [Fact]
    public void Commit_CallThatEndsWell_AppliesBothCommandsInTheNextStepAsItsMod()
    {
        var game = new FakeGame();
        game.Queue.ApplyPending(StepK);

        using (var call = game.Open(ModB))
        {
            game.Sink(ModB).Emit(new Note(1));
            game.Sink(ModB).Emit(new Note(2));
            call.Commit();
        }

        Assert.Empty(game.Applied);
        game.Queue.ApplyPending(StepK + 1);

        var emitter = game.Emitters.OfMod(ModB);
        Assert.Equal(
            [
                ("note 1", new CommandKey(StepK + 1, ApplyStage.General, 0, CommandOrigin.Mod, emitter, 1)),
                ("note 2", new CommandKey(StepK + 1, ApplyStage.General, 0, CommandOrigin.Mod, emitter, 2)),
            ],
            game.Applied);
    }

    [Fact]
    public void Emit_WhileTheCallIsOpen_KeepsTheCommandOutOfTheQueue()
    {
        var game = new FakeGame();
        using var call = game.Open(ModA);
        game.Sink(ModA).Emit(new Note(1));

        game.Queue.ApplyPending(StepK);

        Assert.Empty(game.Applied);
    }

    [Fact]
    public void Dispose_CallThatThrows_QueuesNothingAndLeavesTheOtherModsAlone()
    {
        var game = new FakeGame();
        game.Call(ModB, sink => sink.Emit(new Note(1)));

        Assert.Throws<FakeModFailureException>(() => game.Call(ModA, sink =>
        {
            sink.Emit(new Note(2));
            sink.Emit(new Note(3));
            throw new FakeModFailureException();
        }));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void Dispose_CallThatTheCallerDoesNotCommit_QueuesNothingAndLeavesTheOtherModsAlone()
    {
        var game = new FakeGame();

        // How the caller marks a call as over budget: it closes it without committing (ADR-0021 D8).
        using (game.Open(ModA))
        {
            game.Sink(ModA).Emit(new Note(1));
        }

        game.Call(ModB, sink => sink.Emit(new Note(2)));
        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 2"], game.Log());
    }

    [Fact]
    public void Dispose_DiscardedCall_SpendsNoSequence()
    {
        var game = new FakeGame();
        var sink = game.Sink(ModA);
        game.Call(ModA, open => open.Emit(new Note(1)));

        using (game.Open(ModA))
        {
            sink.Emit(new Note(2));
            sink.Emit(new Note(3));
        }

        Assert.Equal(2L, sink.Emit(new Note(4)).Sequence);
    }

    [Fact]
    public void Commit_SeveralCalls_KeepOneCountPerMod()
    {
        var game = new FakeGame();
        var sink = game.Sink(ModA);

        game.Call(ModA, open => open.Emit(new Note(1)));
        game.Call(ModA, open => open.Emit(new Note(2)));

        Assert.Equal(3L, sink.Emit(new Note(3)).Sequence);
    }

    [Fact]
    public void Open_WithACallAlreadyOpenForTheSameMod_ThrowsAndKeepsTheFirstOne()
    {
        var game = new FakeGame();
        using var call = game.Open(ModA);
        game.Sink(ModA).Emit(new Note(1));

        Assert.Throws<InvalidOperationException>(() => game.Open(ModA));
        call.Commit();
        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void Emit_CommandThatCannotBeSent_ThrowsInsideTheCallAndSpendsNoSequence()
    {
        var game = new FakeGame();
        using var call = game.Open(ModA);
        var sink = game.Sink(ModA);

        Assert.Throws<ArgumentException>(() => sink.Emit(new SystemOnly(1)));
        var next = sink.Emit(new Note(1));
        call.Commit();
        game.Queue.ApplyPending(StepK);

        Assert.Equal(1L, next.Sequence);
        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void Commit_RefusedByAGameThatLacksAHandler_DoesNotReuseTheNumbersAlreadySent()
    {
        var game = new FakeGame();
        var sink = game.Sink(ModA);

        Assert.Throws<InvalidOperationException>(() => game.Call(ModA, open =>
        {
            open.Emit(new Note(1));
            open.Emit(new Orphan(2));
        }));

        Assert.Equal(3L, sink.Emit(new Note(3)).Sequence);
    }

    [Fact]
    public void Commit_OnACallAlreadyClosed_Throws()
    {
        var game = new FakeGame();
        var committed = game.Open(ModA);
        committed.Commit();
        var discarded = game.Open(ModB);
        discarded.Dispose();

        Assert.Throws<InvalidOperationException>(committed.Commit);
        Assert.Throws<InvalidOperationException>(discarded.Commit);
    }

    [Fact]
    public void Dispose_OfAClosedCall_LeavesTheNextOneAlone()
    {
        var game = new FakeGame();
        var earlier = game.Open(ModA);
        earlier.Commit();
        using var later = game.Open(ModA);
        game.Sink(ModA).Emit(new Note(1));

        earlier.Dispose();
        later.Commit();
        game.Queue.ApplyPending(StepK);

        Assert.Equal(["note 1"], game.Log());
    }

    [Fact]
    public void Call_WithADeterministicFailure_GivesTheSameQueueInTwoRunsAndInEitherCallOrder()
    {
        var first = RunWithAFailingMod([ModA, ModB]);
        var again = RunWithAFailingMod([ModA, ModB]);
        var reversed = RunWithAFailingMod([ModB, ModA]);

        Assert.Equal(first, again);
        Assert.Equal(first, reversed);
        Assert.NotEmpty(first);
    }

    private static List<(string What, CommandKey Key)> RunWithAFailingMod(string[] callOrder)
    {
        var game = new FakeGame();
        for (var step = 0; step < 4; step++)
        {
            foreach (var modId in callOrder)
            {
                var fails = modId == ModA && step % 2 == 0;
                try
                {
                    game.Call(modId, sink =>
                    {
                        sink.Emit(new Note(step));
                        if (fails)
                        {
                            throw new FakeModFailureException();
                        }
                    });
                }
                catch (FakeModFailureException)
                {
                    // The host would report the failure; the run goes on.
                }
            }

            game.Queue.ApplyPending(StepK + step);
        }

        return game.Applied;
    }

    private sealed class FakeModFailureException : Exception;

    private sealed class FakeOwner;

    private readonly record struct Note(int Value) : ICommand<FakeOwner>;

    private readonly record struct SystemOnly(int Value) : ICommand<FakeOwner>;

    // Registered but with no handler: a game wired wrongly.
    private readonly record struct Orphan(int Value) : ICommand<FakeOwner>;

    private sealed class FakeGame : ICommandHandler<Note>, ICommandHandler<SystemOnly>
    {
        private readonly CommandTypeRegistry _types = new();

        public FakeGame()
        {
            Declare<Note>("journal.note", CommandOrigin.Mod);
            Declare<SystemOnly>("journal.system_only", CommandOrigin.System);
            Declare<Orphan>("journal.orphan", CommandOrigin.Mod);
            _types.Close();

            Emitters = new EmitterTable([], [ModB, ModA]);
            Queue = new CommandQueue(_types, Emitters);
            Queue.RegisterHandler<Note>(this);
            Queue.RegisterHandler<SystemOnly>(this);
        }

        public EmitterTable Emitters { get; }

        public CommandQueue Queue { get; }

        public List<(string What, CommandKey Key)> Applied { get; } = [];

        public ICommandSink Sink(string modId) => Queue.SinkForMod(modId);

        public ModCommandScope Open(string modId) => ModCommandScope.Open(Queue, _types, modId);

        // The fake host: the call is committed only if the mod returns.
        public void Call(string modId, Action<ICommandSink> mod)
        {
            using var call = Open(modId);
            mod(Sink(modId));
            call.Commit();
        }

        public List<string> Log() => Applied.ConvertAll(entry => entry.What);

        public CommandResult Validate(in Note command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Note command, in CommandContext context)
        {
            Applied.Add(($"note {command.Value}", context.Key));
            return 0;
        }

        public CommandResult Validate(in SystemOnly command, in CommandContext context) =>
            new(true, ReasonCode.None);

        public long Apply(in SystemOnly command, in CommandContext context) => 0;

        private void Declare<TCommand>(string textId, CommandOrigin origin)
            where TCommand : struct, ICommand<FakeOwner> =>
            _types.Register<TCommand, FakeOwner>(
                new CommandDeclaration(textId, 1, ApplyStage.General, [origin]), (in TCommand _) => null);
    }
}
