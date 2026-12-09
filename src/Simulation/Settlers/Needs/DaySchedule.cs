using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The slots of one day, covering its 24 hours with no overlap (necesidades, rule 5).</summary>
public sealed class DaySchedule
{
    public DaySchedule(IReadOnlyList<ScheduleSlot> slots, int daySeconds)
    {
        Slots = slots;
        DaySeconds = daySeconds;
    }

    public IReadOnlyList<ScheduleSlot> Slots { get; }

    public int DaySeconds { get; }

    public static DaySchedule FromDefinition(ScheduleDefinition definition) => throw new NotImplementedException();

    public ScheduleSlot SlotAt(int secondOfDay) => throw new NotImplementedException();

    public SlotActivity ActivityAt(int secondOfDay) => throw new NotImplementedException();

    public int SecondsOf(SlotActivity activity) => throw new NotImplementedException();
}
