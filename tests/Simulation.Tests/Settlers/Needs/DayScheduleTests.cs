using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>The schedule, its slots and the workday (story necesidades-005: CA-27, CA-51, CA-52, CA-85 to CA-88, CA-99).</summary>
public sealed class DayScheduleTests
{
    private const int DaySeconds = 86_400;
    private const int SecondsPerHour = 3_600;

    private static readonly ScheduleDefinition Definition;
    private static readonly NeedsDefinition Needs;
    private static readonly int StepSeconds;

    static DayScheduleTests()
    {
        var content = DataFolderTests.LoadBaseGame();
        Definition = Typed<ScheduleDefinition>(content, NeedsDefinitionValidator.ScheduleName);
        Needs = Typed<NeedsDefinition>(content, NeedsDefinitionValidator.NeedsName);
        StepSeconds = Typed<WorldTimeParameters>(content, WorldTimeBinding.Name).WorldStepSeconds;
    }

    [Theory]
    [InlineData(5, 59, SlotActivity.Sleep)]
    [InlineData(6, 0, SlotActivity.Service)]
    [InlineData(7, 29, SlotActivity.Service)]
    [InlineData(7, 30, SlotActivity.Work)]
    [InlineData(11, 59, SlotActivity.Work)]
    [InlineData(12, 0, SlotActivity.Service)]
    [InlineData(13, 29, SlotActivity.Service)]
    [InlineData(13, 30, SlotActivity.Work)]
    [InlineData(16, 59, SlotActivity.Work)]
    [InlineData(17, 0, SlotActivity.Free)]
    [InlineData(18, 59, SlotActivity.Free)]
    [InlineData(19, 0, SlotActivity.Service)]
    [InlineData(19, 59, SlotActivity.Service)]
    [InlineData(20, 0, SlotActivity.Free)]
    [InlineData(21, 59, SlotActivity.Free)]
    [InlineData(22, 0, SlotActivity.Sleep)]
    public void ColonySchedule_ActivityAt_IsTheOneOfTheTable(int hour, int minute, SlotActivity expected)
    {
        var schedule = Derivation().ColonySchedule;

        Assert.Equal(expected, schedule.ActivityAt(At(hour, minute)));
    }

    [Fact]
    public void ColonySchedule_CoversTheDayWithNoGapNorOverlap()
    {
        var schedule = Derivation().ColonySchedule;

        AssertCoversTheDay(schedule);
    }

    [Fact]
    public void ColonySchedule_HasEightHoursOfWorkAndFourOfFreeTime()
    {
        var schedule = Derivation().ColonySchedule;

        Assert.Equal(8 * SecondsPerHour, schedule.SecondsOf(SlotActivity.Work));
        Assert.Equal(4 * SecondsPerHour, schedule.SecondsOf(SlotActivity.Free));
    }

    [Fact]
    public void Derive_TheBuildingDefault_GivesTheTableOfRule5b()
    {
        var derivation = Derivation();

        var schedule = derivation.Derive(derivation.BuildingDefault);

        Assert.Equal(new Workday(At(9), At(18, 30)), derivation.BuildingDefault);
        AssertSlot(schedule, "night", At(23, 30), At(7, 30));
        AssertSlot(schedule, "morning", At(7, 30), At(9));
        AssertSlot(schedule, "work_morning", At(9), At(13, 30));
        AssertSlot(schedule, "midday", At(13, 30), At(15));
        AssertSlot(schedule, "work_afternoon", At(15), At(18, 30));
        AssertSlot(schedule, "afternoon", At(18, 30), At(20, 30));
        AssertSlot(schedule, "dinner", At(20, 30), At(21, 30));
        AssertSlot(schedule, "evening", At(21, 30), At(23, 30));
        AssertCoversTheDay(schedule);
        Assert.Equal(8 * SecondsPerHour, schedule.SecondsOf(SlotActivity.Work));
    }

    [Fact]
    public void Derive_TenHoursFromSix_RoundsTheMorningDownToAStepAndKeepsTheSleep()
    {
        var schedule = Derivation().Derive(new Workday(At(6), At(17, 30)));

        AssertSlot(schedule, "morning", At(4, 30), At(6));
        AssertSlot(schedule, "work_morning", At(6), At(11, 37));
        AssertSlot(schedule, "midday", At(11, 37), At(13, 7));
        AssertSlot(schedule, "work_afternoon", At(13, 7), At(17, 30));
        AssertSlot(schedule, "night", At(20, 30), At(4, 30));
        Assert.Equal(10 * SecondsPerHour, schedule.SecondsOf(SlotActivity.Work));
        AssertCoversTheDay(schedule);
    }

    [Fact]
    public void Derive_IsAPureFunction()
    {
        var derivation = Derivation();
        var workday = new Workday(At(6), At(17, 30));

        Assert.Equal(derivation.Derive(workday).Slots, derivation.Derive(workday).Slots);
    }

    [Fact]
    public void Derive_ANightWorkday_PutsTheSleepAfterIt()
    {
        var schedule = Derivation().Derive(new Workday(At(22), At(6)));

        Assert.Equal(SlotActivity.Work, schedule.ActivityAt(At(23)));
        AssertSlot(schedule, "night", At(12, 30), At(20, 30));
        AssertCoversTheDay(schedule);
    }

    [Fact]
    public void Derive_AWorkdayThatDoesNotFit_CutsTheEveningAndThenTheAfternoonWork()
    {
        var derivation = Derivation(Needs with { WorkdayMaxHours = Ratio.ParseDecimal("14") });

        var schedule = derivation.Derive(new Workday(At(6), At(20, 30)));

        AssertSlot(schedule, "night", At(20, 30), At(4, 30));
        AssertSlot(schedule, "morning", At(4, 30), At(6));
        AssertSlot(schedule, "midday", At(13, 18), At(14, 48));
        AssertSlot(schedule, "dinner", At(19, 30), At(20, 30));
        Assert.Equal(0, SecondsOfSlot(schedule, "evening"));
        Assert.Equal(0, SecondsOfSlot(schedule, "afternoon"));
        Assert.Equal(12 * SecondsPerHour, schedule.SecondsOf(SlotActivity.Work));
        AssertCoversTheDay(schedule);
    }

    [Theory]
    [InlineData(6, 0, 17, 30, WorkdayFlaw.None)]
    [InlineData(6, 0, 17, 31, WorkdayFlaw.ExceedsMaximum)]
    [InlineData(6, 0, 17, 29, WorkdayFlaw.None)]
    [InlineData(22, 0, 6, 0, WorkdayFlaw.None)]
    [InlineData(6, 0, 7, 0, WorkdayFlaw.NoWorkTime)]
    [InlineData(6, 0, 6, 0, WorkdayFlaw.NoWorkTime)]
    public void Check_TheWorkdayAgainstTheMaximumAndTheMeal(
        int startHour, int startMinute, int endHour, int endMinute, WorkdayFlaw expected)
    {
        var workday = new Workday(At(startHour, startMinute), At(endHour, endMinute));

        Assert.Equal(expected, Derivation().Check(workday));
    }

    [Fact]
    public void Check_ATimeNotOnTheWorldStep_IsRefused()
    {
        var derivation = Derivation();

        Assert.Equal(WorkdayFlaw.NotOnWorldStep, derivation.Check(new Workday(At(6) + 1, At(15))));
        Assert.Equal(WorkdayFlaw.NotOnWorldStep, derivation.Check(new Workday(At(6), At(15) + 1)));
        Assert.Equal(WorkdayFlaw.NotOnWorldStep, derivation.Check(new Workday(At(6), DaySeconds)));
    }

    [Fact]
    public void Derive_ARefusedWorkday_Throws() =>
        Assert.Throws<ArgumentException>(() => Derivation().Derive(new Workday(At(6), At(6))));

    [Fact]
    public void WorkSeconds_DoesNotCountTheMeal()
    {
        var derivation = Derivation();

        Assert.Equal(6 * SecondsPerHour, derivation.WorkSeconds(new Workday(At(8), At(15, 30))));
        Assert.Equal(
            6 * SecondsPerHour, derivation.Derive(new Workday(At(8), At(15, 30))).SecondsOf(SlotActivity.Work));
    }

    [Fact]
    public void Derive_NoWorkdayExceedsTheMaximumOfWork()
    {
        var derivation = Derivation();

        var longest = derivation.Derive(new Workday(At(6), At(17, 30)));

        Assert.Equal(10 * SecondsPerHour, longest.SecondsOf(SlotActivity.Work));
        Assert.Equal(WorkdayFlaw.ExceedsMaximum, derivation.Check(new Workday(At(6), At(17, 30) + StepSeconds)));
    }

    [Fact]
    public void Book_ANewWorkday_RulesFromTheNextDay()
    {
        var derivation = Derivation();
        var book = new DayScheduleBook(derivation);
        var before = book.ScheduleFor(7);

        book.Request(7, new Workday(At(6), At(17, 30)));

        Assert.Equal(before.Slots, book.ScheduleFor(7).Slots);
        book.StartNewDay();
        Assert.Equal(derivation.Derive(new Workday(At(6), At(17, 30))).Slots, book.ScheduleFor(7).Slots);
    }

    [Fact]
    public void Book_WithoutPostOrConfiguration_FollowsTheDefaults()
    {
        var derivation = Derivation();
        var book = new DayScheduleBook(derivation);
        book.Request(7, new Workday(At(6), At(17, 30)));
        book.StartNewDay();

        Assert.Equal(derivation.ColonySchedule.Slots, book.ScheduleFor(null).Slots);
        Assert.Equal(derivation.Derive(derivation.BuildingDefault).Slots, book.ScheduleFor(8).Slots);
    }

    [Fact]
    public void Book_AGeneric_FollowsTheWorkerBuildingOfLowestId()
    {
        Assert.Equal(3, DayScheduleBook.FollowedBuilding([7, 3, 5]));
        Assert.Null(DayScheduleBook.FollowedBuilding([]));
    }

    [Fact]
    public void Command_IsPlayerAndModOnlyAndChecksItsShape()
    {
        var types = new CommandTypeRegistry();
        types.Register<SetWorkdayCommand, DayScheduleBook>(SetWorkdayCommand.Declaration, SetWorkdayCommand.CheckShape);
        var command = new SetWorkdayCommand(7, At(6), At(17, 30));

        types.CheckShape(CommandOrigin.Player, command);
        types.CheckShape(CommandOrigin.Mod, command);
        Assert.Throws<ArgumentException>(() => types.CheckShape(CommandOrigin.System, command));
        Assert.Throws<ArgumentException>(() => types.CheckShape(CommandOrigin.Player, command with { BuildingId = 0 }));
        Assert.Throws<ArgumentException>(() => types.CheckShape(CommandOrigin.Player, command with { StartSecond = -1 }));
    }

    [Theory]
    [InlineData(6, 0, 17, 30, true, 0)]
    [InlineData(6, 0, 17, 31, false, 3)]
    [InlineData(6, 0, 18, 0, false, 3)]
    [InlineData(6, 0, 6, 0, false, 2)]
    public void Handler_Validate_AcceptsWithinTheCapForAnyOrigin(
        int startHour, int startMinute, int endHour, int endMinute, bool valid, int reason)
    {
        var derivation = Derivation();
        var handler = new SetWorkdayHandler(new DayScheduleBook(derivation), derivation);
        var command = new SetWorkdayCommand(7, At(startHour, startMinute), At(endHour, endMinute));

        var result = handler.Validate(command, default);

        Assert.Equal(valid, result.IsValid);
        Assert.Equal(reason, result.Reason.Id);
    }

    [Fact]
    public void Handler_Validate_ATimeNotOnTheWorldStep_IsRejectedWithItsReason()
    {
        var derivation = Derivation();
        var handler = new SetWorkdayHandler(new DayScheduleBook(derivation), derivation);

        var result = handler.Validate(new SetWorkdayCommand(7, At(6) + 1, At(15)), default);

        Assert.False(result.IsValid);
        Assert.Equal(WorkdayRejections.NotOnWorldStep, result.Reason);
    }

    [Fact]
    public void Handler_Apply_LeavesTheWorkdayForTheNextDay()
    {
        var derivation = Derivation();
        var book = new DayScheduleBook(derivation);
        var handler = new SetWorkdayHandler(book, derivation);

        handler.Apply(new SetWorkdayCommand(7, At(6), At(17, 30)), default);

        Assert.Equal(derivation.Derive(derivation.BuildingDefault).Slots, book.ScheduleFor(7).Slots);
        book.StartNewDay();
        Assert.Equal(10 * SecondsPerHour, book.ScheduleFor(7).SecondsOf(SlotActivity.Work));
    }

    // TD-292: it is asked for every settler in every step.
    [Fact]
    public void SlotAt_InEverySlotOfTheDay_DoesNotAllocate()
    {
        var schedule = Derivation().ColonySchedule;
        schedule.SlotAt(At(0));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var second = 0; second < DaySeconds; second += StepSeconds)
        {
            schedule.SlotAt(second);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static T Typed<T>(ContentSet content, string name) =>
        Assert.IsAssignableFrom<IContentTable<T>>(content.Tables[name]).Get(0);

    private static WorkdayDerivation Derivation(NeedsDefinition? needs = null) =>
        new(Definition, needs ?? Needs, StepSeconds);

    private static int At(int hour, int minute = 0) => (hour * SecondsPerHour) + (minute * 60);

    private static int SecondsOfSlot(DaySchedule schedule, string id)
    {
        var slot = schedule.Slots.Single(candidate => candidate.TextId == id);
        return (slot.EndSecond - slot.StartSecond + DaySeconds) % DaySeconds;
    }

    private static void AssertSlot(DaySchedule schedule, string id, int start, int end)
    {
        var slot = schedule.Slots.Single(candidate => candidate.TextId == id);
        Assert.Equal((start, end), (slot.StartSecond, slot.EndSecond));
    }

    private static void AssertCoversTheDay(DaySchedule schedule)
    {
        var total = schedule.Slots.Sum(slot => SecondsOfSlot(schedule, slot.TextId));
        Assert.Equal(DaySeconds, total);
        for (var second = 0; second < DaySeconds; second += StepSeconds)
        {
            var owners = new List<string>();
            foreach (var slot in schedule.Slots)
            {
                var offset = (second - slot.StartSecond + DaySeconds) % DaySeconds;
                if (offset < SecondsOfSlot(schedule, slot.TextId))
                {
                    owners.Add(slot.TextId);
                }
            }

            Assert.Single(owners);
            Assert.Equal(owners[0], schedule.SlotAt(second).TextId);
        }
    }
}
