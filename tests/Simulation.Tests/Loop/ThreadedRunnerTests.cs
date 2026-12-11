using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

// No test waits on the clock: they wait for the runner to be idle or for a step to reach a gate.
public class ThreadedRunnerTests
{
    private const int StepSeconds = 60;
    private const int StepsPerDay = 1_440;
    private const int SixAm = 6 * 3_600;

    // CA-B013-1: the same orders on the same steps, with the same hashes.
    [Fact]
    public void Authorize_SameOrdersAsInline_GivesTheSameHashes()
    {
        var inline = new FakeGame();
        var threaded = new FakeGame();
        using var runner = new ThreadedSimulationRunner(threaded.World);
        var inlineRunner = new InlineSimulationRunner(inline.World);

        var expected = Play(inlineRunner, inline, () => { });
        var actual = Play(runner, threaded, runner.WaitUntilIdle);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, actual);
    }

    // CA-B013-2: one result per step run, in order.
    [Fact]
    public void Authorize_UpToAStep_GivesOneResultPerStepInOrder()
    {
        var game = new FakeGame();
        using var runner = new ThreadedSimulationRunner(game.World);

        runner.Authorize(100);
        runner.Authorize(40);
        runner.WaitUntilIdle();

        Assert.Equal(Steps(1, 100), TakeResults(runner).Select(result => result.Step));
        Assert.Equal(100, game.World.StepCount);
        Assert.False(runner.TryTakeResult(out var none));
        Assert.Equal(default, none);
    }

    [Fact]
    public void TryTakeResult_BeforeAnyAuthorization_IsFalse()
    {
        using var runner = new ThreadedSimulationRunner(new FakeGame().World);

        runner.WaitUntilIdle();

        Assert.False(runner.TryTakeResult(out _));
    }

    // CA-B013-2: the step in progress ends, the ones not started do not run.
    [Fact]
    public void RevokeNotStarted_DuringAStep_EndsThatStepAndRunsNoMore()
    {
        using var gate = new Gate(atStep: 3);
        var game = new FakeGame(gate.Hold);
        using var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(10);
        gate.WaitUntilReached();

        runner.RevokeNotStarted();
        gate.Open();
        runner.WaitUntilIdle();

        Assert.Equal(Steps(1, 3), TakeResults(runner).Select(result => result.Step));
        Assert.Equal(3, game.World.StepCount);
    }

    [Fact]
    public void Authorize_AfterARevoke_Resumes()
    {
        using var gate = new Gate(atStep: 3);
        var game = new FakeGame(gate.Hold);
        using var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(10);
        gate.WaitUntilReached();
        runner.RevokeNotStarted();
        gate.Open();

        runner.Authorize(5);
        runner.WaitUntilIdle();

        Assert.Equal(Steps(1, 5), TakeResults(runner).Select(result => result.Step));
    }

    // CA-B013-3: nothing runs after a new critical alert, even if it was authorized.
    [Fact]
    public void Authorize_PastACriticalAlert_StopsAfterThatStep()
    {
        var world = new AlertingWorld(new FakeGame().World, alertStep: 5);
        using var runner = new ThreadedSimulationRunner(world);

        runner.Authorize(20);
        runner.WaitUntilIdle();

        Assert.Equal(5, world.StepCount);
        Assert.Equal(Steps(1, 5), TakeResults(runner).Select(result => result.Step));
    }

    // An authorization given before the host has read the alert does not resume the world.
    [Fact]
    public void Authorize_BeforeTheAlertIsTaken_DoesNothing()
    {
        var world = new AlertingWorld(new FakeGame().World, alertStep: 5);
        using var runner = new ThreadedSimulationRunner(world);
        runner.Authorize(5);
        runner.WaitUntilIdle();

        runner.Authorize(20);
        runner.WaitUntilIdle();

        Assert.Equal(5, world.StepCount);
    }

    [Fact]
    public void Authorize_AfterTheAlertIsTaken_Resumes()
    {
        var world = new AlertingWorld(new FakeGame().World, alertStep: 5);
        using var runner = new ThreadedSimulationRunner(world);
        runner.Authorize(20);
        runner.WaitUntilIdle();
        var results = TakeResults(runner);

        runner.Authorize(8);
        runner.WaitUntilIdle();

        Assert.True(results[^1].HasNewCriticalAlert);
        Assert.Equal(Steps(6, 3), TakeResults(runner).Select(result => result.Step));
    }

    // CA-B013-3: an exception stops the runner and reaches the host.
    [Fact]
    public void Authorize_AProcessThatThrows_StopsTheRunnerAndReachesTheHost()
    {
        var defect = new InvalidTimeZoneException("broken");
        var game = new FakeGame(step =>
        {
            if (step == 4)
            {
                throw defect;
            }
        });
        using var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(10);
        runner.WaitUntilIdle();
        var given = new List<long>();

        var taken = Assert.Throws<InvalidOperationException>(() =>
        {
            while (runner.TryTakeResult(out var result))
            {
                given.Add(result.Step);
            }
        });

        Assert.Same(defect, taken.InnerException);
        Assert.Equal(Steps(1, 3), given);
        Assert.Same(defect, Assert.Throws<InvalidOperationException>(() => runner.Authorize(11)).InnerException);
        Assert.Same(defect, Assert.Throws<InvalidOperationException>(() => runner.HashState()).InnerException);
        Assert.Null(Record.Exception(runner.RevokeNotStarted));
    }

    [Fact]
    public void HashState_WithTheRunnerIdle_IsTheHashOfTheWorld()
    {
        var game = new FakeGame();
        using var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(7);
        runner.WaitUntilIdle();

        Assert.Equal(game.World.ComputeHash().Total, runner.HashState());
    }

    // Served between two steps: asked during step 3, it is the state of a whole step.
    [Fact]
    public void HashState_AskedDuringAStep_IsTakenBetweenTwoSteps()
    {
        using var gate = new Gate(atStep: 3);
        var game = new FakeGame(gate.Hold);
        using var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(3);
        gate.WaitUntilReached();
        var hash = 0UL;
        var asking = new Thread(() => hash = runner.HashState());

        asking.Start();
        gate.Open();
        asking.Join();

        var inline = new FakeGame();
        new InlineSimulationRunner(inline.World).Authorize(3);
        Assert.Equal(inline.World.ComputeHash().Total, hash);
    }

    [Fact]
    public void AnyUse_AfterDispose_Throws()
    {
        var runner = new ThreadedSimulationRunner(new FakeGame().World);
        runner.Dispose();

        Assert.Null(Record.Exception(runner.Dispose));
        Assert.Throws<ObjectDisposedException>(() => runner.Authorize(1));
        Assert.Throws<ObjectDisposedException>(runner.RevokeNotStarted);
        Assert.Throws<ObjectDisposedException>(() => runner.TryTakeResult(out _));
        Assert.Throws<ObjectDisposedException>(() => runner.HashState());
    }

    [Fact]
    public void Dispose_DuringAStep_LetsItEndAndRunsNoMore()
    {
        using var gate = new Gate(atStep: 3);
        var game = new FakeGame(gate.Hold);
        var runner = new ThreadedSimulationRunner(game.World);
        runner.Authorize(1_000_000);
        gate.WaitUntilReached();
        var closing = new Thread(runner.Dispose);

        closing.Start();
        // Dispose has closed the runner once it refuses to be used.
        SpinWait.SpinUntil(() => Record.Exception(runner.RevokeNotStarted) is ObjectDisposedException);
        gate.Open();
        closing.Join();

        Assert.Equal(3, game.World.StepCount);
    }

    private static IEnumerable<long> Steps(long first, int count) => Enumerable.Range(0, count).Select(i => first + i);

    private static List<StepResult> TakeResults(ISimulationRunner runner)
    {
        var results = new List<StepResult>();
        while (runner.TryTakeResult(out var result))
        {
            results.Add(result);
        }

        return results;
    }

    // Two days with orders given between two steps, the same ones whatever the runner.
    private static List<ulong> Play(ISimulationRunner runner, FakeGame game, Action settle)
    {
        long[] orderSteps = [1, 500, 1_081, 2_000];
        foreach (var step in orderSteps)
        {
            runner.Authorize(step - 1);
            settle();
            game.Queue.PlayerInbox.Submit(new Bump((int)step));
            game.Queue.PlayerInbox.Submit(new Bump(7));
        }

        runner.Authorize(2 * StepsPerDay);
        settle();

        var hashes = TakeResults(runner).Where(r => r.Hash is not null).Select(r => r.Hash!.Total).ToList();
        hashes.Add(runner.HashState());
        return hashes;
    }

    // Stops the simulation thread inside one step until the test opens it.
    private sealed class Gate(long atStep) : IDisposable
    {
        private readonly ManualResetEventSlim _reached = new();
        private readonly ManualResetEventSlim _open = new();

        public void Hold(long step)
        {
            if (step == atStep)
            {
                _reached.Set();
                _open.Wait();
            }
        }

        public void WaitUntilReached() => _reached.Wait();

        public void Open() => _open.Set();

        public void Dispose()
        {
            _reached.Dispose();
            _open.Dispose();
        }
    }

    // A real world whose alerts system, which does not exist yet, raises one critical alert.
    private sealed class AlertingWorld(ISteppedWorld world, long alertStep) : ISteppedWorld
    {
        public long StepCount => world.StepCount;

        public StepResult RunStep()
        {
            var result = world.RunStep();
            return result with { HasNewCriticalAlert = result.Step == alertStep };
        }

        public StateHash ComputeHash() => world.ComputeHash();
    }

    private sealed class FakeOwner;

    private readonly record struct Bump(int Amount) : ICommand<FakeOwner>;

    private sealed class BumpCodec : ICommandCodec<Bump>
    {
        public void Write(in Bump command, ICanonicalWriter writer) => writer.Write(command.Amount);

        public Bump Read(ICanonicalReader reader, int version) => new(reader.ReadInt32());
    }

    private sealed class FakeSystem : IHashableState, ICommandHandler<Bump>
    {
        private long _total;

        public string SystemId => "fake.system";

        public void WriteState(ICanonicalWriter writer) => writer.Write(_total);

        public CommandResult Validate(in Bump command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Bump command, in CommandContext context) => _total = (_total * 31) + command.Amount;
    }

    private sealed class Probe(Action<long> body) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new("fake.probe", StepPhase.PerStep, Cadence.EveryStep, [], []);

        public void Run(in StepContext context) => body(context.Step);
    }

    private sealed class FakeGame
    {
        public FakeGame(Action<long>? perStep = null)
        {
            var types = new CommandTypeRegistry(StepSeconds);
            types.Register<Bump, FakeOwner>(
                new CommandDeclaration("test.bump", 1, ApplyStage.General, [CommandOrigin.Player]),
                (in Bump _) => null);
            types.Close();
            Queue = new CommandQueue(types, new EmitterTable([], []));
            var system = new FakeSystem();
            Queue.RegisterHandler(system);
            var codecs = new CommandCodecs(types);
            codecs.Add(new BumpCodec());

            var step = new SimulationStep(
                new WorldTimeParameters(StepSeconds, 2_400, 15, SixAm),
                Queue,
                [new Probe(perStep ?? (_ => { }))]);
            World = new SimulationWorld(step, codecs, [system]);
        }

        public CommandQueue Queue { get; }

        public SimulationWorld World { get; }
    }
}
