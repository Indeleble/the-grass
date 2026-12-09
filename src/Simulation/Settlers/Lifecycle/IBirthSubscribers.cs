namespace TheGrass.Simulation.Settlers.Lifecycle;

/// <summary>
/// Where a birth is published for the systems that react to it (attributes: innate values; needs: initial
/// levels; transport: placing the child in the home of the parents). The real adapters belong to those systems.
/// </summary>
public interface IBirthSubscribers
{
    /// <summary>Called once per birth, with the sheet of the child already written.</summary>
    void ChildBorn(SettlerId child, SettlerId mother, SettlerId father);
}
