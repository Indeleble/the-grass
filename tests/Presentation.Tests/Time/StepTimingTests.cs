using System;
using System.Globalization;
using TheGrass.ModApi.Numerics;
using TheGrass.Presentation.Time;
using Xunit;

namespace TheGrass.Presentation.Tests.Time;

public class StepTimingTests
{
    private const int StepSeconds = 60;
    private const int SecondsPerHour = 3_600;
    private const int SecondsPerDay = 86_400;
    private const long DaysPerSeason = 15;
    private const long DaysPerYear = 4 * DaysPerSeason;
    private const string DaySeconds = "600";
    private const string Hundredth = "0.01";
    private const string Thousandth = "0.001";

    // CA-10: each slot lasts the sum of its steps, as the injected clock would walk them.
    [Theory]
    [InlineData("6:00", "7:30", "67.77")]
    [InlineData("7:30", "12:00", "121.99")]
    [InlineData("12:00", "13:30", "67.77")]
    [InlineData("13:30", "17:00", "94.88")]
    [InlineData("17:00", "22:00", "225.90")]
    [InlineData("22:00", "6:00", "21.69")]
    public void SlotAtReferenceSpeed_LastsTheSumOfItsSteps(string start, string end, string expected)
    {
        Ratio elapsed = WalkSteps(ProposedTiming(), SecondOfDay(start), SecondOfDay(end), Number("1"));

        AssertWithin(Number(expected), Number(Hundredth), elapsed);
    }

    // CA-10.
    [Fact]
    public void WholeDayAtReferenceSpeed_Lasts600Seconds()
    {
        Ratio elapsed = WalkSteps(ProposedTiming(), 0, 0, Number("1"));

        AssertWithin(Number(DaySeconds), Number(Hundredth), elapsed);
    }

    // CA-51 and rule 6: a slot holds its start and not its end, also across midnight.
    [Theory]
    [InlineData("5:59", "0.06")]
    [InlineData("6:00", "1")]
    [InlineData("7:29", "1")]
    [InlineData("7:30", "0.6")]
    [InlineData("21:59", "1")]
    [InlineData("22:00", "0.06")]
    [InlineData("23:59", "0.06")]
    [InlineData("0:00", "0.06")]
    public void StepStart_BelongsToTheSlotThatHoldsIt(string start, string weight)
    {
        DaySlot slot = ProposedSlots().At(SecondOfDay(start));

        Assert.Equal(Number(weight), slot.Weight);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(SecondsPerDay)]
    public void SecondOutsideTheDay_IsRejected(int secondOfDay)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProposedSlots().At(secondOfDay));
    }

    // CA-10, F1: 8 h x 0.06 + 8 h x 0.6 + 8 h x 1 = 13.28 weighted hours.
    [Fact]
    public void ProposedSlots_Add1328HundredthsOfWeightedHours()
    {
        Assert.Equal(new Ratio(1_328L * SecondsPerHour, 100), ProposedSlots().WeightedSeconds);
    }

    [Fact]
    public void SingleSlotThatStartsWhereItEnds_CoversTheWholeDay()
    {
        var slots = new DaySlots([new DaySlot(SecondOfDay("6:00"), SecondOfDay("6:00"), Number("1"))]);

        Assert.Equal(new Ratio(SecondsPerDay, 1), slots.WeightedSeconds);
        Assert.Equal(Number("1"), slots.At(SecondOfDay("5:59")).Weight);
    }

    // CA-11 and CA-55 (figures of F1 for a 600 s day): every hour lasts the same, day or night.
    [Theory]
    [InlineData("0.1", "250")]
    [InlineData("0.25", "100")]
    [InlineData("5", "5")]
    [InlineData("50", "0.5")]
    public void AwayFromReferenceSpeed_EveryHourLastsTheSame(string speed, string expected)
    {
        StepTiming timing = ProposedTiming();

        for (int hour = 0; hour < 24; hour++)
        {
            AssertWithin(
                Number(expected),
                Number(Thousandth),
                timing.RealSecondsPerHour(hour * SecondsPerHour, Number(speed)));
        }
    }

    // CA-11 and CA-55.
    [Theory]
    [InlineData("0.1", "2000")]
    [InlineData("0.25", "800")]
    [InlineData("5", "40")]
    [InlineData("50", "4")]
    public void AwayFromReferenceSpeed_TheNightHasNoSlotWeight(string speed, string expected)
    {
        Ratio night = WalkSteps(ProposedTiming(), SecondOfDay("22:00"), SecondOfDay("6:00"), Number(speed));

        AssertWithin(Number(expected), Number(Thousandth), night);
    }

    // CA-12 and CA-55: no days, a day, a season and a year.
    [Theory]
    [InlineData("0.1", 0, "0")]
    [InlineData("1", 0, "0")]
    [InlineData("50", 0, "0")]
    [InlineData("0.1", 1, "6000")]
    [InlineData("0.25", 1, "2400")]
    [InlineData("1", 1, "600")]
    [InlineData("5", 1, "120")]
    [InlineData("50", 1, "12")]
    [InlineData("50", DaysPerSeason, "180")]
    [InlineData("0.1", DaysPerYear, "360000")]
    [InlineData("0.25", DaysPerYear, "144000")]
    [InlineData("1", DaysPerYear, "36000")]
    [InlineData("5", DaysPerYear, "7200")]
    [InlineData("50", DaysPerYear, "720")]
    public void WholeDays_LastTheirShareOfTheDayDividedBySpeed(string speed, long days, string expected)
    {
        Ratio duration = ProposedTiming().RealSecondsForDays(days, Number(speed));

        AssertWithin(Number(expected), Number(Hundredth), duration);
    }

    [Fact]
    public void NegativeDays_AreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ProposedTiming().RealSecondsForDays(-1, Number("1")));
    }

    // CA-26 and CA-55.
    [Theory]
    [InlineData("1", "6:00", "1.328")]
    [InlineData("1", "7:30", "2.213")]
    [InlineData("1", "22:00", "22.13")]
    [InlineData("5", "22:00", "12")]
    [InlineData("50", "6:00", "120")]
    [InlineData("50", "22:00", "120")]
    [InlineData("0.25", "22:00", "0.6")]
    [InlineData("0.1", "22:00", "0.24")]
    public void ProposedData_AsksForTheseStepsPerSecond(string speed, string time, string expected)
    {
        Ratio steps = ProposedTiming().StepsPerRealSecond(SecondOfDay(time), Number(speed));

        AssertWithinOnePerMille(Number(expected), steps);
    }

    // CA-26: the fastest valid speed over the shortest day.
    [Fact]
    public void HundredfoldSpeedOnA60SecondDay_AsksFor2400StepsPerSecond()
    {
        var timing = new StepTiming(Number("60"), ProposedSlots(), StepSeconds);

        AssertWithinOnePerMille(Number("2400"), timing.StepsPerRealSecond(0, Number("100")));
    }

    // CA-26: the shortest slot that CA-30 accepts, 11 h 1 min at weight 0.02 on a 60 s day.
    [Fact]
    public void ShortestValidSlotAtReferenceSpeed_AsksFor660StepsPerSecond()
    {
        int boundary = SecondOfDay("11:01");
        var slots = new DaySlots(
            [new DaySlot(0, boundary, Number("0.02")), new DaySlot(boundary, 0, Number("1"))]);
        var timing = new StepTiming(Number("60"), slots, StepSeconds);

        AssertWithinOnePerMille(Number("660.2"), timing.StepsPerRealSecond(0, Number("1")));
        AssertWithin(
            Number("1.0012"),
            Number("0.0001"),
            WalkSteps(timing, 0, boundary, Number("1")));
    }

    // CA-30 boundaries are compared exactly later on, so the figures must carry no rounding.
    [Fact]
    public void Durations_AreExactFractions()
    {
        StepTiming timing = ProposedTiming();

        // 600 s x 0.06 / 13.28 h = 225/83 s per hour of the night.
        Assert.Equal(new Ratio(225, 83), timing.RealSecondsPerHour(0, Number("1")));
        Assert.Equal(new Ratio(15, 332), timing.RealSecondsPerStep(0, Number("1")));
        Assert.Equal(new Ratio(332, 15), timing.StepsPerRealSecond(0, Number("1")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SpeedThatIsNotPositive_IsRejected(long speed)
    {
        StepTiming timing = ProposedTiming();
        var value = new Ratio(speed, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => timing.RealSecondsPerHour(0, value));
        Assert.Throws<ArgumentOutOfRangeException>(() => timing.RealSecondsPerStep(0, value));
        Assert.Throws<ArgumentOutOfRangeException>(() => timing.StepsPerRealSecond(0, value));
        Assert.Throws<ArgumentOutOfRangeException>(() => timing.RealSecondsForDays(1, value));
    }

    private static StepTiming ProposedTiming() => new(Number(DaySeconds), ProposedSlots(), StepSeconds);

    // The proposed slots of partida/tiempo, Parameters.
    private static DaySlots ProposedSlots() => new(
    [
        Slot("22:00", "6:00", "0.06"),
        Slot("6:00", "7:30", "1"),
        Slot("7:30", "12:00", "0.6"),
        Slot("12:00", "13:30", "1"),
        Slot("13:30", "17:00", "0.6"),
        Slot("17:00", "22:00", "1"),
    ]);

    private static DaySlot Slot(string start, string end, string weight) =>
        new(SecondOfDay(start), SecondOfDay(end), Number(weight));

    private static int SecondOfDay(string time)
    {
        string[] parts = time.Split(':');
        return (int.Parse(parts[0], CultureInfo.InvariantCulture) * SecondsPerHour)
            + (int.Parse(parts[1], CultureInfo.InvariantCulture) * 60);
    }

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    // Walks the steps from start up to end, wrapping at midnight; equal ends mean a whole day.
    private static Ratio WalkSteps(StepTiming timing, int start, int end, Ratio speed)
    {
        Ratio elapsed = default;
        int second = start;
        do
        {
            elapsed = Add(elapsed, timing.RealSecondsPerStep(second, speed));
            second = (second + StepSeconds) % SecondsPerDay;
        }
        while (second != end);

        return elapsed;
    }

    // Ratio only implements the generic IComparable, which Assert.InRange does not take.
    private static void AssertWithin(Ratio expected, Ratio tolerance, Ratio actual)
    {
        Ratio low = Add(expected, new Ratio(-tolerance.Numerator, tolerance.Denominator));
        Ratio high = Add(expected, tolerance);

        Assert.True(
            actual >= low && actual <= high,
            $"{actual.Numerator}/{actual.Denominator} is outside {expected.Numerator}/{expected.Denominator}"
            + $" +- {tolerance.Numerator}/{tolerance.Denominator}.");
    }

    private static void AssertWithinOnePerMille(Ratio expected, Ratio actual) =>
        AssertWithin(expected, new Ratio(expected.Numerator, checked(expected.Denominator * 1_000)), actual);

    private static Ratio Add(Ratio first, Ratio second) => new(
        checked((first.Numerator * second.Denominator) + (second.Numerator * first.Denominator)),
        checked(first.Denominator * second.Denominator));
}
