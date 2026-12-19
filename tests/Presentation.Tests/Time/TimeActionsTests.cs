using System;
using TheGrass.Presentation.Time;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story herramientas-de-trazado 026: pause and speeds from the keyboard.</summary>
public sealed class TimeActionsTests
{
    private const string PauseToggle = "pause_toggle";
    private const int SpeedCount = 5;

    // CA-H026-1: a paused game runs in the next frame.
    [Fact]
    public void PauseToggle_WhenPaused_ResumesInTheNextFrame()
    {
        var rig = new Rig();

        rig.Actions.Handle(PauseToggle, textFieldHasFocus: false);
        rig.Frame();

        Assert.Equal(TimeRunState.Running, rig.Planner.Requested.Run);
    }

    // CA-H026-1: a running game pauses in that frame.
    [Fact]
    public void PauseToggle_WhenRunning_PausesInTheNextFrame()
    {
        var rig = new Rig();
        rig.Clock.Resume();
        rig.Frame();

        rig.Actions.Handle(PauseToggle, textFieldHasFocus: false);
        rig.Frame();

        Assert.Equal(TimeRunState.Paused, rig.Planner.Requested.Run);
    }

    // CA-H026-1: two presses between two frames leave it as it was, because Toggle is queued, not decided.
    [Fact]
    public void PauseToggle_TwiceBetweenFrames_LeavesTheStateAsItWas()
    {
        var rig = new Rig();

        rig.Actions.Handle(PauseToggle, textFieldHasFocus: false);
        rig.Actions.Handle(PauseToggle, textFieldHasFocus: false);
        rig.Frame();

        Assert.Equal(TimeRunState.Paused, rig.Planner.Requested.Run);
    }

    // CA-H026-2: an automatic pause is left by the key.
    [Fact]
    public void PauseToggle_WhenAutoPaused_LeavesItRunning()
    {
        var rig = new Rig();
        rig.Runner.Alerts[3] = ["x"];
        rig.Clock.ChooseSpeed(FiftyTimes);
        for (var frame = 0; frame < 30; frame++)
        {
            rig.Frame();
        }

        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);

        rig.Actions.Handle(PauseToggle, textFieldHasFocus: false);
        rig.Frame();

        Assert.Equal(TimeRunState.Running, rig.Planner.Requested.Run);
    }

    // CA-H026-3: speed_n chooses speed n-1 and runs, also from pause.
    [Theory]
    [InlineData("speed_1", 0)]
    [InlineData("speed_3", 2)]
    [InlineData("speed_5", 4)]
    public void SpeedKey_ChoosesTheSpeedAndRuns(string action, int index)
    {
        var rig = new Rig();

        var taken = rig.Actions.Handle(action, textFieldHasFocus: false);
        rig.Frame();

        Assert.True(taken);
        Assert.Equal(new TimeControlState(TimeRunState.Running, index), rig.Planner.Requested);
    }

    // CA-H026-3: fewer speeds than n: nothing is asked and nothing is thrown.
    [Fact]
    public void SpeedKey_BeyondTheSpeeds_AsksNothing()
    {
        var rig = new Rig(speedCount: 3);

        var exception = Record.Exception(() => rig.Actions.Handle("speed_4", textFieldHasFocus: false));
        rig.Frame();

        Assert.Null(exception);
        Assert.Equal(TimeRunState.Paused, rig.Planner.Requested.Run);
    }

    // CA-H026-4: with a text field focused, the keys are the field's.
    [Theory]
    [InlineData(PauseToggle)]
    [InlineData("speed_2")]
    public void WithATextFieldFocused_NothingIsAsked(string action)
    {
        var rig = new Rig();

        var taken = rig.Actions.Handle(action, textFieldHasFocus: true);
        rig.Frame();

        Assert.False(taken);
        Assert.Equal(TimeRunState.Paused, rig.Planner.Requested.Run);
    }

    [Fact]
    public void AnActionOfAnotherContext_IsNotTaken()
    {
        var rig = new Rig();

        Assert.False(rig.Actions.Handle("zoom_in", textFieldHasFocus: false));
    }

    private sealed class Rig : IDisposable
    {
        private static readonly TimeSpan FrameLength = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 60);
        private readonly ManualTime _time = new();

        public Rig(int speedCount = SpeedCount)
        {
            Planner = new StepPlanner(Proposed(), StepSeconds);
            Planner.FinishSettling();
            var autoPause = new AutoPause(Runner, Proposed(), StepSeconds);
            var steps = new StepClock(
                Planner, Runner, _time, new Calendar(StepSeconds, 15, 6 * 3_600), autoPause: autoPause);
            Clock = new GameClock(steps, this, () => { });
            Actions = new TimeActions(Clock, speedCount);
        }

        public FakeRunner Runner { get; } = new();

        public StepPlanner Planner { get; }

        public GameClock Clock { get; }

        public TimeActions Actions { get; }

        public void Frame()
        {
            _time.Now += FrameLength;
            Clock.Frame();
        }

        public void Dispose()
        {
        }
    }
}
