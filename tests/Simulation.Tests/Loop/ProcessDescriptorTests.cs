using System;
using System.Collections.Generic;
using TheGrass.Simulation.Loop;
using Xunit;

namespace TheGrass.Simulation.Tests.Loop;

public class ProcessDescriptorTests
{
    // TD-084: what was validated is what stays.
    [Fact]
    public void Descriptor_ListsChangedAfterwards_KeepsTheDeclaredContent()
    {
        var after = new List<string> { "test.before" };
        var before = new List<string> { "test.then" };
        var process = PerStep(after, before);

        after[0] = "test.other";
        after.Add("test.more");
        before.Clear();

        Assert.Equal(["test.before"], process.After);
        Assert.Equal(["test.then"], process.Before);
    }

    [Fact]
    public void Descriptor_ExposedLists_CannotBeWritten()
    {
        var process = PerStep(new List<string> { "test.before" }, new List<string> { "test.then" });

        Assert.True(((ICollection<string>)process.After).IsReadOnly);
        Assert.True(((ICollection<string>)process.Before).IsReadOnly);
    }

    [Fact]
    public void Equals_SameContentInDifferentLists_IsEqualWithTheSameHashCode()
    {
        var one = PerStep(new List<string> { "test.before" }, ["test.then"]);
        var other = PerStep(["test.before"], new List<string> { "test.then" });

        Assert.Equal(one, other);
        Assert.Equal(one.GetHashCode(), other.GetHashCode());
    }

    [Theory]
    [InlineData("test.other", "test.then")]
    [InlineData("test.before", "test.other")]
    public void Equals_DifferentListContent_IsNotEqual(string after, string before)
    {
        var one = PerStep(["test.before"], ["test.then"]);

        Assert.NotEqual(one, PerStep([after], [before]));
    }

    [Fact]
    public void Equals_SameEdgesDeclaredInAnotherOrder_IsNotEqual()
    {
        var one = PerStep(["test.a", "test.b"], []);

        Assert.NotEqual(one, PerStep(["test.b", "test.a"], []));
    }

    // Every other declared field still tells two descriptors apart.
    [Fact]
    public void Equals_AnyOtherFieldDifferent_IsNotEqual()
    {
        var one = Declare(StepPhase.Daily, Cadence.DayClose, Anchor.None);

        Assert.NotEqual(one, Declare(StepPhase.Daily, Cadence.DeferredDayClose, Anchor.None));
        Assert.NotEqual(one, Declare(StepPhase.Daily, Cadence.DayClose, Anchor.Last));
        Assert.NotEqual(one, Declare(StepPhase.ClockAndClimate, Cadence.DayClose, Anchor.None));
        Assert.NotEqual(one, new ProcessDescriptor("test.other", StepPhase.Daily, Cadence.DayClose, [], []));
    }

    // TD-085: the first value past the end of each enum and the last one of the underlying type.
    [Theory]
    [InlineData((Cadence)3)]
    [InlineData((Cadence)255)]
    public void Descriptor_ValueThatIsNotACadence_ThrowsNamingTheProcess(Cadence cadence)
    {
        var error = Assert.Throws<ArgumentException>(() => Declare(StepPhase.Daily, cadence, Anchor.None));

        Assert.Equal("cadence", error.ParamName);
        Assert.Contains("test.step", error.Message);
    }

    [Theory]
    [InlineData((Anchor)3)]
    [InlineData((Anchor)255)]
    public void Descriptor_ValueThatIsNotAnAnchor_ThrowsNamingTheProcess(Anchor anchor)
    {
        var error = Assert.Throws<ArgumentException>(() => Declare(StepPhase.PerStep, Cadence.EveryStep, anchor));

        Assert.Equal("anchor", error.ParamName);
        Assert.Contains("test.step", error.Message);
    }

    // TD-086: the whole table of phases and cadences (ADR-0002 D2, D4 and D5).
    [Theory]
    [InlineData(StepPhase.Commands, Cadence.EveryStep)]
    [InlineData(StepPhase.PerStep, Cadence.EveryStep)]
    [InlineData(StepPhase.Daily, Cadence.DayClose)]
    [InlineData(StepPhase.Daily, Cadence.DeferredDayClose)]
    [InlineData(StepPhase.Subscribers, Cadence.EveryStep)]
    [InlineData(StepPhase.ClockAndClimate, Cadence.EveryStep)]
    [InlineData(StepPhase.ClockAndClimate, Cadence.DayClose)]
    [InlineData(StepPhase.Alerts, Cadence.EveryStep)]
    public void Descriptor_CadenceThatThePhaseRuns_IsAccepted(StepPhase phase, Cadence cadence)
    {
        Assert.Equal(cadence, Declare(phase, cadence, Anchor.None).Cadence);
    }

    [Theory]
    [InlineData(StepPhase.Commands, Cadence.DayClose)]
    [InlineData(StepPhase.Commands, Cadence.DeferredDayClose)]
    [InlineData(StepPhase.PerStep, Cadence.DayClose)]
    [InlineData(StepPhase.PerStep, Cadence.DeferredDayClose)]
    [InlineData(StepPhase.Daily, Cadence.EveryStep)]
    [InlineData(StepPhase.Subscribers, Cadence.DayClose)]
    [InlineData(StepPhase.Subscribers, Cadence.DeferredDayClose)]
    [InlineData(StepPhase.ClockAndClimate, Cadence.DeferredDayClose)]
    [InlineData(StepPhase.Alerts, Cadence.DayClose)]
    [InlineData(StepPhase.Alerts, Cadence.DeferredDayClose)]
    public void Descriptor_CadenceThatThePhaseDoesNotRun_ThrowsNamingTheProcess(StepPhase phase, Cadence cadence)
    {
        var error = Assert.Throws<ArgumentException>(() => Declare(phase, cadence, Anchor.None));

        Assert.Equal("cadence", error.ParamName);
        Assert.Contains("test.step", error.Message);
        Assert.Contains(phase.ToString(), error.Message);
        Assert.Contains(cadence.ToString(), error.Message);
    }

    private static ProcessDescriptor Declare(StepPhase phase, Cadence cadence, Anchor anchor) =>
        new("test.step", phase, cadence, [], [], anchor);

    private static ProcessDescriptor PerStep(IReadOnlyList<string> after, IReadOnlyList<string> before) =>
        new("test.step", StepPhase.PerStep, Cadence.EveryStep, after, before);
}
