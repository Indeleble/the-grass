using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Time;
using TheGrass.Simulation.Water;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

public sealed class SoilSubstepPlannerTests
{
    private const int StepSeconds = 60;
    private const int StepsPerDay = 1_440;
    private const int StepsPerHour = 60;
    private const int SubstepsPerNaturalDay = 4;
    private const int LeadSteps = 20;

    // 15 days per season give a calendar factor of 1461/240 = 6.0875.
    private const int DaysPerSeason = 15;
    private const long FactorNumerator = 1_461;
    private const long FactorDenominator = 240;
    private const int StartHour = 6;

    [Theory]
    [InlineData(15, 25)]
    [InlineData(90, 5)]
    [InlineData(10, 37)]
    public void TheSubstepsOfADayAreTheNaturalOnesTimesTheFactorRoundedUp(int daysPerSeason, int expected)
    {
        var planner = Planner(daysPerSeason: daysPerSeason);

        Assert.Equal(expected, planner.SubstepsPerDay);
        Assert.Equal(expected, SubstepsOfHumidityDay(planner, day: 1).Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(60)]
    public void TheSubstepsAreUniformAlsoAcrossDays(int day)
    {
        var planner = Planner();
        var steps = SubstepsOfHumidityDay(planner, day - 1)
            .TakeLast(1)
            .Concat(SubstepsOfHumidityDay(planner, day))
            .Select(planned => planned.Step)
            .ToList();

        var gaps = steps.Zip(steps.Skip(1), (previous, next) => next - previous).ToList();

        Assert.Equal(25, gaps.Count);
        Assert.All(gaps, gap => Assert.InRange(gap, StepsPerDay / 25, (StepsPerDay / 25) + 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(61)]
    public void TheLastSubstepRunsTheLeadStepsBeforeTheLastStepOfTheDay(int day)
    {
        var last = SubstepsOfHumidityDay(Planner(), day).Select(planned => planned.Step).LastOrDefault();

        Assert.Equal(LastStepOfDay(day, StartHour) - LeadSteps, last);
    }

    [Fact]
    public void EachSubstepCarriesTheStepsSinceThePreviousOne()
    {
        var planner = Planner();
        var previous = SubstepsOfHumidityDay(planner, day: 0).Select(planned => planned.Step).LastOrDefault();
        var day = SubstepsOfHumidityDay(planner, day: 1);

        Assert.NotEmpty(day);
        foreach (var (step, substep) in day)
        {
            Assert.Equal(step - previous, substep.ElapsedSteps);
            previous = step;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(18)]
    [InlineData(23)]
    public void TheFirstDayAddsUpToExactlyThePartOfTheDayThatIsLeft(int startHour)
    {
        var day = SubstepsOfHumidityDay(Planner(startHour: startHour), day: 0, startHour);

        Assert.Equal((24 - startHour) * StepsPerHour, day.Sum(planned => planned.Substep.ElapsedSteps));
    }

    [Fact]
    public void TheNaturalDaysInQ16DoNotDriftFromTheExactTotal()
    {
        var planner = Planner();
        long total = 0;
        for (var day = 0; day <= 40; day++)
        {
            total += SubstepsOfHumidityDay(planner, day).Sum(planned => (long)planned.Substep.NaturalDaysQ16);

            Assert.Equal(Q16At((day + 1) * StepsPerDay) - Q16At(StartHour * StepsPerHour), total);
        }
    }

    [Fact]
    public void TheAnswerForAStepDoesNotDependOnWhatWasAskedBefore()
    {
        var forwards = SubstepsOfHumidityDay(Planner(), day: 3);
        var planner = Planner();

        var backwards = forwards.AsEnumerable().Reverse().Select(planned => planner.Plan(planned.Step)).Reverse();

        Assert.NotEmpty(forwards);
        Assert.Equal(forwards.Select(planned => (SoilSubstep?)planned.Substep), backwards);
    }

    [Fact]
    public void MoreSubstepsThanStepsLeftByTheLeadIsRefused()
    {
        // 90 days per season give a factor of 1461/1440, close to one.
        const int tooMany = 1_400; // N = ceil(1400 * 1461 / 1440) = 1421 > 1440 - 20

        Assert.Throws<ArgumentOutOfRangeException>(() => Planner(daysPerSeason: 90, substepsPerNaturalDay: tooMany));
    }

    [Fact]
    public void AsManySubstepsAsStepsLeftByTheLeadIsAccepted()
    {
        const int justEnough = 1_399; // N = ceil(1399 * 1461 / 1440) = 1420 = 1440 - 20

        Assert.Equal(1_420, Planner(daysPerSeason: 90, substepsPerNaturalDay: justEnough).SubstepsPerDay);
    }

    [Theory]
    [InlineData(0, LeadSteps)]
    [InlineData(SubstepsPerNaturalDay, -1)]
    public void ParametersOutOfRangeAreRefused(int substepsPerNaturalDay, int leadSteps)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Planner(substepsPerNaturalDay: substepsPerNaturalDay, leadSteps: leadSteps));
    }

    [Fact]
    public void AFirstDayTooShortToHoldItsLastSubstepIsRefused()
    {
        // Starting at 23:00 the first day has 60 steps.
        Assert.Throws<ArgumentOutOfRangeException>(() => Planner(startHour: 23, leadSteps: 60));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void StepsAreCountedFromOne(long step)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Planner().Plan(step));
    }

    private static SoilSubstepPlanner Planner(
        int daysPerSeason = DaysPerSeason,
        int startHour = StartHour,
        int substepsPerNaturalDay = SubstepsPerNaturalDay,
        int leadSteps = LeadSteps) =>
        new(
            new WorldTimeParameters(StepSeconds, 2_400, daysPerSeason, startHour * StepsPerHour * StepSeconds),
            new HydrologyMoistureParameters { SubstepsPerNaturalDay = substepsPerNaturalDay, LeadSteps = leadSteps });

    private static long LastStepOfDay(int day, int startHour) =>
        ((day + 1L) * StepsPerDay) - (startHour * StepsPerHour);

    // A humidity day ends on the step that runs the lead before the last step of its calendar day.
    private static List<(long Step, SoilSubstep Substep)> SubstepsOfHumidityDay(
        SoilSubstepPlanner planner, int day, int startHour = StartHour)
    {
        var first = day == 0 ? 1 : LastStepOfDay(day - 1, startHour) - LeadSteps + 1;
        var found = new List<(long, SoilSubstep)>();
        for (var step = first; step <= LastStepOfDay(day, startHour) - LeadSteps; step++)
        {
            if (planner.Plan(step) is { } substep)
            {
                found.Add((step, substep));
            }
        }

        return found;
    }

    private static long Q16At(long stepsSinceMidnightOfDayZero) =>
        stepsSinceMidnightOfDayZero * FactorNumerator * 65_536 / (FactorDenominator * StepsPerDay);
}
