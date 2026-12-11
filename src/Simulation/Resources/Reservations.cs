namespace TheGrass.Simulation.Resources;

/// <summary>What a consumer takes when there is less than it asks for (rule 8): its own decision.</summary>
public enum ReservationMode
{
    AllOrNothing = 1,
    Partial = 2,
}
