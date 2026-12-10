using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// The night fire and when warmth is served (necesidades, rules 15 and 28.3). It keeps no state: whoever runs
/// the settlers stores the pending it gives at the start of a slot.
/// </summary>
/// <param name="needs">The service threshold of warmth and its wear, which are data.</param>
/// <param name="warmthNeedId">The need served by fuel.</param>
/// <param name="schedule">The slots of the day.</param>
/// <param name="cold">Where the minimum temperature of the day at a home is read.</param>
public sealed class NightFire(NeedsDefinition needs, int warmthNeedId, DaySchedule schedule, IHomeColdSource cold)
{
    // A universal constant of the clock.
    private const int SecondsPerHour = 3600;

    // The top of the scale of every level (necesidades, rule 2).
    private static readonly Ratio Full = new(100, 1);

    private static readonly Ratio Zero = new(0, 1);

    // The wear of F4 taken a second at a time, so that a long sleep does not stop it at an empty level.
    private readonly WarmthWear _wearPerSecond = new(needs, cold, new Ratio(1, SecondsPerHour));

    /// <summary>Worked out once, when the slot starts.</summary>
    /// <returns>
    /// The warmth that sleeping would cost, in points, if the slot is the last one that covers warmth before the
    /// sleep; 0 for any other slot.
    /// </returns>
    public Ratio PendingAtStartOf(ScheduleSlot slot, SettlerId settler, bool hasPlace)
    {
        var sleep = SleepAfter(slot);
        if (sleep is null)
        {
            return Zero;
        }

        var coldOfTheDay = _wearPerSecond.ColdOfTheDay(settler);
        var perSecond = RatioMath.Subtract(Full, _wearPerSecond.Worn(Full, coldOfTheDay, hasPlace, asleep: false));
        return RatioMath.Multiply(perSecond, new Ratio(DaySchedule.DurationOf(sleep), 1));
    }

    /// <summary>
    /// Whether a service of warmth can start at the second, also right after another one ends (rule 28.3).
    /// </summary>
    public bool ServesAt(int secondOfDay, WarmthStatus warmth) =>
        Covers(schedule.SlotAt(secondOfDay))
        && (warmth.Level <= needs.Needs[warmthNeedId].ServiceThreshold || warmth.Pending > Zero);

    private bool Covers(ScheduleSlot slot) => slot.Covers.Contains(needs.Needs[warmthNeedId].TextId);

    // The sleep that follows a slot of warmth with no other slot of warmth in between; null if there is none.
    private ScheduleSlot? SleepAfter(ScheduleSlot slot)
    {
        if (!Covers(slot))
        {
            return null;
        }

        // It ends: at the latest it comes round to the slot it started from, which covers warmth.
        var next = schedule.SlotAt(slot.EndSecond);
        while (next.Activity != SlotActivity.Sleep && !Covers(next))
        {
            next = schedule.SlotAt(next.EndSecond);
        }

        return next.Activity == SlotActivity.Sleep ? next : null;
    }
}
