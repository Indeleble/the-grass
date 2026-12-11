using System;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>What the view shows between two steps, as pure functions of what was published (ADR-0010 D7).</summary>
public static class StepInterpolation
{
    public static WorldPoint ColonistPosition(
        StepPublication current, int row, double fraction, int worldStepSeconds) =>
        throw new NotImplementedException();
}
