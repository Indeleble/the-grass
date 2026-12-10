using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Entities;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What the decision reads and writes outside itself.</summary>
/// <param name="Service">Serves the needs whose points per unit are data.</param>
/// <param name="Fuel">Serves the others, because what each unit gives depends on the fuel.</param>
/// <param name="Rest">Holds the settlers whose rest ran out; it is hashed and told of deaths on its own.</param>
public sealed record ServiceDecisionPorts(
    NeedService Service, FuelBurning Fuel, ISettlerMovement Movement, IReachableSources Sources, ExhaustedRest Rest);

/// <summary>The night fire of a settler (necesidades, rule 15).</summary>
/// <param name="Fire">Built on the schedule of the settler, whose slots decide when warmth is served.</param>
/// <param name="Pending">The points still to pay, as stored since the start of the slot.</param>
public readonly record struct NightWarmth(NightFire Fire, Ratio Pending);

/// <summary>What other systems say of the day of a settler.</summary>
/// <param name="Schedule">The default schedule, or the one derived from the workday of its post.</param>
/// <param name="HasPost">Whether it has a post.</param>
/// <param name="PostIsIdle">A generic in leisure: it keeps the post but there is nothing to do there.</param>
/// <param name="Night">Absent when no night fire is owed.</param>
public readonly record struct SettlerDay(
    DaySchedule Schedule, bool HasPost, bool PostIsIdle = false, NightWarmth? Night = null);

/// <summary>
/// Which need a settler attends to and where its activity takes it, decided every step with the levels at
/// the start of the step (necesidades, rules 10, 11 and 28). A step of a settler costs O(needs) and the search
/// of its row; it only allocates the first time a settler is seen.
/// </summary>
public sealed class ServiceDecision : IHashableState, IDeathEvents
{
    private const int NoNeed = -1;

    // A universal constant, for the duration of a service, which data gives in hours.
    private const int SecondsPerHour = 3_600;

    private readonly NeedsDefinition _needs;
    private readonly NeedStates _states;
    private readonly ServiceDecisionPorts _ports;

    // By need id; 0 for what is not served by going to a source.
    private readonly int[] _serviceSteps;

    // The need served by burning fuel, which has no points per unit of its own; or none.
    private readonly int _warmthNeed;

    // By the list of a slot, because the schedules of a workday keep the lists of the default one; this spares
    // searching by text in every step. Only looked up, never iterated.
    private readonly Dictionary<IReadOnlyList<string>, bool[]> _covered = new(ReferenceEqualityComparer.Instance);

    // One row per settler.
    private readonly ChildTable<SettlerId, SettlerActivity> _activities = new();

    public ServiceDecision(
        NeedsDefinition needs, ScheduleDefinition schedule, ServiceDecisionPorts ports, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(needs);
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(ports);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(worldStepSeconds);
        _needs = needs;
        _states = new NeedStates(needs);
        _ports = ports;
        _serviceSteps = [.. needs.Needs.Select(need => StepsOfService(need, worldStepSeconds))];
        _warmthNeed = needs.Needs.FirstOrDefault(IsServedByFuel)?.Id ?? NoNeed;
        foreach (var slot in schedule.Slots)
        {
            _covered[slot.Covers] =
                [.. needs.Needs.Select(need => slot.Covers.Contains(need.TextId, StringComparer.Ordinal))];
        }
    }

    public string SystemId => "settlers.needs.activity";

    /// <summary>One step of a living settler; once per settler and step, in any order of settlers.</summary>
    /// <param name="settler">The settler.</param>
    /// <param name="secondOfDay">The second of the day at the start of the step.</param>
    /// <param name="day">Its schedule and post.</param>
    /// <param name="levels">The level of each need at the start of the step, by need id.</param>
    public SettlerActivity Run(SettlerId settler, int secondOfDay, in SettlerDay day, ReadOnlySpan<Ratio> levels)
    {
        var rows = _activities.RowsOf(settler);
        var previous = rows.IsEmpty ? default : rows[0];
        var slot = SlotAt(day.Schedule, secondOfDay);
        var now = new Moment(settler, secondOfDay, day, slot, previous.Destination);
        var next = Resting(settler, previous, levels)
            ?? Attending(now, previous, levels)
            ?? AtItsPlace(slot.Activity, day);
        if (next.Destination != previous.Destination)
        {
            _ports.Movement.HeadTo(settler, next.Destination);
        }

        Store(settler, next);
        return next;
    }

    public void SettlerDied(SettlerId settler) => _activities.RemoveParent(settler);

    public void WriteState(ICanonicalWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        TableExport.WriteRows(writer, _activities);
        foreach (var activity in _activities.Rows)
        {
            writer.Write((int)activity.Kind);
            writer.Write((int)activity.Destination.Kind);
            writer.Write(activity.Destination.NeedId);
            writer.Write(activity.ServiceStepsLeft);
        }
    }

    private static int StepsOfService(NeedDefinition need, int worldStepSeconds)
    {
        if (need.Kind != NeedKind.Level || need.Source.Kind is not (NeedSourceKind.Water or NeedSourceKind.ResourceTag))
        {
            return 0;
        }

        // Rounded up: a service is not shorter than its duration.
        var seconds = checked((int)need.ServiceDurationHours.FloorOf(SecondsPerHour));
        return (seconds + worldStepSeconds - 1) / worldStepSeconds;
    }

    // DaySchedule.SlotAt walks the list through its interface, which allocates an enumerator for every settler
    // in every step (seen in the allocation test of this class).
    private static ScheduleSlot SlotAt(DaySchedule schedule, int secondOfDay)
    {
        var slots = schedule.Slots;
        for (var index = 0; index < slots.Count; index++)
        {
            if (DaySchedule.OffsetFrom(slots[index].StartSecond, secondOfDay) < DaySchedule.DurationOf(slots[index]))
            {
                return slots[index];
            }
        }

        return schedule.SlotAt(secondOfDay);
    }

    private static SettlerActivity AtItsPlace(SlotActivity slot, in SettlerDay day) => slot switch
    {
        SlotActivity.Sleep => new SettlerActivity(ActivityKind.Sleep, Destination.Home, 0),
        SlotActivity.Work when day is { HasPost: true, PostIsIdle: false } =>
            new SettlerActivity(ActivityKind.Work, Destination.Post, 0),
        _ => new SettlerActivity(ActivityKind.Free, Destination.Home, 0),
    };

    private static bool IsServedByFuel(NeedDefinition need) =>
        need.Source.Kind == NeedSourceKind.ResourceTag && need.PointsPerUnit.Numerator == 0;

    // Null when its rest does not hold it. Otherwise it leaves whatever it was walking to (rule 18).
    private SettlerActivity? Resting(SettlerId settler, SettlerActivity previous, ReadOnlySpan<Ratio> levels)
    {
        var resting = _ports.Rest.Override(settler, previous, levels);
        if (resting is not null)
        {
            GiveUp(settler, previous, NoNeed);
        }

        return resting;
    }

    // A service that has started is finished and one being walked to is not changed (rule 28.1).
    // Null when there is nothing to attend to.
    private SettlerActivity? Attending(in Moment now, SettlerActivity previous, ReadOnlySpan<Ratio> levels)
    {
        if (previous.ServiceStepsLeft > 1)
        {
            return previous with { ServiceStepsLeft = previous.ServiceStepsLeft - 1 };
        }

        var need = previous.ServingNeedId;
        var stillWalking = previous.ServiceStepsLeft == 0
            && need != NoNeed
            && _ports.Sources.HasReachableSource(now.Settler, need);
        if (!stillWalking)
        {
            need = Choose(now, levels);
        }

        GiveUp(now.Settler, previous, need);
        return need == NoNeed ? null : Attend(now, need, levels[need], fresh: !stillWalking);
    }

    // A service being walked to that is left for something else frees what it had reserved (rule 29).
    private void GiveUp(SettlerId settler, SettlerActivity previous, int nextNeed)
    {
        var walkingTo = previous.ServiceStepsLeft == 0 ? previous.ServingNeedId : NoNeed;
        if (walkingTo != NoNeed && walkingTo != nextNeed)
        {
            _ports.Sources.Abandon(settler);
        }
    }

    private SettlerActivity Attend(in Moment now, int needId, Ratio level, bool fresh)
    {
        var settler = now.Settler;
        var source = Destination.Source(needId);
        var pending = now.Day.Night?.Pending ?? default;
        var moved = _ports.Sources.Claim(
            new SourceClaim(settler, needId, level, fresh, pending, IsMealAtWork(now, needId)));

        // Run only sends a new destination; the same need from another place has to be sent here.
        if (moved && now.Heading == source)
        {
            _ports.Movement.HeadTo(settler, source);
        }

        if (moved || !_ports.Movement.HasArrived(settler, source) || !_ports.Sources.CanServe(settler, needId))
        {
            return new SettlerActivity(ActivityKind.Service, source, 0);
        }

        Use(settler, needId, new WarmthStatus(level, pending));
        return new SettlerActivity(ActivityKind.Service, source, _serviceSteps[needId]);
    }

    // The pending of the status only matters to what is burnt.
    private void Use(SettlerId settler, int needId, WarmthStatus status)
    {
        if (_needs.Needs[needId].PointsPerUnit.Numerator > 0)
        {
            _ports.Service.Serve(settler, needId, status.Level);
        }
        else
        {
            var site = _ports.Sources.SiteOf(settler, needId);
            if (_ports.Fuel.NaturalAmount(site.Fuel, status).Numerator == 0)
            {
                // The night fire is no longer owed: nothing will take what was reserved for it (rule 15).
                _ports.Sources.Abandon(settler);
                return;
            }

            _ports.Fuel.Burn(site, status);
        }

        _ports.Sources.Served(settler, needId);
    }

    // The lowest level first; a tie keeps the need declared first (rule 28.2).
    private int Choose(in Moment now, ReadOnlySpan<Ratio> levels)
    {
        var covered = _covered[now.Slot.Covers];
        var chosen = NoNeed;
        for (var id = 0; id < _serviceSteps.Length; id++)
        {
            if (_serviceSteps[id] > 0
                && (IsDue(id, levels[id], now.Slot.Activity, covered[id]) || OwesNightFire(now, id, levels[id]))
                && (chosen == NoNeed || levels[id] < levels[chosen])
                && _ports.Sources.HasReachableSource(now.Settler, id))
            {
                chosen = id;
            }
        }

        return chosen;
    }

    // Rule 10 in a slot that covers the need, rule 11 in a slot of work.
    private bool IsDue(int needId, Ratio level, SlotActivity activity, bool covered) =>
        (covered && level <= _needs.Needs[needId].ServiceThreshold)
        || (activity == SlotActivity.Work && _states.StateOf(needId, level) != NeedState.Covered);

    // Rules 15 and 28.3: the night fire counts as pending level, even with a full one.
    private bool OwesNightFire(in Moment now, int needId, Ratio level) =>
        needId == _warmthNeed
        && now.Day.Night is { } night
        && night.Fire.ServesAt(now.SecondOfDay, new WarmthStatus(level, night.Pending));

    // Rule 12: the food of a service slot between two slots of work is eaten by the post.
    private bool IsMealAtWork(in Moment now, int needId)
    {
        var need = _needs.Needs[needId];
        if (!now.Day.HasPost
            || now.Slot.Activity != SlotActivity.Service
            || need.Source.Kind != NeedSourceKind.ResourceTag
            || IsServedByFuel(need)
            || !_covered[now.Slot.Covers][needId])
        {
            return false;
        }

        var justBefore = (now.Slot.StartSecond + DaySchedule.DaySeconds - 1) % DaySchedule.DaySeconds;
        return SlotAt(now.Day.Schedule, justBefore).Activity == SlotActivity.Work
            && SlotAt(now.Day.Schedule, now.Slot.EndSecond).Activity == SlotActivity.Work;
    }

    private void Store(SettlerId settler, SettlerActivity activity)
    {
        var rows = _activities.RowsOf(settler);
        if (rows.IsEmpty)
        {
            _activities.Insert(settler, 0, activity);
        }
        else
        {
            rows[0] = activity;
        }
    }

    // The settler being decided and where it was heading before this step.
    private readonly record struct Moment(
        SettlerId Settler, int SecondOfDay, SettlerDay Day, ScheduleSlot Slot, Destination Heading);
}
