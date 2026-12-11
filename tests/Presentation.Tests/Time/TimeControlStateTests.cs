using System;
using System.Linq;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 016: CA-05, CA-19, CA-29 and CA-44.</summary>
public class TimeControlStateTests
{
    private const int OneTimes = 2;
    private const int FiveTimes = 3;
    private const int FiftyTimes = 4;

    // CA-19: one row per cell; 'alert' is a new critical alert with the option on and out of its cooldown.
    [Theory]
    [InlineData("Stopped", "pause", "Stopped", OneTimes)]
    [InlineData("Stopped", "resume", "Stopped", OneTimes)]
    [InlineData("Stopped", "space", "Stopped", OneTimes)]
    [InlineData("Stopped", "speed0", "Stopped", OneTimes)]
    [InlineData("Stopped", "speed1", "Stopped", OneTimes)]
    [InlineData("Stopped", "speed2", "Stopped", OneTimes)]
    [InlineData("Stopped", "alert", "Stopped", OneTimes)]
    [InlineData("Stopped", "silentAlert", "Stopped", OneTimes)]
    [InlineData("Running", "pause", "Paused", FiveTimes)]
    [InlineData("Running", "resume", "Running", FiveTimes)]
    [InlineData("Running", "space", "Paused", FiveTimes)]
    [InlineData("Running", "speed0", "Running", 0)]
    [InlineData("Running", "speed1", "Running", 1)]
    [InlineData("Running", "speed2", "Running", 2)]
    [InlineData("Running", "alert", "AutoPaused", FiveTimes)]
    [InlineData("Running", "silentAlert", "Running", FiveTimes)]
    [InlineData("Paused", "pause", "Paused", FiveTimes)]
    [InlineData("Paused", "resume", "Running", FiveTimes)]
    [InlineData("Paused", "space", "Running", FiveTimes)]
    [InlineData("Paused", "speed0", "Running", 0)]
    [InlineData("Paused", "speed1", "Running", 1)]
    [InlineData("Paused", "speed2", "Running", 2)]
    [InlineData("Paused", "alert", "Paused", FiveTimes)]
    [InlineData("Paused", "silentAlert", "Paused", FiveTimes)]
    [InlineData("AutoPaused", "pause", "Paused", FiveTimes)]
    [InlineData("AutoPaused", "resume", "Running", FiveTimes)]
    [InlineData("AutoPaused", "space", "Running", FiveTimes)]
    [InlineData("AutoPaused", "speed0", "Running", 0)]
    [InlineData("AutoPaused", "speed1", "Running", 1)]
    [InlineData("AutoPaused", "speed2", "Running", 2)]
    [InlineData("AutoPaused", "alert", "AutoPaused", FiveTimes)]
    [InlineData("AutoPaused", "silentAlert", "AutoPaused", FiveTimes)]
    public void Ca19_EveryCellOfTheTableOfStates(string from, string entry, string to, int chosen)
    {
        var run = Enum.Parse<TimeRunState>(from);
        var state = new TimeControlState(run, run == TimeRunState.Stopped ? OneTimes : FiveTimes);

        var next = entry switch
        {
            "pause" => state.Apply(new(TimeAction.Pause)),
            "resume" => state.Apply(new(TimeAction.Resume)),
            "space" => state.Apply(new(TimeAction.Toggle)),
            "alert" => state.AutoPause(),
            "silentAlert" => state,
            _ => state.Apply(new(TimeAction.ChooseSpeed, entry[^1] - '0')),
        };

        Assert.Equal(new TimeControlState(Enum.Parse<TimeRunState>(to), chosen), next);
    }

    [Fact]
    public void ANewPlanner_IsStoppedAtTheReferenceSpeed()
    {
        var planner = new StepPlanner(Proposed(), StepSeconds);

        Assert.Equal(new TimeControlState(TimeRunState.Stopped, OneTimes), planner.Effective);
        Assert.Equal(planner.Effective, planner.Requested);
    }

    [Fact]
    public void Ca05_WhileStopped_NothingChanges()
    {
        var planner = new StepPlanner(Proposed(), StepSeconds);

        planner.Request(new(TimeAction.Resume));
        planner.Request(new(TimeAction.Pause));
        planner.Request(new(TimeAction.Toggle));
        planner.Request(new(TimeAction.ChooseSpeed, FiftyTimes));
        planner.CompleteStep(pausesForAlert: true);

        Assert.Equal(new TimeControlState(TimeRunState.Stopped, OneTimes), planner.Effective);
        Assert.Equal(planner.Effective, planner.Requested);
    }

    [Fact]
    public void AfterSettling_TheGameWaitsInPause()
    {
        var planner = new StepPlanner(Proposed(), StepSeconds);

        planner.FinishSettling();

        Assert.Equal(TimeRunState.Paused, planner.Effective.Run);
    }

    [Fact]
    public void ALoadedGame_StartsInPauseAtTheReferenceSpeed()
    {
        var planner = Running();
        planner.Request(new(TimeAction.ChooseSpeed, FiftyTimes));

        planner.Load();

        Assert.Equal(new TimeControlState(TimeRunState.Paused, OneTimes), planner.Effective);
        Assert.Equal(planner.Effective, planner.Requested);
    }

    [Fact]
    public void Ca29_ChangingSpeedDuringAStep_KeepsItsDuration()
    {
        // The figures of CA-29 are those of a 240 s day.
        var planner = Running(Proposed() with { DayRealSeconds = Number("240") });
        var first = planner.BeginStep(SecondOfDay("7:39"));

        planner.Request(new(TimeAction.ChooseSpeed, FiftyTimes));

        AssertSeconds(0.1807, 0.0005, first);
        Assert.Equal(first, planner.StepDuration);
        Assert.Equal(OneTimes, planner.Effective.ChosenSpeed);
        Assert.Equal(FiftyTimes, planner.Requested.ChosenSpeed);

        planner.CompleteStep();

        AssertSeconds(0.00333, 0.00005, planner.BeginStep(SecondOfDay("7:40")));
    }

    [Fact]
    public void WithNoStepInProgress_ARequestTakesEffectAtOnce()
    {
        var planner = Running();

        planner.Request(new(TimeAction.Pause));

        Assert.Equal(TimeRunState.Paused, planner.Effective.Run);
    }

    [Fact]
    public void SpacePressedTwiceDuringAStep_CancelsThePause()
    {
        var planner = Running();
        planner.BeginStep(0);

        planner.Request(new(TimeAction.Toggle));
        planner.Request(new(TimeAction.Toggle));
        planner.CompleteStep();

        Assert.Equal(TimeRunState.Running, planner.Effective.Run);
    }

    [Fact]
    public void Ca44_KeysChooseByIndex_AndTheValuesComeFromTheData()
    {
        var planner = new StepPlanner(Proposed() with { Speeds = Numbers("1 2 10") }, StepSeconds);
        planner.FinishSettling();

        var chosen = Enumerable.Range(0, 3).Select(index =>
        {
            planner.Request(new(TimeAction.ChooseSpeed, index));
            return planner.Speeds[planner.Effective.ChosenSpeed];
        });

        Assert.Equal(Numbers("1 2 10"), chosen);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void Ca44_AnIndexOutOfTheList_IsRejected(int index)
    {
        var planner = Running();

        Assert.Throws<ArgumentOutOfRangeException>(() => planner.Request(new(TimeAction.ChooseSpeed, index)));
    }

    private static StepPlanner Running(TimeSettings? settings = null)
    {
        var planner = new StepPlanner(settings ?? Proposed(), StepSeconds);
        planner.FinishSettling();
        planner.Request(new(TimeAction.Resume));
        return planner;
    }

    private static void AssertSeconds(double expected, double tolerance, TheGrass.ModApi.Numerics.Ratio actual) =>
        Assert.InRange((double)actual.Numerator / actual.Denominator, expected - tolerance, expected + tolerance);
}
