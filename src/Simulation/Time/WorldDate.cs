namespace TheGrass.Simulation.Time;

/// <summary>A date and time of the game world, created only by <see cref="Calendar"/>.</summary>
public readonly record struct WorldDate
{
    // Year and day are stored zero based so that default(WorldDate) reads as the first midnight.
    private readonly long _yearsElapsed;
    private readonly int _daysIntoSeason;

    internal WorldDate(long yearsElapsed, Season season, int daysIntoSeason, int secondOfDay)
    {
        _yearsElapsed = yearsElapsed;
        Season = season;
        _daysIntoSeason = daysIntoSeason;
        SecondOfDay = secondOfDay;
    }

    public long Year => _yearsElapsed + 1;

    public Season Season { get; }

    /// <summary>Day of the season, counted from 1.</summary>
    public int Day => _daysIntoSeason + 1;

    public int SecondOfDay { get; }

    public int Hour => SecondOfDay / 3_600; // Seconds per hour.

    public int Minute => SecondOfDay % 3_600 / 60; // Seconds per hour and per minute.
}
