using System.Linq;
using TheGrass.Presentation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.Time.ClockRig;
using static TheGrass.Presentation.Tests.Time.TimeFixtures;

namespace TheGrass.Presentation.Tests.Time;

/// <summary>Story bucle-y-hash 018: CA-16, CA-18, CA-18b, CA-18b2, CA-18c, CA-18c2 and CA-19b.</summary>
public class AutoPauseTests
{
    private const long StepsPerDay = 86_400 / StepSeconds;

    private static TimeSettings ShortDay => Proposed() with { DayRealSeconds = Number("240") };

    [Theory]
    [InlineData(22)] // second step of a batch of five
    [InlineData(26)] // last one
    public void Ca16_TheGamePausesAtTheEndOfTheStepOfTheAlert(long step)
    {
        var rig = new ClockRig(ShortDay);
        rig.Runner.Alerts[step] = ["x"];
        rig.Resume(FiftyTimes);

        rig.Frames(30);

        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);
        Assert.Equal(step, rig.Runner.Run[^1]);
        Assert.Equal(step, rig.Published[^1]);
        Assert.Equal(["x"], rig.AutoPause.Causes);

        rig.Frame(new TimeInput(TimeAction.Resume, FromPointer: true));

        Assert.Equal(new TimeControlState(TimeRunState.Running, FiftyTimes), rig.Planner.Effective);
    }

    [Fact]
    public void Ca18_AnAlertThatStaysActive_DoesNotPauseAgain()
    {
        var rig = new ClockRig(ShortDay);
        rig.Runner.Alerts[10] = ["x"];
        rig.Resume(FiftyTimes);
        rig.Frames(10);

        rig.Frame(new TimeInput(TimeAction.Resume, FromPointer: true));
        while (rig.Runner.Run.Count < 1_010)
        {
            rig.Frame();
        }

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
    }

    [Theory]
    [InlineData(StepsPerDay, false)]
    [InlineData((2 * StepsPerDay) - 1, false)]
    [InlineData(2 * StepsPerDay, true)]
    [InlineData(3 * StepsPerDay, true)]
    public void Ca18b_AReappearingAlert_PausesOnlyAfterTheCooldown(long later, bool pauses)
    {
        var (autoPause, alerts) = Paused(at: 5, "x");
        alerts.Alerts[5 + later] = ["x"];

        Assert.Equal(pauses, autoPause.WouldPause(5 + later));

        autoPause.Publish(5 + later, pauses);

        Assert.Equal(pauses ? [] : ["x"], autoPause.Suppressed);
    }

    [Fact]
    public void Ca18b_TheCooldownCountsFromTheLastPause_NotFromTheLastAppearance()
    {
        var (autoPause, alerts) = Paused(at: 5, "x");
        alerts.Alerts[5 + StepsPerDay] = ["x"];
        alerts.Alerts[5 + (2 * StepsPerDay)] = ["x"];

        autoPause.Publish(5 + StepsPerDay, autoPause.WouldPause(5 + StepsPerDay));

        Assert.True(autoPause.WouldPause(5 + (2 * StepsPerDay)));
    }

    [Fact]
    public void Ca18b_WithNoCooldown_TheNextStepPausesAgain()
    {
        var (autoPause, alerts) = Paused(at: 5, "x", Proposed() with { AutoPauseCooldownDays = 0 });
        alerts.Alerts[6] = ["x"];

        Assert.True(autoPause.WouldPause(6));
    }

    [Fact]
    public void Ca18b2_ACoolingAlertWithANewOne_IsNamedWithoutTheMark()
    {
        var (autoPause, alerts) = Paused(at: 5, "a");
        alerts.Alerts[6] = ["a", "b"];

        Assert.True(autoPause.WouldPause(6));
        autoPause.Publish(6, paused: true);

        Assert.Equal(["a", "b"], autoPause.Causes);
        Assert.Empty(autoPause.Suppressed);

        // Only 'b' caused that pause: the cooldown of 'a' still counts from step 5.
        alerts.Alerts[5 + (2 * StepsPerDay)] = ["a"];
        Assert.True(autoPause.WouldPause(5 + (2 * StepsPerDay)));
    }

    [Fact]
    public void Ca18c_AnotherKeyAlwaysPauses()
    {
        var (autoPause, alerts) = Paused(at: 5, "x");
        alerts.Alerts[6] = ["y"];

        Assert.True(autoPause.WouldPause(6));
    }

    // CA-18c2: the double of the alerts reports an escalation as an appearance of its identity key.
    [Fact]
    public void Ca18c2_AnEscalationPauses_AndItsKeyCoolsDownWhateverItsInstance()
    {
        var rig = new ClockRig(ShortDay);
        rig.Runner.Alerts[10] = ["x"];
        rig.Runner.Alerts[10 + StepsPerDay] = ["x"];
        rig.Runner.Alerts[20 + StepsPerDay] = ["other"];
        rig.Resume(FiftyTimes);
        rig.Frames(10);
        Assert.Equal(TimeRunState.AutoPaused, rig.Planner.Effective.Run);

        rig.Frame(new TimeInput(TimeAction.Resume, FromPointer: true));
        while (rig.Planner.Effective.Run == TimeRunState.Running)
        {
            rig.Frame();
        }

        Assert.Equal(20 + StepsPerDay, rig.Published[^1]);
        Assert.Equal(["other"], rig.AutoPause.Causes);
    }

    [Fact]
    public void WithTheOptionOff_TheAlertDoesNotPauseNorStopsTheSteps()
    {
        var rig = new ClockRig(ShortDay);
        rig.AutoPause.Enabled = false;
        rig.Runner.Alerts[10] = ["x"];
        rig.Resume(FiftyTimes);

        rig.Frames(10);

        Assert.Equal(TimeRunState.Running, rig.Planner.Effective.Run);
        Assert.True(rig.Published.Count > 40);
    }

    [Fact]
    public void TheOption_StartsAsTheDataSays() =>
        Assert.True(new ClockRig().AutoPause.Enabled);

    [Fact]
    public void Ca19b_APauseInTheSameStep_WinsAndOpensNoCooldown()
    {
        var rig = new ClockRig();
        rig.Runner.Alerts[1] = ["x"];
        rig.Resume(FiveTimes);

        rig.Frame(new TimeInput(TimeAction.Pause));
        rig.Frames(30);

        Assert.Equal(TimeRunState.Paused, rig.Planner.Effective.Run);
        Assert.Equal(1, rig.Published.Single());
        rig.Runner.Alerts[2] = ["x"];
        Assert.True(rig.AutoPause.WouldPause(2));
        Assert.Empty(rig.AutoPause.Suppressed);
    }

    private static (AutoPause AutoPause, FakeRunner Alerts) Paused(long at, string key, TimeSettings? settings = null)
    {
        var alerts = new FakeRunner();
        alerts.Alerts[at] = [key];
        var autoPause = new AutoPause(alerts, settings ?? Proposed(), StepSeconds);
        autoPause.Publish(at, autoPause.WouldPause(at));
        return (autoPause, alerts);
    }
}
