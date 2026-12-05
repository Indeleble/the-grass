using System;
using System.Collections.Generic;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>
/// A stretch of the day with its own real-time weight (partida/tiempo, rule 6). It holds its
/// start but not its end, and wraps past midnight when the end is not after the start.
/// </summary>
public readonly record struct DaySlot(int StartSecondOfDay, int EndSecondOfDay, Ratio Weight);

/// <summary>The slots that split a whole day. Their data is validated where it is loaded.</summary>
public sealed class DaySlots
{
    public DaySlots(IReadOnlyList<DaySlot> slots)
    {
    }

    /// <summary>The sum over all slots of weight times seconds of world time (F1).</summary>
    public Ratio WeightedSeconds => throw new NotImplementedException();

    /// <summary>The slot that holds <paramref name="secondOfDay"/>.</summary>
    public DaySlot At(int secondOfDay) => throw new NotImplementedException();
}
