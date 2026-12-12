using System.Collections.Generic;
using TheGrass.Simulation.Settlers.Lifecycle;

namespace TheGrass.Simulation.Settlers.Needs;

/// <summary>
/// What this system does when a settler is born or dies (necesidades, cases 7 and 8). Both are published inside
/// the application of a command, so a listener here only writes tables of this system, or asks through its ports
/// (ADR-0003 D6).
/// </summary>
/// <param name="levels">A newborn gets its levels here; the dead keep theirs.</param>
/// <param name="shelter">Places a newborn and frees the place of the dead.</param>
/// <param name="others">
/// Every other part of this system that keeps something of a living settler: what it was doing, what it had
/// reserved and its counters. None reads another, so their order does not matter.
/// </param>
public sealed class NeedsLifecycleEvents(
    NeedLevels levels, ShelterAssignment shelter, IReadOnlyList<IDeathEvents> others)
    : IBirthSubscribers, IDeathEvents
{
    /// <summary>Its id among the subscribers of deaths and births: that of the saved section of needs.</summary>
    public const string SystemId = "settlers.needs";

    public void ChildBorn(SettlerId child, SettlerId mother, SettlerId father)
    {
        levels.Add(child);
        shelter.PlaceNewborn(child, mother, father);
    }

    public void SettlerDied(SettlerId settler)
    {
        shelter.SettlerDied(settler);
        foreach (var listener in others)
        {
            listener.SettlerDied(settler);
        }
    }
}
