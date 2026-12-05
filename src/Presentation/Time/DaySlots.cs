using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// A stretch of the day with its own real-time weight (partida/tiempo, rule 6). It holds its
/// start but not its end, and wraps past midnight when the end is not after the start.
/// </summary>
public readonly record struct DaySlot(int StartSecondOfDay, int EndSecondOfDay, Ratio Weight)
{
    internal int LengthSeconds
    {
        get
        {
            int length = SinceStart(EndSecondOfDay);
            return length == 0 ? DaySlots.SecondsPerDay : length;
        }
    }

    internal bool Holds(int secondOfDay) => SinceStart(secondOfDay) < LengthSeconds;

    private int SinceStart(int secondOfDay) =>
        (secondOfDay - StartSecondOfDay + DaySlots.SecondsPerDay) % DaySlots.SecondsPerDay;
}

/// <summary>The slots that split a whole day. Their data is validated where it is loaded.</summary>
public sealed class DaySlots
{
    // Universal constant: a world day lasts 24 hours (partida/tiempo, rule 1).
    internal const int SecondsPerDay = 86_400;

    private readonly DaySlot[] _slots;

    public DaySlots(IReadOnlyList<DaySlot> slots)
    {
        ArgumentNullException.ThrowIfNull(slots);

        _slots = [.. slots];
        WeightedSeconds = SumWeightedSeconds(_slots);
    }

    /// <summary>The sum over all slots of weight times seconds of world time (F1).</summary>
    public Ratio WeightedSeconds { get; }

    /// <summary>The slot that holds <paramref name="secondOfDay"/>.</summary>
    public DaySlot At(int secondOfDay)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(secondOfDay);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(secondOfDay, SecondsPerDay);

        foreach (DaySlot slot in _slots)
        {
            if (slot.Holds(secondOfDay))
            {
                return slot;
            }
        }

        throw new InvalidOperationException($"No slot holds the second {secondOfDay} of the day.");
    }

    private static Ratio SumWeightedSeconds(DaySlot[] slots)
    {
        Ratio sum = default;
        foreach (DaySlot slot in slots)
        {
            var weighted = new Ratio(checked(slot.Weight.Numerator * slot.LengthSeconds), slot.Weight.Denominator);
            sum = new Ratio(
                checked((sum.Numerator * weighted.Denominator) + (weighted.Numerator * sum.Denominator)),
                checked(sum.Denominator * weighted.Denominator));
        }

        return sum;
    }
}
