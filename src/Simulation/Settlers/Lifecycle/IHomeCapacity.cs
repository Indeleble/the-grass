namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// What conception reads about homes, from needs (dwellings) and from the start of the game (the camp and its
/// <c>camp_slots</c>). Neither has its own epic yet (ciclo-de-vida, rule 15.3).
/// </summary>
public interface IHomeCapacity
{
    /// <summary>Places nobody occupies in the home of the settler, be it a dwelling or the camp.</summary>
    int FreePlacesAtHome(SettlerId settler);
}
