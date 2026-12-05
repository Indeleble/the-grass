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
        var after = new List<string> { "prueba.antes" };
        var before = new List<string> { "prueba.luego" };
        var process = PerStep(after, before);

        after[0] = "prueba.otro";
        after.Add("prueba.mas");
        before.Clear();

        Assert.Equal(["prueba.antes"], process.After);
        Assert.Equal(["prueba.luego"], process.Before);
    }

    [Fact]
    public void Descriptor_ExposedLists_CannotBeWritten()
    {
        var process = PerStep(new List<string> { "prueba.antes" }, new List<string> { "prueba.luego" });

        Assert.True(((ICollection<string>)process.After).IsReadOnly);
        Assert.True(((ICollection<string>)process.Before).IsReadOnly);
    }

    [Fact]
    public void Equals_SameContentInDifferentLists_IsEqualWithTheSameHashCode()
    {
        var one = PerStep(new List<string> { "prueba.antes" }, ["prueba.luego"]);
        var other = PerStep(["prueba.antes"], new List<string> { "prueba.luego" });

        Assert.Equal(one, other);
        Assert.Equal(one.GetHashCode(), other.GetHashCode());
    }

    [Theory]
    [InlineData("prueba.otro", "prueba.luego")]
    [InlineData("prueba.antes", "prueba.otro")]
    public void Equals_DifferentListContent_IsNotEqual(string after, string before)
    {
        var one = PerStep(["prueba.antes"], ["prueba.luego"]);

        Assert.NotEqual(one, PerStep([after], [before]));
    }

    [Fact]
    public void Equals_SameEdgesDeclaredInAnotherOrder_IsNotEqual()
    {
        var one = PerStep(["prueba.a", "prueba.b"], []);

        Assert.NotEqual(one, PerStep(["prueba.b", "prueba.a"], []));
    }

    // Every other declared field still tells two descriptors apart.
    [Fact]
    public void Equals_AnyOtherFieldDifferent_IsNotEqual()
    {
        var one = Declare(StepPhase.Daily, Cadence.DayClose, Anchor.None);

        Assert.NotEqual(one, Declare(StepPhase.Daily, Cadence.DeferredDayClose, Anchor.None));
        Assert.NotEqual(one, Declare(StepPhase.Daily, Cadence.DayClose, Anchor.Last));
        Assert.NotEqual(one, Declare(StepPhase.ClockAndClimate, Cadence.DayClose, Anchor.None));
        Assert.NotEqual(one, new ProcessDescriptor("prueba.otro", StepPhase.Daily, Cadence.DayClose, [], []));
    }

    // TD-085: the first value past the end of each enum and the last one of the underlying type.
    [Theory]
    [InlineData((Cadence)3)]
    [InlineData((Cadence)255)]
    public void Descriptor_ValueThatIsNotACadence_ThrowsNamingTheProcess(Cadence cadence)
    {
        var error = Assert.Throws<ArgumentException>(() => Declare(StepPhase.Daily, cadence, Anchor.None));

        Assert.Equal("cadence", error.ParamName);
        Assert.Contains("prueba.paso", error.Message);
    }

    [Theory]
    [InlineData((Anchor)3)]
    [InlineData((Anchor)255)]
    public void Descriptor_ValueThatIsNotAnAnchor_ThrowsNamingTheProcess(Anchor anchor)
    {
        var error = Assert.Throws<ArgumentException>(() => Declare(StepPhase.PerStep, Cadence.EveryStep, anchor));

        Assert.Equal("anchor", error.ParamName);
        Assert.Contains("prueba.paso", error.Message);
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
        Assert.Contains("prueba.paso", error.Message);
        Assert.Contains(phase.ToString(), error.Message);
        Assert.Contains(cadence.ToString(), error.Message);
    }

    private static ProcessDescriptor Declare(StepPhase phase, Cadence cadence, Anchor anchor) =>
        new("prueba.paso", phase, cadence, [], [], anchor);

    private static ProcessDescriptor PerStep(IReadOnlyList<string> after, IReadOnlyList<string> before) =>
        new("prueba.paso", StepPhase.PerStep, Cadence.EveryStep, after, before);
}
