using System;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 019: CA-18d, CA-18e and CA-18f.</summary>
public class ResumeGuardTests
{
    private static readonly TimeSpan Start = TimeSpan.FromSeconds(1);

    private static TimeSpan Ms(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    // CA-18d (a), (b), (c).
    [Theory]
    [InlineData("space", 499)]
    [InlineData("key50", 499)]
    [InlineData("enter5", 100)]
    public void Ca18d_AKeyboardResumeInsideTheGuard_DoesNothingButTheNotice(string press, int after)
    {
        var (rig, effect) = AutoPaused();

        rig.FrameAt(effect + Ms(500), Input(press, effect + Ms(after)));

        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);
        Assert.Equal(new TimeControlState(TimeRunState.AutoPaused, FiveTimes), rig.Planner.Requested);
        Assert.True(rig.Guard.IsNoticeVisible(effect + Ms(500)));
    }

    // CA-18d (d) to (h).
    [Theory]
    [InlineData("click5", 100, FiveTimes)]
    [InlineData("click50", 100, FiftyTimes)]
    [InlineData("space", 500, FiveTimes)]
    [InlineData("enter5", 500, FiveTimes)]
    [InlineData("key1", 500, OneTimes)]
    public void Ca18d_AClickOrAPressAfterTheGuard_Resumes(string press, int after, int speed)
    {
        var (rig, effect) = AutoPaused();

        rig.FrameAt(effect + Ms(600), Input(press, effect + Ms(after)));

        Assert.Equal(new TimeControlState(TimeRunState.Running, speed), rig.Planner.Effective);
    }

    [Fact]
    public void Ca18d_WithAGuardOfZero_SpaceResumesAtOnce()
    {
        var (rig, effect) = AutoPaused(Proposed() with { ResumeGuardMs = 0 });

        rig.FrameAt(effect, Input("space", effect));

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
    }

    [Fact]
    public void Ca18d_AManualPause_HasNoGuard()
    {
        var rig = new ClockRig();
        rig.Resume(FiveTimes);
        rig.Frame(new TimeInput(TimeAction.Pause));
        rig.Frames(10);

        rig.Frame(new TimeInput(TimeAction.Toggle, At: rig.Time.Now));

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
    }

    // CA-18d (n) and (o): the pause button acts during the guard, which goes on by time.
    [Theory]
    [InlineData(100, "Paused")]
    [InlineData(600, "Running")]
    public void Ca18d_ThePauseButtonDoesNotEndTheGuard(int spaceAfter, string state)
    {
        var (rig, effect) = AutoPaused();

        rig.FrameAt(effect + Ms(50), new TimeInput(TimeAction.Pause, At: effect + Ms(50)));

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
        Assert.False(rig.Guard.IsNoticeVisible(effect + Ms(50)));

        rig.FrameAt(effect + Ms(spaceAfter), Input("space", effect + Ms(spaceAfter)));

        Assert.Equal(state, rig.Planner.Effective.Run.ToString());
    }

    // CA-18d (q) and (s): processed in the frame that shows the pause, whatever the instant of the press.
    [Theory]
    [InlineData(5)]
    [InlineData(-5)]
    public void Ca18d_APressTakenInTheFrameThatShowsThePause_DoesNotResume(int after)
    {
        var (rig, effect) = Stepping();

        rig.FrameAt(effect + Ms(10), Input("space", effect + Ms(after)));

        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);
        Assert.True(rig.Guard.IsNoticeVisible(effect + Ms(10)));
    }

    // CA-18d (r): the pause is seen late, so the guard is counted from the frame that shows it.
    [Theory]
    [InlineData(600, "AutoPaused")]
    [InlineData(800, "Running")]
    public void Ca18d_ALatePause_ExtendsTheGuard(int after, string state)
    {
        var (rig, effect) = Stepping(slow: true);
        rig.FrameAt(effect + Ms(100));
        rig.Runner.StepsPerFrame = 10;
        rig.FrameAt(effect + Ms(300));

        rig.FrameAt(effect + Ms(after), Input("space", effect + Ms(after)));

        Assert.Equal(state, rig.Planner.Effective.Run.ToString());
    }

    // CA-18e.
    [Fact]
    public void Ca18e_AHeldKey_CountsOnlyItsFirstPress()
    {
        var rig = new ClockRig();
        rig.Resume(OneTimes);
        rig.Frames(5);

        rig.Frame(new TimeInput(TimeAction.Toggle));
        for (var i = 0; i < 120; i++)
        {
            rig.Frame(new TimeInput(TimeAction.Toggle, IsRepeat: true));
        }

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
    }

    [Fact]
    public void Ca18f_TheNoticeStaysAfterTheGuardEnds()
    {
        var (rig, effect) = AutoPaused();

        rig.FrameAt(effect + Ms(110), Input("space", effect + Ms(100)));

        Assert.True(rig.Guard.IsNoticeVisible(effect + Ms(100) + Ms(2_000) - FrameLength));
        Assert.False(rig.Guard.IsNoticeVisible(effect + Ms(100) + Ms(2_000)));
    }

    private static TimeInput Input(string press, TimeSpan at) => press switch
    {
        "space" => new(TimeAction.Toggle, At: at),
        "key1" => new(TimeAction.ChooseSpeed, OneTimes, at),
        "key50" => new(TimeAction.ChooseSpeed, FiftyTimes, at),
        "enter5" => new(TimeAction.ChooseSpeed, FiveTimes, at),
        "click5" => new(TimeAction.ChooseSpeed, FiveTimes, at, FromPointer: true),
        "click50" => new(TimeAction.ChooseSpeed, FiftyTimes, at, FromPointer: true),
        _ => throw new ArgumentOutOfRangeException(nameof(press)),
    };

    /// <summary>At 5x, with the step that raises the alert authorized and still in progress.</summary>
    private static (ClockRig Rig, TimeSpan Effect) Stepping(TimeSettings? settings = null, bool slow = false)
    {
        var rig = new ClockRig(settings);
        rig.Runner.Alerts[1] = ["x"];
        rig.FrameAt(Start, new TimeInput(TimeAction.ChooseSpeed, FiveTimes));
        rig.Runner.StepsPerFrame = slow ? 0 : null;
        rig.FrameAt(Start + Ms(10));
        var step = rig.Planner.StepDuration;
        return (rig, Start + TimeSpan.FromTicks(step.FloorOf(TimeSpan.TicksPerSecond)));
    }

    private static (ClockRig Rig, TimeSpan Effect) AutoPaused(TimeSettings? settings = null)
    {
        var (rig, effect) = Stepping(settings);
        rig.FrameAt(effect);
        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);
        return (rig, effect);
    }
}
