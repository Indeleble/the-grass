using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 019: CA-18g, the states and chosen speed of the planner.</summary>
public class RequestedStateTests
{
    // Two actions inside the first step at 1x; 'alert' makes that step raise one.
    [Theory]
    [InlineData("space space", false, "Running", OneTimes)] // (a)
    [InlineData("space key50", false, "Running", FiftyTimes)] // (b)
    [InlineData("space space", true, "AutoPaused", OneTimes)] // (c)
    [InlineData("space pauseButton", false, "Paused", OneTimes)] // (d)
    [InlineData("space click50", false, "Running", FiftyTimes)] // (e)
    [InlineData("key50 space", false, "Paused", FiftyTimes)] // (f)
    [InlineData("key50", true, "AutoPaused", FiftyTimes)] // (g)
    [InlineData("key50 key1", false, "Running", OneTimes)] // (h)
    [InlineData("key50 space", true, "Paused", FiftyTimes)] // (i)
    public void Ca18g_ActionsInsideAStep_ApplyToTheRequestedState(string presses, bool alert, string state, int chosen)
    {
        var rig = new ClockRig();
        if (alert)
        {
            rig.Runner.Alerts[1] = ["x"];
        }

        rig.Resume(OneTimes);
        rig.Frame();
        foreach (var press in presses.Split(' '))
        {
            rig.Frame(press switch
            {
                "space" => new TimeInput(TimeAction.Toggle),
                "pauseButton" => new TimeInput(TimeAction.Pause, FromPointer: true),
                "key1" => new TimeInput(TimeAction.ChooseSpeed, OneTimes),
                "key50" => new TimeInput(TimeAction.ChooseSpeed, FiftyTimes),
                _ => new TimeInput(TimeAction.ChooseSpeed, FiftyTimes, FromPointer: true),
            });
        }

        // The step at 06:00 lasts less than a second: it is published within these frames.
        while (rig.Published.Count == 0)
        {
            rig.Frame();
        }

        Assert.Equal(state, rig.Planner.Effective.Run.ToString());
        Assert.Equal(chosen, rig.Planner.Effective.ChosenSpeed);
    }

    [Fact]
    public void Ca18g_TheChosenSpeedChangesWhenTheActionIsAccepted()
    {
        var rig = new ClockRig();
        rig.Resume(OneTimes);
        rig.Frame();

        rig.Frame(new TimeInput(TimeAction.ChooseSpeed, FiftyTimes));

        Assert.Equal(FiftyTimes, rig.Planner.ChosenSpeed);
        Assert.Equal(OneTimes, rig.Planner.Effective.ChosenSpeed);
    }
}
