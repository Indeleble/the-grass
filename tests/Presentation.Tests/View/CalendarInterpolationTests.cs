using System;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Presentation.Tests.View.ViewFakes;

namespace TheGrass.Presentation.Tests.View;

public class CalendarInterpolationTests
{
    private const int SecondsPerDay = 86_400;
    private const int ElevenPm = 23 * 3_600;
    private const int TenAm = 10 * 3_600;

    // One day per season, so that midnight changes the season too, and the fourth one the year.
    private const int DaysPerSeason = 1;

    [Fact]
    public void ThePublicationCarriesTheDateOfItsStep()
    {
        var calendar = CalendarFrom(TenAm);
        var game = new Game(calendar);

        var publication = game.Publication(5);

        var date = calendar.DateAt(5);
        Assert.Equal(new PublishedDate(date.Year, (int)date.Season, date.Day, date.SecondOfDay), publication.Date);
    }

    [Theory]
    [InlineData(ElevenPm)]
    [InlineData(TenAm)]
    public void ChangingFromOneToFiveSpeedDoesNotJumpAndPauseDoesNotChange(int startSecondOfDay)
    {
        // Frames of 1x at 60 frames per second and a step of 0.75 s, then five times faster, then paused.
        const double AtOne = 1.0 / 45;
        var game = new Game(CalendarFrom(startSecondOfDay));
        var previous = game.Publication(1);
        var current = game.Publication(2);

        var before = Seconds(StepInterpolation.Calendar(previous, current, 0.4));
        var atOne = Seconds(StepInterpolation.Calendar(previous, current, 0.4 + AtOne));
        var atFive = Seconds(StepInterpolation.Calendar(previous, current, 0.4 + (6 * AtOne)));
        var paused = Seconds(StepInterpolation.Calendar(previous, current, 0.4 + (6 * AtOne)));

        Assert.Equal(AtOne * StepSeconds, atOne - before, 6);
        Assert.Equal(5 * AtOne * StepSeconds, atFive - atOne, 6);
        Assert.Equal(atFive, paused);
    }

    [Theory]
    [InlineData(ElevenPm, 1)]
    [InlineData(ElevenPm, 2)]
    [InlineData(TenAm, 3)]
    public void TheHourIsContinuousAndMonotonicAcrossStepsDaysSeasonsAndYears(int startSecondOfDay, int seed)
    {
        var random = new Random(seed);
        var game = new Game(CalendarFrom(startSecondOfDay));
        var previous = game.Publication(1);
        var shown = Seconds(StepInterpolation.Calendar(previous, previous, 0));

        // Four days and a bit: every season and the turn of the year.
        for (var step = 2; step <= (4 * SecondsPerDay / StepSeconds) + 200; step++)
        {
            var current = game.Publication(step);
            var fraction = 0.0;
            while (true)
            {
                var next = Seconds(StepInterpolation.Calendar(previous, current, fraction));

                Assert.InRange(next - shown, -1e-6, (StepSeconds / 2.0) + 1e-6);
                shown = next;
                if (fraction >= 1)
                {
                    break;
                }

                fraction = Math.Min(1, fraction + (random.NextDouble() / 2));
            }

            game.View.Release(previous);
            previous = current;
        }
    }

    [Fact]
    public void MidnightStartsTheNextDayWithItsSeasonAndYear()
    {
        var game = new Game(CalendarFrom(ElevenPm));
        var lastOfTheYear = (3 * SecondsPerDay / StepSeconds) + 60;
        var previous = game.Publication(lastOfTheYear - 1);
        var current = game.Publication(lastOfTheYear);

        var before = StepInterpolation.Calendar(previous, current, 0.5);
        var midnight = StepInterpolation.Calendar(previous, current, 1);

        Assert.Equal(new CalendarPhase(1, (int)Season.Winter, 1, SecondsPerDay - 30), before);
        Assert.Equal(new CalendarPhase(2, (int)Season.Spring, 1, 0), midnight);
    }

    [Fact]
    public void AMergedPublicationShowsTheNewestStepWithoutInterpolating()
    {
        var calendar = CalendarFrom(TenAm);
        var game = new Game(calendar);
        game.View.Release(game.Publication(1));
        var merged = game.Merged(2, 13);

        var phase = StepInterpolation.Calendar(merged, merged, 0.25);
        var fromBefore = StepInterpolation.Calendar(previous: merged, current: merged, fraction: 0);

        Assert.True(merged.FirstStep < merged.Step);
        Assert.Equal(PhaseOf(calendar.DateAt(13)), phase);
        Assert.Equal(phase, fromBefore);
    }

    [Fact]
    public void APreviousStepThatIsNotTheOneBeforeIsNotInterpolatedFrom()
    {
        var calendar = CalendarFrom(TenAm);
        var game = new Game(calendar);
        var previous = game.Publication(1);
        var current = game.Publication(3);

        Assert.Equal(PhaseOf(calendar.DateAt(3)), StepInterpolation.Calendar(previous, current, 0.25));
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(2, 2)]
    public void AFractionOutsideTheStretchIsHeldInside(double fraction, int step)
    {
        var calendar = CalendarFrom(TenAm);
        var game = new Game(calendar);
        var previous = game.Publication(1);
        var current = game.Publication(2);

        Assert.Equal(PhaseOf(calendar.DateAt(step)), StepInterpolation.Calendar(previous, current, fraction));
    }

    [Fact]
    public void AFractionThatIsNotANumberIsRejected()
    {
        var game = new Game(CalendarFrom(TenAm));
        var publication = game.Publication(1);

        Assert.Throws<ArgumentException>(
            () => StepInterpolation.Calendar(publication, publication, double.NaN));
    }

    [Fact]
    public void ThePhaseGivesTheFractionOfTheDayAndOfTheSeason()
    {
        var noonOfTheSecondDay = new CalendarPhase(1, (int)Season.Summer, 2, SecondsPerDay / 2);

        Assert.Equal(0.5, noonOfTheSecondDay.DayFraction);
        Assert.Equal(0.375, noonOfTheSecondDay.SeasonPhase(daysPerSeason: 4));
    }

    [Fact]
    public void InterpolatingTheCalendarAllocatesNothing()
    {
        var game = new Game(CalendarFrom(TenAm));
        var previous = game.Publication(1);
        var current = game.Publication(2);
        StepInterpolation.Calendar(previous, current, 0.1);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 1_000; frame++)
        {
            StepInterpolation.Calendar(previous, current, frame / 1_000.0);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static Calendar CalendarFrom(int startSecondOfDay) => new(StepSeconds, DaysPerSeason, startSecondOfDay);

    private static CalendarPhase PhaseOf(WorldDate date) =>
        new(date.Year, (int)date.Season, date.Day, date.SecondOfDay);

    // World seconds since the first midnight.
    private static double Seconds(CalendarPhase phase) =>
        ((((((phase.Year - 1) * 4) + phase.SeasonIndex) * DaysPerSeason) + phase.Day - 1) * (double)SecondsPerDay)
        + phase.SecondOfDay;

    internal sealed class Game(Calendar calendar)
    {
        private readonly PublisherRegistry _registry =
            Registry((in PublishContext context, PublicationWriter writer) => { });

        public ISimulationView View => _registry.View;

        public StepPublication Publication(long step)
        {
            Publish(step);
            return Take(View);
        }

        // With no buffer left, the later steps are merged into the one that stays; publishing again sends it.
        public StepPublication Merged(long first, long last)
        {
            for (var step = first; step <= last; step++)
            {
                Publish(step);
            }

            while (View.TryTakeNext(out var sent))
            {
                View.Release(sent);
            }

            _registry.PublishBetweenSteps();
            return Take(View);
        }

        private void Publish(long step) =>
            _registry.Publish(new StepContext(
                step, StepSeconds, calendar.DateAt(step - 1), calendar.DateAt(step), step, default, ClosesDay: false));
    }
}
