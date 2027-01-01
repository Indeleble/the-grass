using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Presentation.Tests.Support;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 017: CA-16b, CA-16c, CA-22, CA-22b and CA-24.</summary>
public class StepClockTests
{
    private const int StepsPerDay = 1_440;

    // The 300 steps per second of CA-16b are those of a 240 s day.
    private static TimeSettings ShortDay => Proposed() with { DayRealSeconds = Number("240") };

    [Fact]
    public void Ca16b_AtFiftyTimes_PublishesThreeHundredStepsASecond()
    {
        var rig = new ClockRig(ShortDay);
        rig.Resume(FiftyTimes);

        var perFrame = Enumerable.Range(0, 60).Select(_ => rig.Frame().Count).ToList();

        Assert.InRange(perFrame.Sum(), 299, 301);
        Assert.Contains(perFrame, count => count >= 5);
    }

    [Fact]
    public void Ca16b_APause_TakesEffectWhenTheStepInProgressIsPublished()
    {
        var rig = new ClockRig();
        rig.Resume(OneTimes);
        rig.Frames(10);

        rig.Frame(new TimeInput(TimeAction.Pause));

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
        Assert.Equal(TimeRunState.Paused, rig.Planner.Requested.Run);

        rig.Frames(60);

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
        Assert.Equal([1L], rig.Published);
        Assert.Equal([1L], rig.Runner.Run);
    }

    [Fact]
    public void Ca16c_AfterAPause_ThereIsNoBurst()
    {
        var rig = new ClockRig();
        rig.Resume(OneTimes);
        rig.Frames(60);
        rig.Frame(new TimeInput(TimeAction.Pause));
        rig.Frames(600);
        var before = rig.Runner.Run.Count;

        rig.Frame(new TimeInput(TimeAction.Resume));
        var atResume = rig.Runner.Run.Count;
        rig.Frame();

        Assert.Equal(before, atResume);
        Assert.Equal(before + 1, rig.Runner.Run.Count);
    }

    [Theory]
    [InlineData(null, "Paused")]
    [InlineData(FiveTimes, "Running")]
    public void Ca16c_WithStepsPending_TheActionTakesEffectInItsFrame(int? speed, string state)
    {
        var rig = Lagging(out var lastRun);

        rig.Frame(speed is { } index ? new TimeInput(TimeAction.ChooseSpeed, index) : new TimeInput(TimeAction.Pause));

        Assert.Equal(state, rig.Planner.Effective.Run.ToString());
        Assert.Equal(lastRun, rig.Published[^1]);
    }

    [Fact]
    public void Ca16c_PendingSteps_DoNotRunBeforeThePause_AndTheNextOneIsTheFirstOfThem()
    {
        var rig = Lagging(out var lastRun);
        rig.Frame(new TimeInput(TimeAction.Pause));
        rig.Frames(30);

        Assert.Equal(lastRun, rig.Runner.Run[^1]);

        rig.Runner.StepsPerFrame = null;
        var published = rig.Published.Count;
        rig.Frame(new TimeInput(TimeAction.Resume));
        rig.Frames(2);

        Assert.Equal(lastRun + 1, rig.Published[published]);
    }

    [Fact]
    public void Ca16c_AfterASpeedChangeWithBacklog_ThereIsNoBurstAndNoGap()
    {
        var rig = Lagging(out var lastRun);

        var atChange = rig.Frame(new TimeInput(TimeAction.ChooseSpeed, FiveTimes)).Count;
        rig.Runner.StepsPerFrame = 100;
        var next = rig.Frame().Count;

        Assert.InRange(atChange, 0, 1);
        Assert.InRange(next, 0, 1);
        rig.Frames(60);
        Assert.True(rig.Published.Count > lastRun);
        AssertNoGaps(rig.Published);
    }

    [Fact]
    public void Ca22_TheBacklogBeyondTheCap_IsLostAsRealTime()
    {
        var rig = new ClockRig(ShortDay);
        rig.Resume(FiftyTimes);
        rig.Runner.StepsPerFrame = 2.5;
        while (rig.Runner.Run.Count < StepsPerDay)
        {
            rig.Frame();
        }

        rig.Runner.StepsPerFrame = 1_000;
        var before = rig.Runner.Run.Count;
        var most = 0;
        for (var i = 0; i < 60; i++)
        {
            var ran = rig.Runner.Run.Count;
            rig.Frame();
            most = System.Math.Max(most, rig.Runner.Run.Count - ran);
        }

        Assert.InRange(most, 5, 10);
        Assert.InRange(rig.Runner.Run.Count - before, 295, 311);
        AssertNoGaps(rig.Published);
    }

    [Fact]
    public void Ca22b_NoFrameRunsMoreStepsThanTheCap()
    {
        var rig = new ClockRig(ShortDay, stepCap: 3);
        rig.Resume(FiftyTimes);

        for (var i = 0; i < 60; i++)
        {
            var ran = rig.Runner.Run.Count;
            rig.Frame();
            Assert.InRange(rig.Runner.Run.Count - ran, 0, 3);
        }

        AssertNoGaps(rig.Published);
    }

    [Fact]
    public void Ca24_APauseDuringTheLastStepOfTheDay_LetsTheDayChangeAndStops()
    {
        // The game starts at 06:00: step 1080 is the one that ends at 24:00. At 5x each lasts two frames.
        var rig = new ClockRig(ShortDay with { Slots = Slots("0:00-24:00:1") });
        rig.Resume(FiveTimes);
        while (rig.Runner.Run.Count < 1_080)
        {
            rig.Frame();
        }

        var closes = new List<bool>();
        closes.AddRange(rig.Frame(new TimeInput(TimeAction.Pause)).Select(result => result.ClosedDay));
        closes.AddRange(rig.Frame().Select(result => result.ClosedDay));
        rig.Frames(30);

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
        Assert.Equal(1_080, rig.Runner.Run[^1]);
        Assert.Equal(1_080, rig.Published[^1]);
        Assert.Contains(true, closes);
    }

    // Where the deliberate reservations go: an object stored in a static field escapes the frame, so it needs the heap.
    private static object? _sink;

    [Theory]
    [InlineData(5.0)]
    [InlineData(2.5)]
    public void Frame_RunningClock_AllocatesNothingOverSixHundredFrames(double stepsPerFrame)
    {
        // At 2.5 steps per frame the runner is behind the 5 due, so stretches pile up and the cap loses time.
        Assert.Equal(0, BytesOfFrames(stepsPerFrame, rig => rig.Clock.Frame()));
    }

    [Fact]
    public void BytesOfFrames_AFrameThatReservesMemory_IsReported()
    {
        var bytes = BytesOfFrames(5.0, rig =>
        {
            rig.Clock.Frame();
            _sink = new object();
        });

        Assert.True(bytes > 0);
    }

    // Stands for a spurious reading of the counter: bytes that show once and do not come back.
    // `frames` is not reset between allocation windows, so only the first window reserves and the
    // rest read zero. The test depends on AllocationWindows.Smallest going on to another window:
    // if it stopped at the first one, this would fail.
    [Fact]
    public void BytesOfFrames_AReadingThatDoesNotRepeat_IsNotReported()
    {
        var frames = 0;

        var bytes = BytesOfFrames(5.0, rig =>
        {
            rig.Clock.Frame();
            if (frames++ == 0)
            {
                _sink = new object();
            }
        });

        Assert.Equal(0, bytes);
    }

    // Stands for a list that grows with the game: the clock reserves once, the same number of frames after it starts.
    [Fact]
    public void BytesOfFrames_AReservationMadeOncePerGame_IsReported()
    {
        ClockRig? game = null;
        var frames = 0;

        var bytes = BytesOfFrames(5.0, rig =>
        {
            if (!ReferenceEquals(rig, game))
            {
                (game, frames) = (rig, 0);
            }

            rig.Clock.Frame();
            if (++frames == 300)
            {
                _sink = new object();
            }
        });

        Assert.True(bytes > 0);
    }

    private static ClockRig WarmedUp(double stepsPerFrame)
    {
        var rig = new ClockRig(ShortDay);
        rig.Resume(FiftyTimes);
        rig.Runner.StepsPerFrame = stepsPerFrame;
        rig.Frames(120);
        return rig;
    }

    /// <summary>
    /// Bytes the runtime counts for this thread inside <paramref name="frame"/> over six hundred frames of a warmed-up
    /// clock: the smallest reading of <see cref="AllocationWindows"/>, with a new clock for each window.
    /// </summary>
    private static long BytesOfFrames(double stepsPerFrame, Action<ClockRig> frame) =>
        AllocationWindows.Smallest(() => BytesOfOneWindow(WarmedUp(stepsPerFrame), frame));

    private static long BytesOfOneWindow(ClockRig rig, Action<ClockRig> frame)
    {
        var allocated = 0L;
        for (var i = 0; i < 600; i++)
        {
            rig.Time.Now += ClockRig.FrameLength;
            rig.Runner.Work();
            var before = GC.GetAllocatedBytesForCurrentThread();
            frame(rig);
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        return allocated;
    }

    [Fact]
    public void Frame_WithLateStretchesAndTheCap_PublishesTheSameStepsInTheSameOrder()
    {
        var rig = new ClockRig(ShortDay, stepCap: 3);
        rig.Resume(FiftyTimes);
        rig.Runner.StepsPerFrame = 2.5;

        var perFrame = new System.Text.StringBuilder();
        for (var frame = 0; frame < 200; frame++)
        {
            perFrame.Append(rig.Frame().Count);
        }

        var text = perFrame.ToString();
        // Fixed from the run before story 033 (the clock published the same before and after).
        Assert.Equal("032323232323|232323232323|498|498|124251", $"{text[..12]}|{text[^12..]}|{rig.Published.Count}|{rig.Published[^1]}|{rig.Published.Sum()}");
    }

    /// <summary>At 50x with a runner that stops finishing, so that steps are due and not run.</summary>
    private static ClockRig Lagging(out long lastRun)
    {
        var rig = new ClockRig(ShortDay);
        rig.Resume(FiftyTimes);
        rig.Frames(10);
        rig.Runner.StepsPerFrame = 0;
        rig.Frames(3);
        lastRun = rig.Runner.Run[^1];
        return rig;
    }

    private static void AssertNoGaps(List<long> published) =>
        Assert.Equal(Enumerable.Range(1, published.Count).Select(step => (long)step), published);
}
