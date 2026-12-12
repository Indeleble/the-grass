using System;
using static TheGrass.Simulation.Roads.RoadSectionState;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The state machine of a section, as a pure function (ADR-0006, D9). It only says which moves exist:
/// who triggers each one, and for which road types, belongs to whoever calls it.
/// </summary>
public static class RoadSectionTransitions
{
    public static bool IsFinal(RoadSectionState state) => state is Cancelled or Split or Dismantled or Replaced;

    /// <exception cref="InvalidOperationException">The table has no such transition.</exception>
    public static RoadSectionCondition Apply(RoadSectionCondition current, RoadSectionState target)
    {
        if (!IsAllowed(current, target))
        {
            throw new InvalidOperationException($"A section cannot go from {current.State} to {target}.");
        }

        // The water only has to be remembered in the states that hide it.
        var keepsCut = target is BeingReplaced or Dismantling;

        return new(
            target,
            current.HasStarted || target == UnderConstruction,
            keepsCut && (current.State == Cut || current.IsCut));
    }

    // The table "Estados y transiciones" of the roads specification, row by row.
    private static bool IsAllowed(RoadSectionCondition current, RoadSectionState target) => current.State switch
    {
        ConfirmedNotStarted => target is UnderConstruction or Cancelled or Blocked or Split,
        UnderConstruction => target is Blocked or Built or Cancelled or Split,
        Blocked => target is Cancelled or Split || target == current.BlockedFrom,
        Built => target is Cut or BeingReplaced or Split or Dismantled or Dismantling,
        Cut => target is Built or BeingReplaced or Split or Dismantled or Dismantling,
        BeingReplaced => target is Replaced or Split or Dismantled or Dismantling
            || target == (current.IsCut ? Cut : Built),
        Dismantling => target is Dismantled or Split,
        _ => false,
    };
}
