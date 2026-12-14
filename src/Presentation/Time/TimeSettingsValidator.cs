using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;

namespace TheGrass.Presentation.Time;

/// <summary>One defect of the time data; the parameter is the key of data it is about.</summary>
public sealed record TimeSettingsError(string Parameter, string Message);

/// <summary>Rejects time data out of range; nothing is ever clamped (partida/tiempo, parameters).</summary>
public static class TimeSettingsValidator
{
    // The key of data/ that holds them: the bands of the specification are the slots here.
    private const string Slots = "day_bands";
    private const string Speeds = "speeds";
    private const string Latency = "max_step_real_s";
    private const string HideThreshold = "real_speed_hide_frac";

    // The decimals of time data are read in thousandths (partida/tiempo, parameters).
    private const int Thousandths = 1_000;

    private const int SpeedCount = 5;
    private const int HalfAnHour = 1_800;
    private const int SecondsPerMinute = 60;
    private const int MinutesPerHour = 60;

    // The safe ranges of the specification's parameter table: they bound what data may say, they are not values.
    private static readonly Ratio MinDayReal = new(60, 1);
    private static readonly Ratio MaxDayReal = new(900, 1);
    private static readonly Ratio MinWeight = new(2, 100);
    private static readonly Ratio ReferenceWeight = new(1, 1);
    private static readonly Ratio MinSpeed = new(1, 10);
    private static readonly Ratio MaxSpeed = new(100, 1);
    private static readonly Ratio ReferenceSpeed = new(1, 1);

    // Validation constant: it covers the noise of the real speed measure plus a margin (CA-35c).
    private static readonly Ratio MinThresholdGap = new(3, 100);

    public static IReadOnlyList<TimeSettingsError> Validate(TimeSettings settings, int worldStepSeconds, int maxStepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = new List<TimeSettingsError>();
        CheckRanges(settings, errors);
        CheckThresholds(settings, errors);
        CheckSpeeds(settings.Speeds, errors);
        CheckSlots(settings, worldStepSeconds, errors);

        // F1 and F4 mean nothing with a day, slots or speeds that are already rejected.
        if (!errors.Any(error => error.Parameter is Slots or Speeds or "day_real_s"))
        {
            CheckPace(settings, worldStepSeconds, maxStepsPerSecond, errors);
        }

        return errors;
    }

    private static void CheckRanges(TimeSettings settings, List<TimeSettingsError> errors)
    {
        CheckRange(errors, "day_real_s", settings.DayRealSeconds, MinDayReal, MaxDayReal);
        CheckRange(errors, "slot_min_real_s", settings.SlotMinRealSeconds, new(1, 2), new(5, 1));
        CheckRange(errors, Latency, settings.MaxStepRealSeconds, new(1, 2), new(2, 1));
        CheckRange(errors, "auto_pause_cooldown_days", new(settings.AutoPauseCooldownDays, 1), new(0, 1), new(15, 1));
        CheckRange(errors, "resume_guard_ms", new(settings.ResumeGuardMs, 1), new(0, 1), new(2_000, 1));
        CheckRange(errors, "guard_notice_s", settings.GuardNoticeSeconds, new(1, 1), new(5, 1));
        CheckRange(errors, "real_speed_window_s", settings.RealSpeedWindowSeconds, new(1, 1), new(10, 1));
        CheckRange(errors, "balance_tolerance_frac", settings.BalanceToleranceFraction, new(5, 1_000), new(5, 100));
    }

    private static void CheckThresholds(TimeSettings settings, List<TimeSettingsError> errors)
    {
        var show = settings.RealSpeedShowFraction;
        var hide = settings.RealSpeedHideFraction;
        var before = errors.Count;
        CheckRange(errors, "real_speed_show_frac", show, new(1, 2), new(95, 100));
        CheckRange(errors, HideThreshold, hide, new(0, 1), new(99, 100));
        if (errors.Count == before && Subtract(hide, show) < MinThresholdGap)
        {
            errors.Add(new(HideThreshold, $"{HideThreshold} must be at least 0.03 above real_speed_show_frac"));
        }
    }

    private static void CheckRange(List<TimeSettingsError> errors, string parameter, Ratio value, Ratio min, Ratio max)
    {
        if (!IsInThousandths(value))
        {
            errors.Add(new(parameter, $"{parameter} has more than three decimals"));
        }
        else if (value < min || value > max)
        {
            errors.Add(new(parameter, $"{parameter} is out of range"));
        }
    }

    private static void CheckSpeeds(IReadOnlyList<Ratio> speeds, List<TimeSettingsError> errors)
    {
        var increasing = speeds.Zip(speeds.Skip(1)).All(pair => pair.First < pair.Second);
        var inRange = speeds.All(speed => IsInThousandths(speed) && speed >= MinSpeed && speed <= MaxSpeed);
        if (speeds.Count != SpeedCount || !increasing || !inRange || !speeds.Contains(ReferenceSpeed))
        {
            errors.Add(new(Speeds, $"{Speeds} must be five increasing values from 0.1 to 100, one of them 1"));
        }
    }

    private static void CheckSlots(TimeSettings settings, int worldStepSeconds, List<TimeSettingsError> errors)
    {
        var slots = settings.Slots;
        var before = errors.Count;
        foreach (var slot in slots)
        {
            CheckSlot(slot, worldStepSeconds, errors);
        }

        CheckCoverage(slots, errors);
        if (!slots.Any(slot => slot.Weight == ReferenceWeight))
        {
            errors.Add(new(Slots, $"{Slots} needs a slot of weight 1"));
        }

        if (errors.Count == before)
        {
            CheckRealDurations(settings, errors);
        }
    }

    private static void CheckSlot(DaySlot slot, int worldStepSeconds, List<TimeSettingsError> errors)
    {
        if (!IsInThousandths(slot.Weight) || slot.Weight < MinWeight || slot.Weight > ReferenceWeight)
        {
            errors.Add(SlotError(slot, "has a weight out of the range 0.02 to 1"));
        }

        if (slot.LengthSeconds < HalfAnHour)
        {
            errors.Add(SlotError(slot, "lasts less than half a world hour"));
        }

        if (slot.StartSecondOfDay % worldStepSeconds != 0 || slot.EndSecondOfDay % worldStepSeconds != 0)
        {
            errors.Add(SlotError(slot, "has a limit that is not a multiple of the world step"));
        }
    }

    // Walked around the day by start time: each slot must end where the next one starts.
    private static void CheckCoverage(IReadOnlyList<DaySlot> slots, List<TimeSettingsError> errors)
    {
        if (slots.Count == 0)
        {
            errors.Add(new(Slots, $"{Slots} is empty"));
            return;
        }

        var ordered = slots.OrderBy(slot => slot.StartSecondOfDay).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var next = ordered[(i + 1) % ordered.Count];
            var toNext = new DaySlot(ordered[i].StartSecondOfDay, next.StartSecondOfDay, ReferenceWeight).LengthSeconds;
            if (ordered[i].LengthSeconds != toNext)
            {
                var defect = ordered[i].LengthSeconds < toNext ? "leaves a gap before" : "overlaps";
                errors.Add(SlotError(ordered[i], $"{defect} {Name(next)}"));
                return;
            }
        }
    }

    private static void CheckRealDurations(TimeSettings settings, List<TimeSettingsError> errors)
    {
        var timing = new StepTiming(settings.DayRealSeconds, new DaySlots(settings.Slots), HalfAnHour);
        foreach (var slot in settings.Slots)
        {
            var hour = timing.RealSecondsPerHour(slot.StartSecondOfDay, ReferenceSpeed);
            var real = new Ratio(checked(hour.Numerator * slot.LengthSeconds), checked(hour.Denominator * SecondsPerMinute * MinutesPerHour));
            if (real < settings.SlotMinRealSeconds)
            {
                errors.Add(SlotError(slot, "lasts less than slot_min_real_s real seconds at 1x"));
            }
        }
    }

    private static void CheckPace(TimeSettings settings, int worldStepSeconds, int maxStepsPerSecond, List<TimeSettingsError> errors)
    {
        var timing = new StepTiming(settings.DayRealSeconds, new DaySlots(settings.Slots), worldStepSeconds);
        var maxRate = new Ratio(maxStepsPerSecond, 1);
        var fastest = settings.Speeds[^1];
        if (settings.Slots.Any(slot => timing.StepsPerRealSecond(slot.StartSecondOfDay, fastest) > maxRate))
        {
            errors.Add(new(Speeds, $"{Speeds} asks at its fastest for more steps per second than max_steps_per_s"));
        }

        foreach (var slot in settings.Slots.Where(slot => timing.StepsPerRealSecond(slot.StartSecondOfDay, ReferenceSpeed) > maxRate))
        {
            errors.Add(new(Speeds, $"{Name(slot)} asks at 1x for more steps per second than max_steps_per_s"));
        }

        CheckLatency(settings, timing, errors);
    }

    // Only from 1x up: slower speeds have long steps by design and pause inside them (ADR-0002 D9).
    private static void CheckLatency(TimeSettings settings, StepTiming timing, List<TimeSettingsError> errors)
    {
        foreach (var slot in settings.Slots)
        {
            var slowest = settings.Speeds.First(speed => speed >= ReferenceSpeed);
            if (timing.RealSecondsPerStep(slot.StartSecondOfDay, slowest) > settings.MaxStepRealSeconds)
            {
                errors.Add(new(Latency, $"a step of {Name(slot)} lasts more than {Latency}"));
            }
        }
    }

    private static bool IsInThousandths(Ratio value) => Thousandths % value.Denominator == 0;

    private static Ratio Subtract(Ratio first, Ratio second) => new(
        checked((first.Numerator * second.Denominator) - (second.Numerator * first.Denominator)),
        checked(first.Denominator * second.Denominator));

    private static TimeSettingsError SlotError(DaySlot slot, string defect) => new(Slots, $"{Name(slot)} {defect}");

    private static string Name(DaySlot slot) => $"slot {Clock(slot.StartSecondOfDay)}-{Clock(slot.EndSecondOfDay)}";

    private static string Clock(int secondOfDay)
    {
        var minutes = secondOfDay / SecondsPerMinute;
        return FormattableString.Invariant($"{minutes / MinutesPerHour:00}:{minutes % MinutesPerHour:00}");
    }
}
