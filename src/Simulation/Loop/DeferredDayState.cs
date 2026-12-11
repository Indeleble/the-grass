using System;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// The day close that waits for its deferred daily steps (ADR-0002 D5): they run
/// <c>delaySteps</c> steps after the one that closed the day, and what they wait for is state.
/// </summary>
public sealed class DeferredDayState : Saving.ISavableState
{
    public int StateVersion => 1;

    public Saving.ISaveSnapshot CaptureForSave(Saving.ISnapshotArena arena) => throw new NotImplementedException();

    public void ImportState(ICanonicalReader reader, int savedStateVersion, Saving.ILoadContext context) =>
        throw new NotImplementedException();

    public void RebuildDerived(Saving.ILoadContext context) => throw new NotImplementedException();

    private readonly int _delaySteps;
    private Pending? _pending;

    /// <summary>
    /// <paramref name="delaySteps"/> is R, from data. Throws <see cref="ArgumentOutOfRangeException"/> unless it
    /// is positive and shorter than a day: a longer wait would overlap the next close.
    /// </summary>
    public DeferredDayState(WorldTimeParameters time, int delaySteps)
    {
        var stepsPerDay = new Calendar(time.WorldStepSeconds, time.DaysPerSeason, time.StartSecondOfDay).StepsPerDay;
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(delaySteps);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(delaySteps, stepsPerDay);
        _delaySteps = delaySteps;
    }

    public string SystemId => "loop.deferred_day";

    public void WriteState(ICanonicalWriter writer)
    {
        writer.Write(_pending is not null);
        if (_pending is not { } pending)
        {
            return;
        }

        writer.Write(pending.DueStep);
        Write(writer, pending.Announcement);
    }

    internal void Hold(in DayAnnouncement announcement, long closingStep) =>
        _pending = new Pending(checked(closingStep + _delaySteps), announcement);

    /// <returns>True, once, on the step that runs the deferred daily steps.</returns>
    internal bool TryRelease(long step, out DayAnnouncement announcement)
    {
        if (_pending is not { } pending || pending.DueStep != step)
        {
            announcement = default;
            return false;
        }

        announcement = pending.Announcement;
        _pending = null;
        return true;
    }

    private static void Write(ICanonicalWriter writer, in DayAnnouncement announcement)
    {
        var date = announcement.ClosedDate;
        writer.Write(date.Year);
        writer.Write((byte)date.Season);
        writer.Write(date.Day);
        writer.Write(date.SecondOfDay);
        writer.Write(announcement.NaturalDays.Numerator);
        writer.Write(announcement.NaturalDays.Denominator);

        writer.Write(announcement.SeasonChange is not null);
        if (announcement.SeasonChange is { } season)
        {
            writer.Write((byte)season.Outgoing);
            writer.Write((byte)season.Incoming);
        }

        writer.Write(announcement.YearChange is not null);
        if (announcement.YearChange is { } year)
        {
            writer.Write(year.Outgoing);
            writer.Write(year.Incoming);
        }
    }

    private readonly record struct Pending(long DueStep, DayAnnouncement Announcement);
}
