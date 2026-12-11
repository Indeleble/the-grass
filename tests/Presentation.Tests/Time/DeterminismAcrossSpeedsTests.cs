using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

// No test waits on real time: the clock is injected and a threaded run is only polled.
public sealed class DeterminismAcrossSpeedsTests
{
    // Three days from 6:00 on day 1: noon and midnight of each.
    private const long Steps = 4_000;

    private static readonly TimeInput Space = new(TimeAction.Toggle);

    private static TimeInput Choose(int speed) => new(TimeAction.ChooseSpeed, speed);

    private sealed record Play
    {
        public int Speed { get; init; } = ClockRig.OneTimes;

        public TimeSettings Settings { get; init; } = Proposed();

        public double FrameSeconds { get; init; } = 1.0 / 60;

        /// <summary>Pauses and speed changes at frames drawn from a fixed seed.</summary>
        public bool IsInterrupted { get; init; }

        public bool IsAdaptive { get; init; }

        /// <summary>Most steps the runner finishes in a frame; null runs them as authorized.</summary>
        public int? StepsPerFrame { get; init; }

        public bool IsThreaded { get; init; }

        public int PartitionThreads { get; init; } = 1;

        public Action<long, IPlayerCommandInbox> Orders { get; init; } = DeterminismFakeWorld.FixedOrders;

        public long? ForcedDivergenceStep { get; init; }
    }

    private sealed record Played(
        IReadOnlyList<(long Step, ulong Hash)> Hashes, IReadOnlyList<long> Published, OrderLog Log);

    private static Played Run(Play play)
    {
        using var partitions = new PartitionRunner(play.PartitionThreads);
        var world = new DeterminismFakeWorld(play.Orders, partitions, play.ForcedDivergenceStep);
        using var threaded = play.IsThreaded ? new ThreadedSimulationRunner(world.World) : null;
        ISimulationRunner runner = (ISimulationRunner?)threaded ?? new InlineSimulationRunner(world.World);
        var results = PlayFrames(play, runner);

        var hashes = results
            .Where(result => result.Hash is not null && result.Step <= Steps)
            .Select(result => (result.Step, result.Hash!.Total))
            .ToList();
        return new Played(hashes, [.. results.Select(result => result.Step)], world.Queue.OrderLog);
    }

    private static List<StepResult> PlayFrames(Play play, ISimulationRunner runner)
    {
        var throttled = play.StepsPerFrame is { } budget ? new ThrottledRunner(runner, budget) : null;
        var time = new ManualTime();
        var planner = new StepPlanner(play.Settings, StepSeconds);
        var clock = new StepClock(planner, throttled ?? runner, time, new Calendar(StepSeconds, 15, 6 * 3_600));
        var adaptive = new AdaptiveMode(planner, Number("4"), play.Settings.DayRealSeconds);
        var interruptions = new Random(7);
        planner.FinishSettling();

        var results = new List<StepResult>();
        var inputs = new List<TimeInput> { Choose(play.Speed) };
        for (var frame = 0; results.Count == 0 || results[^1].Step < Steps; frame++)
        {
            time.Now += TimeSpan.FromSeconds(play.FrameSeconds);
            adaptive.Follow(play.IsAdaptive && frame / 500 % 2 == 0);
            throttled?.Work();
            results.AddRange(clock.Frame([.. inputs]));
            inputs.Clear();
            Interrupt(play.IsInterrupted ? interruptions : null, planner, inputs);
            Thread.Yield();
        }

        return results;
    }

    // Leaves the pause often enough to get to the end.
    private static void Interrupt(Random? random, StepPlanner planner, List<TimeInput> inputs)
    {
        if (random is null)
        {
            return;
        }

        var isPaused = planner.Requested.Run != TimeRunState.Running;
        if (random.Next(isPaused ? 20 : 300) == 0)
        {
            inputs.Add(Space);
        }

        if (!isPaused && random.Next(500) == 0)
        {
            inputs.Add(Choose(random.Next(ClockRig.OneTimes, ClockRig.FiftyTimes + 1)));
        }
    }

    private static readonly Lazy<Played> Reference = new(() => Run(new Play()));

    public static TheoryData<string> Variants() => [.. VariantPlays().Keys];

    private static Dictionary<string, Play> VariantPlays() => new(StringComparer.Ordinal)
    {
        ["5x"] = new() { Speed = ClockRig.FiveTimes },
        ["50x"] = new() { Speed = ClockRig.FiftyTimes },
        ["0.1x"] = new() { Speed = 0, FrameSeconds = 1 },
        ["adaptive"] = new() { IsAdaptive = true, FrameSeconds = 0.5 },
        ["flat slots"] = new() { Settings = Proposed() with { Slots = Slots("0:00-24:00:1") } },
        ["240 s day"] = new() { Settings = Proposed() with { DayRealSeconds = Number("240") } },
        ["pauses and speed changes"] = new() { IsInterrupted = true },
        ["inflated cost"] = new() { Speed = ClockRig.FiftyTimes, StepsPerFrame = 1 },
        ["own thread"] = new() { Speed = ClockRig.FiftyTimes, IsThreaded = true },
        ["own thread, interrupted"] = new() { IsThreaded = true, IsInterrupted = true },
        ["8 threads"] = new() { PartitionThreads = 8 },
        ["8 threads on own thread"] = new() { PartitionThreads = 8, IsThreaded = true },
    };

    // CA-20, CA-21 and CA-B022-1: the hashes at noon and midnight of every day.
    [Theory]
    [MemberData(nameof(Variants))]
    public void TheSameOrders_GiveTheSameHashes_HoweverTheGameIsPlayed(string variant)
    {
        var played = Run(VariantPlays()[variant]);

        Assert.Equal(6, Reference.Value.Hashes.Count);
        Assert.Equal(Reference.Value.Hashes, played.Hashes);
        // No step is skipped (CA-21).
        Assert.Equal(Enumerable.Range(1, played.Published.Count).Select(step => (long)step), played.Published);
    }

    // CA-15b: the log holds the player's orders only, and replaying it gives the same hashes.
    [Fact]
    public void ReplayingTheOrderLog_GivesTheSameHashes_WithoutLoggingModOrTimeControls()
    {
        var original = Run(new Play { IsInterrupted = true });
        var replay = new OrderLogReplay(original.Log.Orders);

        var replayed = Run(new Play { Orders = replay.FeedStep, Speed = ClockRig.FiftyTimes });

        Assert.Equal(7, original.Log.Orders.Count);
        Assert.Equal(original.Log.Orders, replayed.Log.Orders);
        Assert.Equal(original.Hashes, replayed.Hashes);
    }

    // The comparison does see a divergence: one altered step changes every hash after it.
    [Fact]
    public void AnAlteredStep_ChangesTheHashesFromThereOn()
    {
        var altered = Run(new Play { ForcedDivergenceStep = 1_500 });

        var equal = Reference.Value.Hashes.Zip(altered.Hashes).Select(pair => pair.First == pair.Second);

        Assert.Equal([true, true, false, false, false, false], equal);
    }

    // CA-13: a pause consumes neither steps nor time of the world.
    [Fact]
    public void SixtySecondsInPause_ChangeNeitherTheHashNorTheStepCount()
    {
        using var partitions = new PartitionRunner(1);
        var world = new DeterminismFakeWorld(DeterminismFakeWorld.FixedOrders, partitions);
        var runner = new InlineSimulationRunner(world.World);
        var time = new ManualTime();
        var planner = new StepPlanner(Proposed(), StepSeconds);
        var clock = new StepClock(planner, runner, time, new Calendar(StepSeconds, 15, 6 * 3_600));
        planner.FinishSettling();
        clock.Frame(Choose(ClockRig.FiveTimes));
        for (var frame = 0; frame < 600; frame++)
        {
            time.Now += ClockRig.FrameLength;
            clock.Frame();
        }

        // The pause takes effect when the step in progress ends.
        clock.Frame(Space);
        time.Now += TimeSpan.FromSeconds(1);
        clock.Frame();
        var steps = world.World.StepCount;
        var hash = runner.HashState();

        for (var frame = 0; frame < 3_600; frame++)
        {
            time.Now += ClockRig.FrameLength;
            Assert.Empty(clock.Frame());
        }

        Assert.Equal(TimeRunState.Paused, planner.Effective.Run);
        Assert.Equal(steps, world.World.StepCount);
        Assert.Equal(hash, runner.HashState());
    }
}
