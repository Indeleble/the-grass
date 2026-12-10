using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The night fire and when warmth is served (necesidades, rules 15 and 28.3).</summary>
public sealed class NightFire(NeedsDefinition needs, int warmthNeedId, DaySchedule schedule, IHomeColdSource cold)
{
    public Ratio PendingAtStartOf(ScheduleSlot slot, SettlerId settler, bool hasPlace) =>
        throw new NotImplementedException($"{needs}{warmthNeedId}{schedule}{cold}");

    public bool ServesAt(int secondOfDay, WarmthStatus warmth) =>
        throw new NotImplementedException($"{needs}{warmthNeedId}{schedule}{cold}");
}
