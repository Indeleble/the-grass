using System;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// Turns world time into real time for each speed (partida/tiempo, F1, F3 and F4). Every figure
/// is an exact fraction, so that data boundaries can be compared without rounding.
/// </summary>
public sealed class StepTiming
{
    // Universal constant.
    private const int SecondsPerHour = 3_600;

    // 1x is by definition the reference speed, the only one with slots (partida/tiempo, rule 7).
    private static readonly Ratio ReferenceSpeed = new(1, 1);

    // Away from the reference speed every second of the day weighs 1.
    private static readonly Ratio EvenWeight = new(1, 1);
    private static readonly Ratio EvenWeightedSeconds = new(DaySlots.SecondsPerDay, 1);

    private readonly Ratio _dayRealSeconds;
    private readonly DaySlots _slots;
    private readonly int _worldStepSeconds;

    public StepTiming(Ratio dayRealSeconds, DaySlots slots, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(slots);

        _dayRealSeconds = dayRealSeconds;
        _slots = slots;
        _worldStepSeconds = worldStepSeconds;
    }

    /// <summary>Real seconds that the world hour around <paramref name="secondOfDay"/> lasts (F1).</summary>
    public Ratio RealSecondsPerHour(int secondOfDay, Ratio speed)
    {
        ThrowIfNotPositive(speed);
        DaySlot slot = _slots.At(secondOfDay);
        bool hasSlots = speed == ReferenceSpeed;
        Ratio weight = hasSlots ? slot.Weight : EvenWeight;
        Ratio weightedSeconds = hasSlots ? _slots.WeightedSeconds : EvenWeightedSeconds;

        // Grouped so that each partial fraction reduces and the terms stay far from overflowing.
        return Multiply(
            Divide(Multiply(_dayRealSeconds, weight), speed),
            Divide(new Ratio(SecondsPerHour, 1), weightedSeconds));
    }

    /// <summary>Real seconds that the step starting at <paramref name="secondOfDay"/> lasts.</summary>
    public Ratio RealSecondsPerStep(int secondOfDay, Ratio speed) =>
        Multiply(RealSecondsPerHour(secondOfDay, speed), new Ratio(_worldStepSeconds, SecondsPerHour));

    /// <summary>Simulation steps per real second around <paramref name="secondOfDay"/> (F4).</summary>
    public Ratio StepsPerRealSecond(int secondOfDay, Ratio speed) =>
        Divide(new Ratio(1, 1), RealSecondsPerStep(secondOfDay, speed));

    /// <summary>Real seconds that a number of whole days lasts (F3).</summary>
    public Ratio RealSecondsForDays(long days, Ratio speed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(days);
        ThrowIfNotPositive(speed);

        return Divide(Multiply(new Ratio(days, 1), _dayRealSeconds), speed);
    }

    private static void ThrowIfNotPositive(Ratio speed)
    {
        if (speed.Numerator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(speed), "The speed must be greater than zero.");
        }
    }

    private static Ratio Multiply(Ratio first, Ratio second) => new(
        checked(first.Numerator * second.Numerator),
        checked(first.Denominator * second.Denominator));

    private static Ratio Divide(Ratio dividend, Ratio divisor) =>
        Multiply(dividend, new Ratio(divisor.Denominator, divisor.Numerator));
}
