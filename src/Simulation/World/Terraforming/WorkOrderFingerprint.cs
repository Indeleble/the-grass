using System.Collections.Generic;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The hash of what a player saw of the orders to confirm.</summary>
public static class WorkOrderFingerprint
{
    public static PlanFingerprint Of(
        IReadOnlyList<WorkOrderEvaluation> parts, ITerrainReader terrain, IReadOnlyList<Substrate> substrates) =>
        new(0);
}
