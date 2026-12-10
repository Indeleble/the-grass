using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Places in dwellings, sleeping rough and exhausted rest (story necesidades-011: CA-18, CA-24, CA-25, CA-57,
/// CA-58 and CA-95). The values are those of data/; buildings are a double.
/// </summary>
public sealed class ShelterAssignmentTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int StepsPerHour = 60;
    private const int StepsPerDay = 24 * StepsPerHour;

    private static readonly SettlerId Settler = new(1);
    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly DaySchedule Colony = DaySchedule.FromDefinition(
        Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName));

    private static readonly Ratio StepHours = new(1, StepsPerHour);

    [Fact]
    public void Run_ThirteenSettlersAndTwelvePlaces_GivesThemByIdAndLeavesTheLastRough()
    {
        var shelter = new ShelterAssignment(Housing((1, 4), (2, 4), (3, 4)));

        shelter.Run(Settlers(13));

        Assert.Equal([1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 0], DwellingsOf(shelter, 13));
        Assert.True(shelter.HasPlace(new SettlerId(12)));
        Assert.False(shelter.HasPlace(new SettlerId(13)));
        Assert.Equal(1, shelter.CountShelterless(Settlers(13)));
    }

    [Fact]
    public void Run_ANewDwelling_GivesItToTheShelterlessAndNobodyLosesTheirs()
    {
        var housing = Housing((2, 4), (3, 4), (4, 4));
        var shelter = new ShelterAssignment(housing);
        shelter.Run(Settlers(13));
        var before = DwellingsOf(shelter, 12);

        // Its id is the lowest, so a reassignment from scratch would move settlers into it.
        housing.Set((1, 4), (2, 4), (3, 4), (4, 4));
        shelter.Run(Settlers(13));

        Assert.Equal(before, DwellingsOf(shelter, 12));
        Assert.Equal(1, shelter.DwellingOf(new SettlerId(13)));
    }

    [Fact]
    public void Run_ADemolishedDwelling_ItsSettlersTakeTheFreePlacesByIdBeforeTheOneWhoHadNone()
    {
        var housing = Housing((1, 4), (2, 4), (3, 4));
        var shelter = new ShelterAssignment(housing);
        shelter.Run(Settlers(13));

        // The demolition of phase 1 is already in what buildings publish when the daily step runs.
        housing.Set((2, 4), (3, 4), (4, 4));
        shelter.Run(Settlers(13));

        Assert.Equal([4, 4, 4, 4, 2, 2, 2, 2, 3, 3, 3, 3, 0], DwellingsOf(shelter, 13));
    }

    [Fact]
    public void Run_ADemolishedDwellingWithNoSpareOne_LeavesItsSettlersRough()
    {
        var housing = Housing((1, 4), (2, 4));
        var shelter = new ShelterAssignment(housing);
        shelter.Run(Settlers(8));

        housing.Set((2, 4));
        shelter.Run(Settlers(8));

        Assert.Equal([0, 0, 0, 0, 2, 2, 2, 2], DwellingsOf(shelter, 8));
    }

    [Fact]
    public void Run_TheDeadAreNotAmongTheLiving_TheirPlacesAreNotCounted()
    {
        var shelter = new ShelterAssignment(Housing((1, 2)));
        shelter.Run(Settlers(3));

        shelter.Run([new SettlerId(2), new SettlerId(3)]);

        Assert.Equal(1, shelter.DwellingOf(new SettlerId(3)));
    }

    [Fact]
    public void CountShelterless_TwelveSettlersWithSevenPlaces_IsFive()
    {
        var shelter = new ShelterAssignment(Housing((1, 4), (2, 3)));

        shelter.Run(Settlers(12));

        Assert.Equal(5, shelter.CountShelterless(Settlers(12)));
    }

    [Fact]
    public void Run_InAnyOrderOfSettlersAndDwellings_AssignsTheSameAndHashesTheSame()
    {
        var forwards = new ShelterAssignment(Housing((1, 2), (2, 3), (3, 1)));
        var backwards = new ShelterAssignment(Housing((3, 1), (2, 3), (1, 2)));

        forwards.Run(Settlers(8));
        backwards.Run([.. Settlers(8).Reverse()]);

        Assert.Equal([1, 1, 2, 2, 2, 3, 0, 0], DwellingsOf(backwards, 8));
        Assert.Equal(DwellingsOf(forwards, 8), DwellingsOf(backwards, 8));
        Assert.Equal(Hash(forwards), Hash(backwards));
    }

    [Fact]
    public void WriteState_ADifferentAssignment_ChangesTheHash()
    {
        var one = new ShelterAssignment(Housing((1, 1)));
        var other = new ShelterAssignment(Housing((2, 1)));

        one.Run(Settlers(1));
        other.Run(Settlers(1));

        Assert.NotEqual(Hash(one), Hash(other));
    }

    [Fact]
    public void Run_AColonyAlreadyAssigned_DoesNotAllocate()
    {
        var shelter = new ShelterAssignment(Housing([.. Enumerable.Range(1, 100).Select(id => (id, 4))]));
        var settlers = Settlers(500);
        shelter.Run(settlers);
        shelter.Run(settlers);

        var before = GC.GetAllocatedBytesForCurrentThread();
        shelter.Run(settlers);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Descriptor_RunsInTheDailyPhaseAfterTheLifeCycle()
    {
        var descriptor = ShelterAssignment.Descriptor;

        Assert.Equal((StepPhase.Daily, Cadence.DayClose), (descriptor.Phase, descriptor.Cadence));
        Assert.Equal([LifecycleDailyProcess.Descriptor.Id], descriptor.After);
    }

    // CA-18: 4 points of wear awake and 7.5 an hour recovered in the 8 hours of the camp.
    [Fact]
    public void Run_ASettlerSleepingRough_LosesRestDayByDayUntilItIsShortOfIt()
    {
        var shelter = new ShelterAssignment(Housing());
        shelter.Run(Settlers(1));
        var service = Service();
        var wear = new NeedsWear(Needs, null!, null!, StepHours); // Rest does not scale with age.
        var states = new NeedStates(Needs);
        var level = Needs.InitialLevel;
        var levels = new List<Ratio> { level };
        var start = At(6);
        for (var step = 0; step < StepsToDay7(21, 15); step++)
        {
            var asleep = Colony.ActivityAt((start + (step * 60)) % DaySchedule.DaySeconds) == SlotActivity.Sleep;
            level = asleep
                ? service.Slept(level, shelter.HasPlace(Settler))
                : wear.Worn(Rest, level, Settler, asleep);
            levels.Add(level);
        }

        Assert.Equal(Number("76"), levels[6 * StepsPerDay]);
        Assert.Equal(Number("16"), levels[(5 * StepsPerDay) + (16 * StepsPerHour)]);
        Assert.NotEqual(NeedState.Deprived, states.StateOf(Rest, levels[StepsToDay7(21, 14)]));
        Assert.Equal(NeedState.Deprived, states.StateOf(Rest, levels[StepsToDay7(21, 15)]));
    }

    // CA-58: the level is that at the start of each step.
    [Theory]
    [InlineData(true, 72, 365, 24)]
    [InlineData(false, 120, 121, 8)]
    public void Override_RestRunOut_SleepsUntilItIsAboveTheShortageThreshold(
        bool housed, int stepsToThreshold, int afterNextNumerator, int afterNextDenominator)
    {
        var rest = new ExhaustedRest(Needs);
        var service = Service();
        var level = Number("0");
        SettlerActivity? Step()
        {
            var activity = rest.Override(Settler, default, Levels(rest: level));
            if (activity is not null)
            {
                level = service.Slept(level, housed);
            }

            return activity;
        }

        var slept = Enumerable.Range(0, stepsToThreshold).Select(_ => Step()).ToList();
        var atThreshold = level;
        var next = Step();
        var afterNext = level;
        var back = Step();

        Assert.All(slept, activity => Assert.Equal(Sleeping, activity));
        Assert.Equal(Number("15"), atThreshold);
        Assert.Equal(Sleeping, next);
        Assert.Equal(new Ratio(afterNextNumerator, afterNextDenominator), afterNext);
        Assert.Null(back);
        Assert.False(rest.IsResting(Settler));
    }

    // CA-57.
    [Fact]
    public void Override_RestRunOutDuringAService_FinishesItThenSleepsAtHomeAndAttendsNothingElse()
    {
        var rest = new ExhaustedRest(Needs);
        var drinking = new SettlerActivity(ActivityKind.Service, Destination.Source(Water), 4);
        var levels = Levels(water: Number("20"), food: Number("20"), rest: Number("0"));
        var activities = new List<SettlerActivity>();
        var previous = drinking;
        for (var step = 0; step < 6; step++)
        {
            previous = Assert.NotNull(rest.Override(Settler, previous, levels));
            activities.Add(previous);
        }

        Assert.True(rest.IsResting(Settler));
        Assert.Equal(
            [drinking with { ServiceStepsLeft = 3 }, drinking with { ServiceStepsLeft = 2 },
                drinking with { ServiceStepsLeft = 1 }, Sleeping, Sleeping, Sleeping],
            activities);
    }

    [Fact]
    public void Override_RestRunOutOnTheWayToASource_GoesHomeAtOnce()
    {
        var rest = new ExhaustedRest(Needs);
        var walking = new SettlerActivity(ActivityKind.Service, Destination.Source(Food), 0);

        var activity = rest.Override(Settler, walking, Levels(rest: Number("0")));

        Assert.Equal(Sleeping, activity);
    }

    [Theory]
    [InlineData("0.001")]
    [InlineData("15")]
    [InlineData("100")]
    public void Override_RestNotRunOut_LeavesTheDecisionToTheCaller(string level)
    {
        var rest = new ExhaustedRest(Needs);

        var activity = rest.Override(Settler, default, Levels(rest: Number(level)));

        Assert.Null(activity);
        Assert.False(rest.IsResting(Settler));
    }

    [Fact]
    public void SettlerDied_ASettlerResting_ForgetsIt()
    {
        var rest = new ExhaustedRest(Needs);
        var empty = Hash(rest);
        rest.Override(Settler, default, Levels(rest: Number("0")));
        var resting = Hash(rest);

        rest.SettlerDied(Settler);

        Assert.NotEqual(empty, resting);
        Assert.Equal(empty, Hash(rest));
    }

    private static SettlerActivity Sleeping { get; } = new(ActivityKind.Sleep, Destination.Home, 0);

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private static int At(int hour, int minute = 0) => (hour * 3600) + (minute * 60);

    // Steps from 06:00 of day 1 to the time of day 7.
    private static int StepsToDay7(int hour, int minute) =>
        (6 * StepsPerDay) + ((hour - 6) * StepsPerHour) + minute;

    private static Ratio[] Levels(Ratio? water = null, Ratio? food = null, Ratio? rest = null)
    {
        var full = Number("100");
        return [water ?? full, food ?? full, rest ?? full, full, full];
    }

    private static NeedService Service() =>
        new(Needs, new FlowScale(Number("1")), new NoSupply(), StepHours);

    private static SettlerId[] Settlers(int count) =>
        [.. Enumerable.Range(1, count).Select(id => new SettlerId(id))];

    private static int[] DwellingsOf(ShelterAssignment shelter, int count) =>
        [.. Settlers(count).Select(shelter.DwellingOf)];

    private static ulong Hash(IHashableState state) => new StateHasher([state]).Compute().Total;

    private static HousingDouble Housing(params (int Id, int Places)[] dwellings)
    {
        var housing = new HousingDouble();
        housing.Set(dwellings);
        return housing;
    }

    private sealed class HousingDouble : IHousingPlaces
    {
        private Dwelling[] _dwellings = [];

        public ReadOnlySpan<Dwelling> Dwellings => _dwellings;

        public void Set(params (int Id, int Places)[] dwellings) =>
            _dwellings = [.. dwellings.Select(dwelling => new Dwelling(dwelling.Id, dwelling.Places))];
    }

    private sealed class NoSupply : IServiceSupply
    {
        public void Consume(in NeedConsumption consumption) => throw new InvalidOperationException();
    }
}
