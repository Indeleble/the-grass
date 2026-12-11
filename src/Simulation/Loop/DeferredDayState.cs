using System;
using System.IO;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Loop;

/// <summary>
/// The day close that waits for its deferred daily steps (ADR-0002 D5): they run
/// <c>delaySteps</c> steps after the one that closed the day, and what they wait for is state.
/// </summary>
public sealed class DeferredDayState : ISavableState
{
    // A universal constant.
    private const int SecondsPerDay = 24 * 3_600;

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

    public int StateVersion => 1;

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

    public ISaveSnapshot CaptureForSave(ISnapshotArena arena) => ByteSnapshot.Of(this, arena);

    public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
    {
        this.ThrowIfUnreadable(savedStateVersion, oldestReadable: 1);
        _pending = reader.ReadBoolean()
            ? new Pending(AtLeast(reader.ReadInt64(), 1, "due step"), ReadAnnouncement(reader))
            : null;
    }

    // Nothing is derived from the pending day.
    public void RebuildDerived(ILoadContext context)
    {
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

    // The fields are read in the order Write gives them.
    private static DayAnnouncement ReadAnnouncement(ICanonicalReader reader)
    {
        var date = ReadDate(reader);
        var numerator = AtLeast(reader.ReadInt64(), 0, "natural days");
        var naturalDays = new Ratio(numerator, AtLeast(reader.ReadInt64(), 1, "denominator of the natural days"));
        SeasonChange? season = reader.ReadBoolean() ? new SeasonChange(ReadSeason(reader), ReadSeason(reader)) : null;
        YearChange? year = reader.ReadBoolean()
            ? new YearChange(AtLeast(reader.ReadInt64(), 1, "year"), AtLeast(reader.ReadInt64(), 1, "year"))
            : null;
        return new DayAnnouncement(date, naturalDays, season, year);
    }

    private static WorldDate ReadDate(ICanonicalReader reader)
    {
        var year = AtLeast(reader.ReadInt64(), 1, "year");
        var season = ReadSeason(reader);
        var day = (int)AtLeast(reader.ReadInt32(), 1, "day");
        var second = reader.ReadInt32();
        return second is >= 0 and < SecondsPerDay
            ? new WorldDate(year - 1, season, day - 1, second)
            : throw Corrupt("second of the day", second);
    }

    private static Season ReadSeason(ICanonicalReader reader)
    {
        var season = (Season)reader.ReadByte();
        return Enum.IsDefined(season) ? season : throw Corrupt("season", (int)season);
    }

    private static long AtLeast(long value, long minimum, string field) =>
        value >= minimum ? value : throw Corrupt(field, value);

    private static InvalidDataException Corrupt(string field, long value) =>
        new($"System 'loop.deferred_day' cannot load a {field} of {value}.");

    private readonly record struct Pending(long DueStep, DayAnnouncement Announcement);
}
