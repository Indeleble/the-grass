using System;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>
/// The cells whose terrain, walls, footprints, water band or road section changed in the step being run, in any
/// order and possibly more than once. A changed face counts for the cell that owns it. A change made after
/// `roads.route_grid` has run belongs to the following step.
/// </summary>
public interface IRouteDirtyCells
{
    ReadOnlySpan<CellIndex> OfThisStep();
}

/// <summary>`roads.route_grid` (ADR-0014 D3): brings the grid up to date before anything asks for a route.</summary>
public sealed class RouteGridProcess(Passability passability, IRouteDirtyCells dirty) : IStepProcess
{
    public ProcessDescriptor Descriptor { get; } = new(
        "roads.route_grid",
        StepPhase.PerStep,
        Cadence.EveryStep,
        ["water.publish", "roads.underwater"],
        ["logistics.posts", "worksites.posts", "work.assign", "needs.step", "settler_transport.step"]);

    public void Run(in StepContext context) => passability.Update(context.Step, dirty.OfThisStep());
}
