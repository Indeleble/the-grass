using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>The interval of a building's workday, meal break included; the times are seconds of the world day.</summary>
public readonly record struct Workday(int StartSecond, int EndSecond);

/// <summary>Why a workday cannot be configured.</summary>
public enum WorkdayFlaw
{
    None,
    NotOnWorldStep,
    NoWorkTime,
    ExceedsMaximum,
}

/// <summary>Derives the slots of a settler with a post from the default schedule (necesidades, rule 5b). Pure.</summary>
public sealed class WorkdayDerivation
{
    // Ids of the slots of schedule.jsonc that the derivation moves; the data gives their times and activities.
    private const string Night = "night";
    private const string Morning = "morning";
    private const string WorkMorning = "work_morning";
    private const string Midday = "midday";
    private const string WorkAfternoon = "work_afternoon";
    private const string Afternoon = "afternoon";
    private const string Dinner = "dinner";
    private const string Evening = "evening";

    // A universal constant, for the maximum of the workday, which data gives in hours.
    private const int SecondsPerHour = 3_600;

    // Only looked up, never iterated.
    private readonly Dictionary<string, ScheduleSlot> _slots;
    private readonly Ratio _mealFraction;
    private readonly int _maxWorkSeconds;
    private readonly int _stepSeconds;

    public WorkdayDerivation(ScheduleDefinition schedule, NeedsDefinition needs, int worldStepSeconds)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(needs);
        _slots = schedule.Slots.ToDictionary(slot => slot.TextId, StringComparer.Ordinal);
        foreach (var id in new[] { Night, Morning, WorkMorning, Midday, WorkAfternoon, Afternoon, Dinner, Evening })
        {
            if (!_slots.ContainsKey(id))
            {
                throw new ArgumentException($"The schedule has no slot '{id}'.", nameof(schedule));
            }
        }

        _mealFraction = needs.MealFractionBeforeBreak;
        _maxWorkSeconds = checked((int)needs.WorkdayMaxHours.FloorOf(SecondsPerHour));
        _stepSeconds = worldStepSeconds;
        BuildingDefault = new Workday(needs.WorkdayDefaultStartSecond, needs.WorkdayDefaultEndSecond);
        ColonySchedule = DaySchedule.FromDefinition(schedule);
    }

    /// <summary>The workday of a building that has none configured.</summary>
    public Workday BuildingDefault { get; }

    /// <summary>The schedule of settlers without a post, of children and of the camp.</summary>
    public DaySchedule ColonySchedule { get; }

    public WorkdayFlaw Check(Workday workday)
    {
        if (!IsOnStep(workday.StartSecond) || !IsOnStep(workday.EndSecond))
        {
            return WorkdayFlaw.NotOnWorldStep;
        }

        var work = WorkSeconds(workday);
        if (work <= 0)
        {
            return WorkdayFlaw.NoWorkTime;
        }

        return work > _maxWorkSeconds ? WorkdayFlaw.ExceedsMaximum : WorkdayFlaw.None;
    }

    /// <summary>The seconds of work: the interval less the meal break, which is not worked.</summary>
    public int WorkSeconds(Workday workday) =>
        DaySchedule.OffsetFrom(workday.StartSecond, workday.EndSecond) - Duration(Midday);

    /// <summary>Throws <see cref="ArgumentException"/> for a workday that <see cref="Check"/> refuses.</summary>
    public DaySchedule Derive(Workday workday)
    {
        var flaw = Check(workday);
        if (flaw != WorkdayFlaw.None)
        {
            throw new ArgumentException($"The workday cannot be derived: {flaw}.", nameof(workday));
        }

        var work = WorkSeconds(workday);
        var beforeMeal = RoundedDownToStep((int)_mealFraction.FloorOf(work));
        var (afternoon, evening, afternoonWork) = AbsorbTheDifference(work, beforeMeal);

        var morningStart = Wrap(workday.StartSecond - Duration(Morning));
        var lengths = new (string Id, int Seconds)[]
        {
            (Night, Duration(Night)),
            (Morning, Duration(Morning)),
            (WorkMorning, beforeMeal),
            (Midday, Duration(Midday)),
            (WorkAfternoon, afternoonWork),
            (Afternoon, afternoon),
            (Dinner, Duration(Dinner)),
            (Evening, evening),
        };

        return new DaySchedule(Lay(lengths, Wrap(morningStart - Duration(Night))));
    }

    // The afternoon (free) takes what is left of the day; when there is none, the evening and then the end of the
    // afternoon work give way. Night, morning, midday and dinner are never cut.
    private (int Afternoon, int Evening, int AfternoonWork) AbsorbTheDifference(int work, int beforeMeal)
    {
        var fixedSeconds = Duration(Night) + Duration(Morning) + work + Duration(Midday) + Duration(Dinner);
        var slack = DaySchedule.DaySeconds - fixedSeconds - Duration(Evening);
        if (slack >= 0)
        {
            return (slack, Duration(Evening), work - beforeMeal);
        }

        var deficit = -slack;
        var evening = Math.Max(0, Duration(Evening) - deficit);
        var uncutWork = Math.Max(0, deficit - Duration(Evening));
        return (0, evening, Math.Max(0, work - beforeMeal - uncutWork));
    }

    private List<ScheduleSlot> Lay(IEnumerable<(string Id, int Seconds)> lengths, int first)
    {
        var slots = new List<ScheduleSlot>();
        var start = first;
        foreach (var (id, seconds) in lengths)
        {
            var end = Wrap(start + seconds);
            var model = _slots[id];
            slots.Add(model with { StartSecond = start, EndSecond = end });
            start = end;
        }

        return slots;
    }

    private int Duration(string id) => DaySchedule.DurationOf(_slots[id]);

    private bool IsOnStep(int second) =>
        second >= 0 && second < DaySchedule.DaySeconds && second % _stepSeconds == 0;

    private int RoundedDownToStep(int seconds) => seconds - (seconds % _stepSeconds);

    private static int Wrap(int second) =>
        ((second % DaySchedule.DaySeconds) + DaySchedule.DaySeconds) % DaySchedule.DaySeconds;
}
