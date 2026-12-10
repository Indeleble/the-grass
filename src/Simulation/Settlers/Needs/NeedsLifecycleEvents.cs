using System.Collections.Generic;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>What this system does when a settler is born or dies.</summary>
public sealed class NeedsLifecycleEvents(
    NeedLevels levels, ShelterAssignment shelter, IReadOnlyList<IDeathEvents> others)
    : IBirthSubscribers, IDeathEvents
{
    public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father) => _ = (levels, shelter);

    public void SettlerDied(SettlerId settler) => _ = others;
}
