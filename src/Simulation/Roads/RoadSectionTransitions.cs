using System;

namespace TheGrass.Simulation.Roads;

/// <summary>The state machine of a section, as a pure function (ADR-0006, D9).</summary>
public static class RoadSectionTransitions
{
    public static bool IsFinal(RoadSectionState state) => throw new NotImplementedException();

    /// <exception cref="InvalidOperationException">The table has no such transition.</exception>
    public static RoadSectionCondition Apply(RoadSectionCondition current, RoadSectionState target) =>
        throw new NotImplementedException();
}
