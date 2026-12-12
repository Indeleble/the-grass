namespace TheGrass.Simulation.Roads;

/// <summary>
/// The states of a confirmed section (roads specification, "Estados y transiciones"). The values are
/// exported, so they are never renumbered.
/// </summary>
public enum RoadSectionState : byte
{
    ConfirmedNotStarted = 0,
    UnderConstruction = 1,
    Blocked = 2,
    Built = 3,
    Cut = 4,
    BeingReplaced = 5,
    Dismantling = 6,
    Cancelled = 7,
    Split = 8,
    Dismantled = 9,
    Replaced = 10,
}

/// <summary>A state and what the section remembers to leave it.</summary>
/// <param name="HasStarted">Work has begun: a blocked section returns to it, and a cancelled one left something behind.</param>
/// <param name="IsCut">The water holds it cut; only meaningful while being replaced or dismantled.</param>
public readonly record struct RoadSectionCondition(RoadSectionState State, bool HasStarted, bool IsCut)
{
    /// <summary>The state a blocked section returns to.</summary>
    public RoadSectionState BlockedFrom =>
        HasStarted ? RoadSectionState.UnderConstruction : RoadSectionState.ConfirmedNotStarted;
}
