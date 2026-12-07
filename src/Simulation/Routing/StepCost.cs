using System;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Routing;

/// <summary>The cost of one step in one direction of travel, in whole milliseconds of world time (ADR-0014 D2).</summary>
public sealed class StepCost
{
    /// <summary>The Q10 value that leaves a cost unchanged.</summary>
    public const int NeutralQ10 = 1 << 10;

    public StepCost(ToblerTable tobler, int baseSpeedMmPerSecond)
    {
    }

    public long Milliseconds(StepDirection direction, int slownessQ10, int slopePermille) =>
        throw new NotImplementedException();
}
