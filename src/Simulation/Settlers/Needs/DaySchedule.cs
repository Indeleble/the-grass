using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The slots of one day, covering its 24 hours with no overlap (necesidades, rule 5).</summary>
/// <remarks>A slot is [start, end) and may cross midnight; a slot whose end equals its start is empty.</remarks>
public sealed class DaySchedule(IReadOnlyList<ScheduleSlot> slots)
{
    /// <summary>A universal constant: the seconds of a world day, as in <c>Calendar</c>.</summary>
    public const int DaySeconds = 86_400;

    public IReadOnlyList<ScheduleSlot> Slots { get; } = slots;

    public static DaySchedule FromDefinition(ScheduleDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new DaySchedule(definition.Slots);
    }

    /// <summary>The slot that holds the second. The slots are a handful, so this does not grow with the colony.</summary>
    public ScheduleSlot SlotAt(int secondOfDay)
    {
        // By index: walking the list through its interface allocates an enumerator for every settler in every
        // step (24 bytes per call, seen in the allocation test of this class).
        for (var index = 0; index < Slots.Count; index++)
        {
            var slot = Slots[index];
            if (OffsetFrom(slot.StartSecond, secondOfDay) < DurationOf(slot))
            {
                return slot;
            }
        }

        throw new InvalidOperationException($"No slot holds second {secondOfDay}: the schedule does not cover the day.");
    }

    public SlotActivity ActivityAt(int secondOfDay) => SlotAt(secondOfDay).Activity;

    public int SecondsOf(SlotActivity activity) =>
        Slots.Where(slot => slot.Activity == activity).Sum(DurationOf);

    public static int DurationOf(ScheduleSlot slot) => OffsetFrom(slot.StartSecond, slot.EndSecond);

    /// <summary>Seconds from <paramref name="from"/> forward to <paramref name="to"/>, wrapping at midnight.</summary>
    public static int OffsetFrom(int from, int to) => (((to - from) % DaySeconds) + DaySeconds) % DaySeconds;
}
