using System;

namespace TheGrass.Simulation.Roads;

/// <summary>The branches of the junctions of a plan, which go on through the nodes of curves.</summary>
internal sealed class CurveBranches
{
    /// <summary>Whether two roads with no common node touch, out of the platforms of the junctions they share.</summary>
    public bool Touch(JunctionEdge first, JunctionEdge second) => throw new NotImplementedException();
}
