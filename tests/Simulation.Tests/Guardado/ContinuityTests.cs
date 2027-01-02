using System;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Saving;
using Xunit;
using static TheGrass.Simulation.Tests.Guardado.FakeWorld;
using static TheGrass.Simulation.Tests.Guardado.SavableStateRoundTrip;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 004: saving at a step boundary and continuing from what was saved, in memory.
public class ContinuityTests
{
    private const int Steps = 2 * ClosingStep;

    // CA-09: an order given in pause is applied on the first step after loading.
    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void OrderGivenInPause_IsAppliedOnTheFirstStepAfterLoading(SaveMode mode)
    {
        var continuous = new FakeWorld();
        continuous.RunTo(ClosingStep);
        continuous.Order(100);
        var loaded = Loaded(continuous.Save(mode));
        Assert.Equal(0, loaded.Stock.Ordered);

        continuous.RunTo(ClosingStep + 1);
        loaded.RunTo(ClosingStep + 1);

        Assert.Equal(100, loaded.Stock.Ordered);
        Assert.Equal(continuous.Runner.HashState(), loaded.Runner.HashState());
    }

    // CA-10: saving changes nothing.
    [Fact]
    public void SavingSeveralTimes_GivesTheHashOfNotSaving()
    {
        var saved = new FakeWorld();
        var untouched = new FakeWorld();

        for (var step = 1; step <= Steps; step++)
        {
            saved.RunTo(step);
            saved.Save(step % 2 == 0 ? SaveMode.Frozen : SaveMode.Background);
        }

        untouched.RunTo(Steps);

        Assert.Equal(untouched.Runner.HashState(), saved.Runner.HashState());
    }

    // CA-GUA004-1: with a pending queue, two orders in pause and, on the closing step, a deferred day waiting.
    [Theory]
    [InlineData(ClosingStep - 1)]
    [InlineData(ClosingStep)]
    [InlineData(ClosingStep + Delay - 1)]
    [InlineData(ClosingStep + Delay)]
    public void SaveAndLoadHalfWay_GivesTheHashOfTheContinuousRun(int savedAt)
    {
        var continuous = new FakeWorld();
        var first = new FakeWorld();
        continuous.RunTo(savedAt);
        first.RunTo(savedAt);
        foreach (var world in new[] { continuous, first })
        {
            world.Order(100);
            world.Order(7);
        }

        var loaded = Loaded(first.Save());
        Assert.Equal(savedAt, loaded.World.StepCount);
        Assert.Equal(first.Runner.HashState(), loaded.Runner.HashState());
        continuous.RunTo(Steps);
        loaded.RunTo(Steps);

        Assert.Equal(107, loaded.Stock.Ordered);
        Assert.Equal(continuous.Runner.HashState(), loaded.Runner.HashState());
    }

    // CA-GUA004-2: a request in the middle of step k is served once the step has ended.
    [Fact]
    public void RequestInTheMiddleOfAStep_IsServedAtTheEndOfTheStep()
    {
        var world = new FakeWorld();
        var boundary = new FakeWorld();
        SaveTicket? ticket = null;
        var servedInsideTheStep = false;
        world.DuringStep = () =>
        {
            if (ticket is null && world.World.StepCount == ClosingStep - 1)
            {
                ticket = world.Coordinator.RequestSave(SaveMode.Frozen);
                servedInsideTheStep = ticket.Sections is not null;
            }
        };

        world.RunTo(Steps);
        boundary.RunTo(ClosingStep);

        Assert.False(servedInsideTheStep);
        var sections = ticket!.Sections!;
        Assert.Equal(ClosingStep, sections.Step);
        AssertSame(boundary.Save(), sections);
    }

    // CA-GUA004-3, and ADR-0012: both ways of saving give the same bytes.
    [Fact]
    public void TwoSavesOfTheSameState_GiveTheSameBytes()
    {
        var world = new FakeWorld();
        world.RunTo(ClosingStep);
        world.Order(100);

        var first = world.Save(SaveMode.Frozen);

        AssertSame(first, world.Save(SaveMode.Frozen));
        AssertSame(first, world.Save(SaveMode.Background));
    }

    // guardado-y-carga 020: the hash travels with the sections it belongs to.
    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void Save_CarriesTheHashOfItsBoundary(SaveMode mode)
    {
        var world = new FakeWorld();
        world.RunTo(ClosingStep);
        world.Order(100);
        var expected = world.World.ComputeHash();

        var save = world.Save(mode);

        Assert.Equal(expected.Total, save.Hash.Total);
        Assert.Equal(expected.Systems, save.Hash.Systems);
    }

    [Fact]
    public void Save_HasOneSectionPerSystemInOrdinalOrder()
    {
        var save = new FakeWorld().Save();

        Assert.Equal(
            ["commands", "loop.clock", "loop.deferred_day", "stock"],
            save.Sections.Select(section => section.SystemId));
        Assert.All(
            save.Sections,
            section => Assert.Equal(section.SystemId == "loop.clock" ? 2 : 1, section.StateVersion));
    }

    [Fact]
    public void Clock_RoundTripsAsAnySavableState()
    {
        var original = new FakeWorld();
        original.RunTo(3);

        Check(Clock(original), Clock(new FakeWorld()), _ => original.RunTo(4));
    }

    [Fact]
    public void DeferredDay_Waiting_RoundTripsAsAnySavableState()
    {
        var original = new FakeWorld();
        original.RunTo(ClosingStep);

        Check(original.Deferred, new FakeWorld().Deferred, _ => original.RunTo(ClosingStep + Delay));
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(-1)]
    public void Clock_NegativeStepCount_IsRejected(long steps)
    {
        var bytes = Written(writer =>
        {
            writer.Write(steps);
            writer.Write(1);
        });

        Assert.Throws<InvalidDataException>(() => Load(Clock(new FakeWorld()), bytes, savedStateVersion: 1));
    }

    [Fact]
    public void DeferredDay_UnknownSeason_IsRejected()
    {
        var original = new FakeWorld();
        original.RunTo(ClosingStep);
        var bytes = Exported(original.Deferred);

        // After the flag, the due step and the year goes the season.
        bytes[sizeof(byte) + sizeof(long) + sizeof(long)] = 4;

        Assert.Throws<InvalidDataException>(() => Load(new FakeWorld().Deferred, bytes, savedStateVersion: 1));
    }

    [Fact]
    public void Restore_WithoutTheSectionOfASystem_IsRejected()
    {
        var save = new FakeWorld().Save();
        var incomplete = new StateSectionSet(
            save.Step, save.Sections.Take(save.Sections.Count - 1).ToList(), save.Hash);

        var error = Assert.Throws<InvalidDataException>(
            () => SaveCoordinator.Restore(incomplete, new FakeWorld().World, new NoContext()));

        Assert.Contains("stock", error.Message, StringComparison.Ordinal);
    }

    private static ISavableState Clock(FakeWorld world) =>
        world.World.SavableStates().Single(state => state.SystemId == "loop.clock");

    private static void AssertSame(StateSectionSet expected, StateSectionSet actual)
    {
        Assert.Equal(expected.Step, actual.Step);
        Assert.Equal(expected.Sections.Select(Flat), actual.Sections.Select(Flat));

        static string Flat(StateSection section) =>
            $"{section.SystemId}/{section.StateVersion}/{Convert.ToHexString(section.State.Span)}";
    }
}
