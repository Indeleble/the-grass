namespace TheGrass.Simulation.Publication;

/// <summary>
/// The world date and time of a publication. It is a type of the publication, so that the view needs none of the types
/// of the simulation's time.
/// </summary>
/// <param name="Year">Counted from 1.</param>
/// <param name="SeasonIndex">Season of the year, from 0 for spring to 3 for winter.</param>
/// <param name="Day">Day of the season, counted from 1.</param>
/// <param name="SecondOfDay">World seconds since midnight.</param>
public readonly record struct PublishedDate(long Year, int SeasonIndex, int Day, int SecondOfDay);
