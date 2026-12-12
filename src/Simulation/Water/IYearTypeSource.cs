namespace TheGrass.Simulation.Water;

/// <summary>How wet a year is; climate rolls it (climate rule 3).</summary>
public enum YearType
{
    Normal,
    Dry,
    Wet,
}

/// <summary>What hydrology reads of climate to know the year: it never rolls it (hydrology rule 2).</summary>
public interface IYearTypeSource
{
    /// <summary>The type of the year under way.</summary>
    YearType CurrentYearType { get; }
}
