using System;

namespace TheGrass.Presentation.Text;

/// <summary>The identifier of a season, as the calendar publishes it.</summary>
public readonly record struct SeasonId
{
    public SeasonId(string value) => throw new NotImplementedException();

    public string Value => throw new NotImplementedException();
}

/// <summary>A date and time of the world, as the view model receives it. <c>default</c> is not a date.</summary>
public readonly record struct WorldDate
{
    public WorldDate(int year, SeasonId season, int day, int hour, int minute) => throw new NotImplementedException();

    public int Year => throw new NotImplementedException();

    public SeasonId Season => throw new NotImplementedException();

    public int Day => throw new NotImplementedException();

    public int Hour => throw new NotImplementedException();

    public int Minute => throw new NotImplementedException();
}
