using System;
using System.Collections.Generic;

namespace TheGrass.Simulation.Roads;

/// <summary>The profile of a fixed grade (roads rule 4): a uniform ramp from each of its nodes to the next one.
/// </summary>
/// <param name="nodes">The height of each node and how far along the axis it is, from the start to the end.</param>
public sealed class FixedGradeProfile(IReadOnlyList<ProfileSample> nodes)
{
    public int HeightAt(long distanceMm) => throw new NotImplementedException($"{nodes.Count} {distanceMm}");
}
