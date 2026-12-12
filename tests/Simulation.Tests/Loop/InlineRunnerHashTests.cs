using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class InlineRunnerHashTests
{
    private const int StepSeconds = 60;
    private const int StepsPerDay = 1_440;
    private const int SixAm = 6 * 3_600;
    private const int DeferredDelay = 8;

    // From 6:00, the steps of two days that end at 12:00 or at 24:00.
    private static readonly long[] _hashSteps = [360, 1_080, 1_800, 2_520];

    // CA-B011-1: a hash on every step that ends at 12:00 or 24:00, and on no other.
    [Fact]
    public void Authorize_TwoDays_HashesTheStepsThatEndAtNoonAndAtMidnight()
    {
        var game = new FakeGame();

        game.Runner.Authorize(2 * StepsPerDay);
        var results = game.TakeResults();

        Assert.Equal(Enumerable.Range(1, 2 * StepsPerDay).Select(step => (long)step), results.Select(r => r.Step));
        Assert.Equal(_hashSteps, results.Where(r => r.Hash is not null).Select(r => r.Step));
        Assert.Equal([1_080, 2_520], results.Where(r => r.ClosedDay).Select(r => r.Step));
    }

    // CA-B011-1: the hash of a step is taken once phase 6 is over.
    [Fact]
    public void Authorize_UpToNoon_HashesTheStateThatPhaseSixLeft()
    {
        var game = new FakeGame();

        game.Runner.Authorize(_hashSteps[0]);

        Assert.Equal(game.Runner.HashState(), game.TakeResults()[^1].Hash!.Total);
        Assert.Equal(_hashSteps[0], game.System.AlertPhaseRuns);
    }

    // CA-B011-1: a hash on request on any step.
    [Fact]
    public void HashState_BetweenAnyTwoSteps_FollowsTheState()
    {
        var game = new FakeGame();
        game.Runner.Authorize(7);
        var atSeven = game.Runner.HashState();

        game.Runner.Authorize(8);

        Assert.NotEqual(atSeven, game.Runner.HashState());
    }

    [Fact]
    public void Authorize_UpToAStepAlreadyRun_RunsNothing()
    {
        var game = new FakeGame();
        game.Runner.Authorize(5);
        game.TakeResults();

        game.Runner.Authorize(5);
        game.Runner.RevokeNotStarted();

        Assert.Empty(game.TakeResults());
        Assert.Equal(5, game.World.StepCount);
    }

    // Performance: the hash does not run outside the fixed points.
    [Fact]
    public void Authorize_TwoDays_WritesTheStateOnlyOnTheHashPoints()
    {
        var game = new FakeGame();

        game.Runner.Authorize(2 * StepsPerDay);

        Assert.Equal(_hashSteps.Length, game.System.Writes);
    }

    [Fact]
    public void ComputeHash_OfAWorld_NamesEveryPartOfItsState()
    {
        var ids = new FakeGame().World.ComputeHash().Systems.Select(system => system.SystemId);

        Assert.Equal(["commands", "fake.system", "loop.clock", "loop.deferred_day"], ids);
    }

    // CA-B011-2: the step counter and DetMath.Version.
    [Fact]
    public void ComputeHash_ClockPart_HoldsTheStepCounterAndTheVersionOfDetMath()
    {
        var game = new FakeGame(completedSteps: 41);
        var expected = new CanonicalWriter();
        expected.Write(41L);
        expected.Write(DetMath.Version);
        expected.Write(15);
        expected.Write(SixAm);

        Assert.Equal(expected.ComputeHash(), game.Part("loop.clock"));
    }

    // CA-B011-2: the step counter.
    [Fact]
    public void ComputeHash_WithAnotherStepCounter_Differs() =>
        Assert.NotEqual(new FakeGame(completedSteps: 1).Total(), new FakeGame(completedSteps: 2).Total());

    // CA-B011-2: the queue.
    [Fact]
    public void ComputeHash_WithACommandPending_Differs()
    {
        var game = new FakeGame();
        var idle = game.Total();

        game.Queue.SinkForSystem("fake").Emit(new Bump(0));

        Assert.NotEqual(idle, game.Total());
    }

    // CA-B011-2: the sequences, with nothing left in the queue.
    [Fact]
    public void ComputeHash_AfterACommandOfAnEmitterHasApplied_Differs()
    {
        var emitted = new FakeGame();
        emitted.Queue.SinkForSystem("fake").Emit(new Bump(0));
        emitted.Runner.Authorize(1);
        var silent = new FakeGame();
        silent.Runner.Authorize(1);

        Assert.NotEqual(silent.Total(), emitted.Total());
        Assert.Equal(silent.Part("fake.system"), emitted.Part("fake.system"));
    }

    // CA-B011-2: the deferred day that is pending.
    [Fact]
    public void ComputeHash_WithADeferredDayPending_Differs()
    {
        var closed = new FakeGame(completedSteps: StepsPerDay - 1, startSecondOfDay: 0);
        closed.Runner.Authorize(StepsPerDay);
        var resumed = new FakeGame(completedSteps: StepsPerDay, startSecondOfDay: 0);

        Assert.NotEqual(resumed.Part("loop.deferred_day"), closed.Part("loop.deferred_day"));
        Assert.Equal(resumed.Part("loop.clock"), closed.Part("loop.clock"));
    }

    // CA-B011-3 (CA-15): the second run is given the logged orders of the first.
    [Fact]
    public void Authorize_ReplayingTheOrderLog_GivesTheSameHashesUpToAThousandStepsLater()
    {
        const long k = 500;
        const long last = k + 1_000;
        var played = new FakeGame();
        var original = Play(played, last, (step, inbox) =>
        {
            // Given between two steps, as in a pause, and sealed together with step k + 1.
            if (step == k + 1)
            {
                inbox.Submit(new Bump(3));
                inbox.Submit(new Bump(5));
                inbox.Submit(new Bump(7));
            }
        });
        var replayed = new FakeGame();
        var replay = new OrderLogReplay(played.Queue.OrderLog.Orders);

        var again = Play(replayed, last, replay.FeedStep);

        Assert.Equal(original, again);
        Assert.Equal(played.Queue.OrderLog.Orders, replayed.Queue.OrderLog.Orders);
        Assert.Equal(3, replayed.Queue.OrderLog.Orders.Count);
    }

    // The hashes of the fixed points and the one of the last step, which is asked for.
    private static List<ulong> Play(FakeGame game, long lastStep, System.Action<long, IPlayerCommandInbox> feed)
    {
        for (var step = 1L; step <= lastStep; step++)
        {
            feed(step, game.Queue.PlayerInbox);
            game.Runner.Authorize(step);
        }

        var hashes = game.TakeResults().Where(r => r.Hash is not null).Select(r => r.Hash!.Total).ToList();
        hashes.Add(game.Runner.HashState());
        return hashes;
    }

    private sealed class FakeOwner;

    private readonly record struct Bump(int Amount) : ICommand<FakeOwner>;

    private sealed class BumpCodec : ICommandCodec<Bump>
    {
        public void Write(in Bump command, ICanonicalWriter writer) => writer.Write(command.Amount);

        public Bump Read(ICanonicalReader reader, int version) => new(reader.ReadInt32());
    }

    // Adds up what its commands carry, and counts the steps in phase 6.
    private sealed class FakeSystem : IHashableState, ICommandHandler<Bump>
    {
        private long _total;

        public long AlertPhaseRuns { get; private set; }

        public int Writes { get; private set; }

        public string SystemId => "fake.system";

        public void CountAlertPhase() => AlertPhaseRuns++;

        public void WriteState(ICanonicalWriter writer)
        {
            Writes++;
            writer.Write(_total);
            writer.Write(AlertPhaseRuns);
        }

        public CommandResult Validate(in Bump command, in CommandContext context) => new(true, ReasonCode.None);

        public long Apply(in Bump command, in CommandContext context) => _total = (_total * 31) + command.Amount;
    }

    private sealed class Probe(string id, StepPhase phase, Cadence cadence, System.Action body) : IStepProcess
    {
        public ProcessDescriptor Descriptor { get; } = new(id, phase, cadence, [], []);

        public void Run(in StepContext context) => body();
    }

    private sealed class FakeGame
    {
        public FakeGame(long completedSteps = 0, int startSecondOfDay = SixAm)
        {
            var types = new CommandTypeRegistry(StepSeconds);
            types.Register<Bump, FakeOwner>(
                new CommandDeclaration(
                    "test.bump", 1, ApplyStage.General, [CommandOrigin.Player, CommandOrigin.System]),
                (in Bump _) => null);
            types.Close();
            Queue = new CommandQueue(types, new EmitterTable(["fake"], []));
            Queue.RegisterHandler(System);
            var codecs = new CommandCodecs(types);
            codecs.Add(new BumpCodec());

            var time = new WorldTimeParameters(StepSeconds, 2_400, 15, startSecondOfDay);
            var step = new SimulationStep(
                time,
                Queue,
                [
                    new Probe("fake.alerts", StepPhase.Alerts, Cadence.EveryStep, System.CountAlertPhase),
                    new Probe("fake.deferred", StepPhase.Daily, Cadence.DeferredDayClose, () => { }),
                ],
                deferred: new DeferredDayState(time, DeferredDelay))
            {
                StepCount = completedSteps,
            };

            World = new SimulationWorld(step, codecs, [System]);
            Runner = new InlineSimulationRunner(World);
        }

        public CommandQueue Queue { get; }

        public FakeSystem System { get; } = new();

        public SimulationWorld World { get; }

        public InlineSimulationRunner Runner { get; }

        public ulong Total() => World.ComputeHash().Total;

        public ulong Part(string systemId) =>
            World.ComputeHash().Systems.Single(system => system.SystemId == systemId).Hash;

        public List<StepResult> TakeResults()
        {
            var results = new List<StepResult>();
            while (Runner.TryTakeResult(out var result))
            {
                results.Add(result);
            }

            return results;
        }
    }
}
